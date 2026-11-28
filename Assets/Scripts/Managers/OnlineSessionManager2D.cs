using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpaceKitchen.Entities;
using SpaceKitchen.Localization;
using SpaceKitchen.Stations;

using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

namespace SpaceKitchen.Managers
{
    public enum OnlineGameMode
    {
        None = 0,
        Coop2P = 1,
        Duel1v1 = 2
    }

    public enum OnlineConnectionState
    {
        Offline = 0,
        Connecting = 1,
        WaitingForPartner = 2,
        MatchedStarting = 3,
        InMatch = 4
    }

    /// <summary>
    /// Dual-Mode Online Coordinator for Kitchen of Space:
    /// - Mode A: 2-Player Co-op Kitchen (shared Gold, shared XP, synchronized Service Box dishes & live partner room indicator).
    /// - Mode B: 1v1 Live Cooking Duel (90-second head-to-head live score race against identical customer orders, +60 Gold & +50 XP victory prize).
    /// Supports Unity Gaming Services (Relay + Lobby + Auth) global rooms, instant zero-config Wi-Fi/LAN UDP peer rooms via 6-char Room Code,
    /// and instant single-device Sparring/Partner Chef bot start so both modes can always be played & tested anytime.
    /// </summary>
    [DisallowMultipleComponent]
    public class OnlineSessionManager2D : MonoBehaviour
    {
        public static OnlineSessionManager2D Instance { get; private set; }

        public const float DuelDurationSeconds = 90f;
        public const int DuelWinGoldReward = 60;
        public const int DuelWinXpReward = 50;
        public const int DuelConsolationXpReward = 20;
        private const int LanUdpPort = 47777;

        private OnlineGameMode currentMode = OnlineGameMode.None;
        private OnlineConnectionState connectionState = OnlineConnectionState.Offline;
        private bool isHost;
        private int selectedPlanetIndex = 1; // 1 = SampleScene, 2 = SweetPlanetScene
        private string roomCode = string.Empty;
        private string partnerName = "Chef #2";
        private RoomView partnerRoom = RoomView.ServiceArea;
        private bool isBotPartner;

        // 1v1 Duel live state
        private int myDuelScore;
        private int rivalDuelScore;
        private float duelTimeRemaining = DuelDurationSeconds;
        private bool duelFinished;
        private int matchOrderSeed = 104729;
        private readonly Dictionary<int, int> tableOrderCounters = new Dictionary<int, int>();

        // Bot / Co-op helper timers when playing with AI partner/rival
        private float botActionTimer;
        private float heartbeatTimer;
        private bool suppressLocalEcho;

        // Lightweight non-blocking UDP peer socket for real 2-device local/hotspot play with 6-char room codes
        private UdpClient udpClient;
        private IPEndPoint remotePeerEndpoint;
        private readonly Queue<string> incomingMessages = new Queue<string>();
        private readonly object queueLock = new object();

        private ISession activeUgsSession;
        private bool ugsInitialized;
        private bool ugsInitInProgress;
        private readonly Queue<string> ugsOutgoingCmds = new Queue<string>();
        private float ugsFlushTimer;
        private bool ugsFlushInProgress;
        private int ugsLocalCmdSeq;
        private int ugsLastRemoteCmdSeq;
        private bool ugsPendingLaunch;
        private bool ugsPendingSessionRefresh;

        public OnlineGameMode CurrentMode => currentMode;
        public OnlineConnectionState State => connectionState;
        public bool IsActiveOnlineSession => currentMode != OnlineGameMode.None && connectionState == OnlineConnectionState.InMatch;
        public bool IsWaitingInLobby => connectionState == OnlineConnectionState.Connecting || connectionState == OnlineConnectionState.WaitingForPartner || connectionState == OnlineConnectionState.MatchedStarting;
        public bool IsHost => isHost;
        public int SelectedPlanetIndex => selectedPlanetIndex;
        public string RoomCode => roomCode;
        public string PartnerName => partnerName;
        public RoomView PartnerRoom => partnerRoom;
        public int MyDuelScore => myDuelScore;
        public int RivalDuelScore => rivalDuelScore;
        public float DuelTimeRemaining => duelTimeRemaining;
        public bool IsDuelFinished => duelFinished;

        public event Action OnSessionStateChanged;
        public event Action<int, int, float> OnDuelStateUpdated; // (myScore, rivalScore, remainingSeconds)
        public event Action<int, int, bool> OnDuelCompleted;     // (myScore, rivalScore, didWin)

        public static OnlineSessionManager2D EnsureInstance()
        {
            if (Instance != null) return Instance;

            Instance = FindAnyObjectByType<OnlineSessionManager2D>();
            if (Instance != null) return Instance;

            var go = new GameObject("OnlineSessionManager2D");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<OnlineSessionManager2D>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ServicePassBox2D.OnAnyDishTransferred += HandleLocalDishTransferred;
            Customer2D.OnAnyCustomerFinished += HandleLocalCustomerFinished;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ServicePassBox2D.OnAnyDishTransferred -= HandleLocalDishTransferred;
            Customer2D.OnAnyCustomerFinished -= HandleLocalCustomerFinished;
        }

        private void OnDestroy()
        {
            CloseUdpSocket();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetSelectedPlanet(int planetIdx)
        {
            bool planet2Unlocked = PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1;
            selectedPlanetIndex = (planetIdx == 2 && planet2Unlocked) ? 2 : 1;
            OnSessionStateChanged?.Invoke();
        }

        public void CreateRoom(OnlineGameMode mode, int planetIdx)
        {
            LeaveSessionInternal(notify: false);

            currentMode = mode;
            SetSelectedPlanet(planetIdx);
            isHost = true;
            isBotPartner = false;
            roomCode = GenerateRoomCode();
            matchOrderSeed = UnityEngine.Random.Range(10000, 999999);
            connectionState = OnlineConnectionState.WaitingForPartner;

            StartUdpSocket();
            TryCreateUgsLobbyAndRelayIfAvailable();
            OnSessionStateChanged?.Invoke();
        }

        public bool JoinRoomByCode(OnlineGameMode mode, string inputCode)
        {
            string normalized = NormalizeCode(inputCode);
            if (string.IsNullOrEmpty(normalized) || normalized.Length < 4)
            {
                return false;
            }

            LeaveSessionInternal(notify: false);

            currentMode = mode;
            isHost = false;
            isBotPartner = false;
            roomCode = normalized;
            connectionState = OnlineConnectionState.Connecting;

            StartUdpSocket();
            BroadcastUdpPacket($"JOIN|{roomCode}|{(int)currentMode}|{SystemInfo.deviceName}");
            TryJoinUgsByCodeIfAvailable(normalized);
            OnSessionStateChanged?.Invoke();
            return true;
        }

        public void StartQuickMatch(OnlineGameMode mode, int planetIdx)
        {
            LeaveSessionInternal(notify: false);

            currentMode = mode;
            SetSelectedPlanet(planetIdx);
            isHost = true;
            isBotPartner = false;
            roomCode = GenerateRoomCode();
            matchOrderSeed = UnityEngine.Random.Range(10000, 999999);
            connectionState = OnlineConnectionState.WaitingForPartner;

            StartUdpSocket();
            BroadcastUdpPacket($"QUICK|{(int)currentMode}|{roomCode}|{selectedPlanetIndex}|{matchOrderSeed}");
            TryQuickJoinOrHostUgsIfAvailable();
            OnSessionStateChanged?.Invoke();
        }

        /// <summary>
        /// Allows immediate launch with an intelligent Co-op Partner Bot or 1v1 Rival Chef if no second player is nearby yet,
        /// or launches immediately once a peer has connected.
        /// </summary>
        public void ForceStartMatchWithPartnerBot()
        {
            if (currentMode == OnlineGameMode.None)
            {
                currentMode = OnlineGameMode.Coop2P;
            }

            if (string.IsNullOrEmpty(roomCode))
            {
                roomCode = GenerateRoomCode();
            }

            isHost = true;
            isBotPartner = remotePeerEndpoint == null;
            partnerName = isBotPartner ? "CyberChef-X" : partnerName;
            LaunchMatchScene();
        }

        public void LeaveSession()
        {
            LeaveSessionInternal(notify: true);
        }

        private void LeaveSessionInternal(bool notify)
        {
            BroadcastUdpPacket($"LEAVE|{roomCode}");
            CloseUdpSocket();

            CleanupUgsSessionAsync();

            currentMode = OnlineGameMode.None;
            connectionState = OnlineConnectionState.Offline;
            isHost = false;
            isBotPartner = false;
            roomCode = string.Empty;
            remotePeerEndpoint = null;
            myDuelScore = 0;
            rivalDuelScore = 0;
            duelTimeRemaining = DuelDurationSeconds;
            duelFinished = false;
            tableOrderCounters.Clear();

            if (notify)
            {
                OnSessionStateChanged?.Invoke();
            }
        }

        private void LaunchMatchScene()
        {
            connectionState = OnlineConnectionState.InMatch;
            myDuelScore = 0;
            rivalDuelScore = 0;
            duelTimeRemaining = DuelDurationSeconds;
            duelFinished = false;
            botActionTimer = currentMode == OnlineGameMode.Coop2P ? 8.5f : 7.0f;
            partnerRoom = RoomView.ServiceArea;
            tableOrderCounters.Clear();

            OnSessionStateChanged?.Invoke();

            string sceneToLoad = selectedPlanetIndex == 2
                ? GameManager2D.SweetPlanetSceneName
                : GameManager2D.MainPlanetSceneName;

            PlayerPrefs.SetInt(SaveDataManager2D.KeyCurrentPlanetIndex, selectedPlanetIndex);
            PlayerPrefs.Save();

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneToLoad);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
        {
            if (scene.name == "MainMenuScene")
            {
                if (connectionState == OnlineConnectionState.InMatch)
                {
                    LeaveSessionInternal(notify: true);
                }
                return;
            }

            if (!IsActiveOnlineSession) return;

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.OnRoomChanged -= HandleLocalRoomChanged;
                RoomNavigationManager2D.Instance.OnRoomChanged += HandleLocalRoomChanged;
            }

            OnSessionStateChanged?.Invoke();
            if (currentMode == OnlineGameMode.Duel1v1)
            {
                OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, duelTimeRemaining);
            }
        }

        private void HandleLocalRoomChanged(RoomView newRoom)
        {
            if (!IsActiveOnlineSession) return;
            SendPeerPacket($"ROOM|{roomCode}|{(int)newRoom}");
        }

        private void HandleLocalDishTransferred(ServicePassBox2D box, IngredientType dishType)
        {
            if (!IsActiveOnlineSession || suppressLocalEcho) return;

            if (currentMode == OnlineGameMode.Coop2P)
            {
                SendPeerPacket($"DISH|{roomCode}|{(int)dishType}");
            }
        }

        private void HandleLocalCustomerFinished(Customer2D customer, bool wasSatisfied, int reward)
        {
            if (!IsActiveOnlineSession || suppressLocalEcho) return;

            if (currentMode == OnlineGameMode.Coop2P)
            {
                if (wasSatisfied)
                {
                    int goldDelta = Mathf.Max(20, reward);
                    SendPeerPacket($"COOP_SERVE|{roomCode}|{goldDelta}");
                }
            }
            else if (currentMode == OnlineGameMode.Duel1v1 && !duelFinished)
            {
                if (wasSatisfied)
                {
                    bool greenBonus = customer != null && customer.PatienceRatio >= customer.CurrentGreenRatioThreshold;
                    int points = Mathf.Max(20, reward) + (greenBonus ? 10 : 5);
                    myDuelScore += points;
                }
                else
                {
                    myDuelScore = Mathf.Max(0, myDuelScore - 15);
                }

                SendPeerPacket($"SCORE|{roomCode}|{myDuelScore}");
                OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, duelTimeRemaining);
            }
        }

        public IngredientType GetNextDeterministicDuelDish(int tableIndex, IngredientType fallback)
        {
            if (GameManager2D.Instance == null) return fallback;

            var unlocked = GameManager2D.Instance.GetUnlockedDishes();
            if (unlocked == null || unlocked.Count == 0) return fallback;

            if (!tableOrderCounters.TryGetValue(tableIndex, out int step))
            {
                step = 0;
            }
            tableOrderCounters[tableIndex] = step + 1;

            int hash = Mathf.Abs((matchOrderSeed * 31) + (tableIndex * 97) + (step * 131));
            return unlocked[hash % unlocked.Count];
        }

        private void Update()
        {
            DrainIncomingUdpMessages();

            UpdateUgsSessionLifecycle();

            if (connectionState == OnlineConnectionState.Connecting || connectionState == OnlineConnectionState.WaitingForPartner)
            {
                heartbeatTimer += Time.unscaledDeltaTime;
                if (heartbeatTimer >= 1.1f)
                {
                    heartbeatTimer = 0f;
                    if (!isHost && !string.IsNullOrEmpty(roomCode))
                    {
                        BroadcastUdpPacket($"JOIN|{roomCode}|{(int)currentMode}|{SystemInfo.deviceName}");
                    }
                    else if (isHost && !string.IsNullOrEmpty(roomCode))
                    {
                        BroadcastUdpPacket($"HOST_BEACON|{roomCode}|{(int)currentMode}|{selectedPlanetIndex}|{matchOrderSeed}");
                    }
                }
                return;
            }

            if (!IsActiveOnlineSession) return;
            if (GameManager2D.IsGamePaused || Time.timeScale <= 0.0001f) return;

            if (currentMode == OnlineGameMode.Duel1v1 && !duelFinished)
            {
                duelTimeRemaining -= Time.deltaTime;
                if (isBotPartner)
                {
                    UpdateDuelRivalBot();
                }

                if (duelTimeRemaining <= 0f)
                {
                    duelTimeRemaining = 0f;
                    CompleteDuelMatch();
                }
                else
                {
                    OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, duelTimeRemaining);
                }
            }
            else if (currentMode == OnlineGameMode.Coop2P && isBotPartner)
            {
                UpdateCoopPartnerBot();
            }
        }

        private void UpdateCoopPartnerBot()
        {
            botActionTimer -= Time.deltaTime;
            if (botActionTimer > 0f) return;

            botActionTimer = UnityEngine.Random.Range(9.5f, 14.0f);

            // Toggle partner room organically and help either cook a needed dish or take a waiting order!
            partnerRoom = partnerRoom == RoomView.Kitchen ? RoomView.ServiceArea : RoomView.Kitchen;
            OnSessionStateChanged?.Invoke();

            var customers = FindObjectsByType<Customer2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < customers.Length; i++)
            {
                var c = customers[i];
                if (c != null && c.IsWaitingToOrder)
                {
                    c.TryTakeOrder(askedByWaiter: true);
                    return;
                }
            }

            for (int i = 0; i < customers.Length; i++)
            {
                var c = customers[i];
                if (c != null && c.IsWaitingForFood && ServiceOrderManager2D.Instance != null && !ServiceOrderManager2D.Instance.HasReadyDish(c.DesiredDish))
                {
                    suppressLocalEcho = true;
                    ServiceOrderManager2D.Instance.AddReadyDish(c.DesiredDish);
                    suppressLocalEcho = false;

                    if (RoomNavigationManager2D.Instance != null && RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
                    {
                        ServiceOrderManager2D.Instance.EnsureDishesAvailableInDiningRoom();
                    }

                    var hud = FindAnyObjectByType<UI.GameHUD2D>();
                    if (hud != null)
                    {
                        string dishShort = LocalizationManager2D.GetDishShortName(c.DesiredDish);
                        hud.ShowAlertBanner(
                            $"🤝 Co-op: {partnerName} -> +1 {dishShort}!",
                            new Color(0.14f, 0.46f, 0.56f, 0.96f),
                            Color.white,
                            2.4f
                        );
                    }
                    return;
                }
            }
        }

        private void UpdateDuelRivalBot()
        {
            botActionTimer -= Time.deltaTime;
            if (botActionTimer > 0f) return;

            botActionTimer = UnityEngine.Random.Range(6.8f, 11.2f);
            int basePts = selectedPlanetIndex == 2 ? 30 : 25;
            int tipPts = UnityEngine.Random.value > 0.35f ? 10 : 5;
            rivalDuelScore += basePts + tipPts;
            OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, duelTimeRemaining);
        }

        private void CompleteDuelMatch()
        {
            if (duelFinished) return;
            duelFinished = true;

            SendPeerPacket($"SCORE|{roomCode}|{myDuelScore}");
            OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, 0f);

            bool didWin = myDuelScore > rivalDuelScore;
            bool isDraw = myDuelScore == rivalDuelScore;

            if (didWin)
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.AddCredits(DuelWinGoldReward);
                }
                if (ChefExperienceManager2D.Instance != null)
                {
                    ChefExperienceManager2D.Instance.AwardXp(DuelWinXpReward, Vector3.zero, true);
                }
            }
            else
            {
                int bonusGold = isDraw ? 25 : 0;
                if (bonusGold > 0 && GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.AddCredits(bonusGold);
                }
                if (ChefExperienceManager2D.Instance != null)
                {
                    ChefExperienceManager2D.Instance.AwardXp(DuelConsolationXpReward, Vector3.zero, false);
                }
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            OnDuelCompleted?.Invoke(myDuelScore, rivalDuelScore, didWin);
        }

        #region Lightweight UDP Peer Discovery & Live Sync

        private void StartUdpSocket()
        {
            CloseUdpSocket();
            try
            {
                udpClient = new UdpClient();
                udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udpClient.EnableBroadcast = true;
                udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, LanUdpPort));
                udpClient.BeginReceive(OnUdpDataReceived, udpClient);
            }
            catch (Exception)
            {
                // Fallback to ephemeral port if 47777 is already bound on the same machine
                try
                {
                    udpClient = new UdpClient(0);
                    udpClient.EnableBroadcast = true;
                    udpClient.BeginReceive(OnUdpDataReceived, udpClient);
                }
                catch (Exception)
                {
                    udpClient = null;
                }
            }
        }

        private void CloseUdpSocket()
        {
            if (udpClient == null) return;
            try
            {
                udpClient.Close();
            }
            catch (Exception) { }
            udpClient = null;
        }

        private void OnUdpDataReceived(IAsyncResult ar)
        {
            var client = ar.AsyncState as UdpClient;
            if (client == null || client != udpClient) return;

            try
            {
                IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = client.EndReceive(ar, ref sender);
                if (data != null && data.Length > 0)
                {
                    string msg = Encoding.UTF8.GetString(data);
                    lock (queueLock)
                    {
                        incomingMessages.Enqueue(sender.Address + ":" + sender.Port + "||" + msg);
                    }
                }
            }
            catch (Exception)
            {
                return;
            }

            try
            {
                client.BeginReceive(OnUdpDataReceived, client);
            }
            catch (Exception) { }
        }

        private void BroadcastUdpPacket(string payload)
        {
            if (udpClient == null || string.IsNullOrEmpty(payload)) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes("KOS1|" + payload);
                udpClient.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, LanUdpPort));
            }
            catch (Exception) { }
        }

        private void SendPeerPacket(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;

            if (activeUgsSession != null && IsActiveOnlineSession)
            {
                EnqueueUgsCommand(payload);
            }

            if (udpClient == null) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes("KOS1|" + payload);
                if (remotePeerEndpoint != null)
                {
                    udpClient.Send(bytes, bytes.Length, remotePeerEndpoint);
                }
                else
                {
                    udpClient.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, LanUdpPort));
                }
            }
            catch (Exception) { }
        }

        private void DrainIncomingUdpMessages()
        {
            while (true)
            {
                string raw;
                lock (queueLock)
                {
                    if (incomingMessages.Count == 0) break;
                    raw = incomingMessages.Dequeue();
                }

                int sep = raw.IndexOf("||", StringComparison.Ordinal);
                if (sep <= 0) continue;
                string endpointStr = raw.Substring(0, sep);
                string packet = raw.Substring(sep + 2);
                if (!packet.StartsWith("KOS1|", StringComparison.Ordinal)) continue;

                string[] parts = packet.Substring(5).Split('|');
                if (parts.Length < 2) continue;

                ProcessPeerCommand(endpointStr, parts);
            }
        }

        private void ProcessPeerCommand(string senderEndpoint, string[] parts)
        {
            string cmd = parts[0];

            if (cmd == "JOIN" && isHost && connectionState == OnlineConnectionState.WaitingForPartner && parts.Length >= 3)
            {
                string joinCode = parts[1];
                if (string.Equals(joinCode, roomCode, StringComparison.OrdinalIgnoreCase))
                {
                    if (TryParseEndpoint(senderEndpoint, out var ep))
                    {
                        remotePeerEndpoint = ep;
                    }
                    partnerName = parts.Length >= 4 && !string.IsNullOrEmpty(parts[3]) ? parts[3] : "Chef #2";
                    isBotPartner = false;
                    SendPeerPacket($"START|{roomCode}|{(int)currentMode}|{selectedPlanetIndex}|{matchOrderSeed}|{SystemInfo.deviceName}");
                    LaunchMatchScene();
                }
            }
            else if (cmd == "QUICK" && connectionState == OnlineConnectionState.WaitingForPartner && parts.Length >= 5)
            {
                int incomingMode = int.TryParse(parts[1], out int m) ? m : 1;
                string otherCode = parts[2];
                if (incomingMode == (int)currentMode && !string.Equals(otherCode, roomCode, StringComparison.OrdinalIgnoreCase))
                {
                    // Deterministic tie-breaker so one becomes client and joins the other!
                    if (string.CompareOrdinal(roomCode, otherCode) < 0)
                    {
                        isHost = false;
                        roomCode = otherCode;
                        if (int.TryParse(parts[3], out int pIdx)) selectedPlanetIndex = pIdx;
                        if (int.TryParse(parts[4], out int seed)) matchOrderSeed = seed;
                        if (TryParseEndpoint(senderEndpoint, out var ep)) remotePeerEndpoint = ep;
                        SendPeerPacket($"JOIN|{roomCode}|{(int)currentMode}|{SystemInfo.deviceName}");
                    }
                }
            }
            else if (cmd == "START" && !isHost && (connectionState == OnlineConnectionState.Connecting || connectionState == OnlineConnectionState.WaitingForPartner) && parts.Length >= 5)
            {
                if (string.Equals(parts[1], roomCode, StringComparison.OrdinalIgnoreCase))
                {
                    if (TryParseEndpoint(senderEndpoint, out var ep)) remotePeerEndpoint = ep;
                    if (int.TryParse(parts[2], out int m)) currentMode = (OnlineGameMode)m;
                    if (int.TryParse(parts[3], out int pIdx)) selectedPlanetIndex = pIdx;
                    if (int.TryParse(parts[4], out int seed)) matchOrderSeed = seed;
                    partnerName = parts.Length >= 6 && !string.IsNullOrEmpty(parts[5]) ? parts[5] : "Host Chef";
                    isBotPartner = false;
                    LaunchMatchScene();
                }
            }
            else if (cmd == "ROOM" && IsActiveOnlineSession && parts.Length >= 3 && string.Equals(parts[1], roomCode, StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(parts[2], out int r))
                {
                    partnerRoom = (RoomView)r;
                    OnSessionStateChanged?.Invoke();
                }
            }
            else if (cmd == "DISH" && IsActiveOnlineSession && currentMode == OnlineGameMode.Coop2P && parts.Length >= 3 && string.Equals(parts[1], roomCode, StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(parts[2], out int dType) && ServiceOrderManager2D.Instance != null)
                {
                    var dish = (IngredientType)dType;
                    suppressLocalEcho = true;
                    ServiceOrderManager2D.Instance.AddReadyDish(dish);
                    suppressLocalEcho = false;

                    if (RoomNavigationManager2D.Instance != null && RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
                    {
                        ServiceOrderManager2D.Instance.EnsureDishesAvailableInDiningRoom();
                    }
                }
            }
            else if (cmd == "COOP_SERVE" && IsActiveOnlineSession && currentMode == OnlineGameMode.Coop2P && parts.Length >= 3 && string.Equals(parts[1], roomCode, StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(parts[2], out int gold) && gold > 0)
                {
                    if (GameManager2D.Instance != null) GameManager2D.Instance.AddCredits(gold);
                    if (ChefExperienceManager2D.Instance != null) ChefExperienceManager2D.Instance.AwardXp(14, Vector3.zero, false);
                }
            }
            else if (cmd == "SCORE" && IsActiveOnlineSession && currentMode == OnlineGameMode.Duel1v1 && parts.Length >= 3 && string.Equals(parts[1], roomCode, StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(parts[2], out int rScore))
                {
                    rivalDuelScore = Mathf.Max(0, rScore);
                    OnDuelStateUpdated?.Invoke(myDuelScore, rivalDuelScore, duelTimeRemaining);
                }
            }
        }

        private static bool TryParseEndpoint(string str, out IPEndPoint endpoint)
        {
            endpoint = null;
            int idx = str.LastIndexOf(':');
            if (idx <= 0) return false;
            if (IPAddress.TryParse(str.Substring(0, idx), out var ip) && int.TryParse(str.Substring(idx + 1), out int port))
            {
                endpoint = new IPEndPoint(ip, port);
                return true;
            }
            return false;
        }

        #endregion

        #region Unity Gaming Services (Multiplayer Sessions 2.5) Cloud Integration

        private void TryCreateUgsLobbyAndRelayIfAvailable()
        {
            _ = CreateUgsRoomAsync();
        }

        private void TryJoinUgsByCodeIfAvailable(string code)
        {
            _ = JoinUgsRoomByCodeAsync(code);
        }

        private void TryQuickJoinOrHostUgsIfAvailable()
        {
            _ = QuickJoinOrHostUgsAsync();
        }

        private async Task<bool> EnsureUgsInitializedAsync()
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                return false;
            }

            if (string.IsNullOrEmpty(Application.cloudProjectId))
            {
                return false;
            }

            if (ugsInitialized && AuthenticationService.Instance.IsSignedIn)
            {
                return true;
            }

            if (ugsInitInProgress)
            {
                float waitStart = Time.realtimeSinceStartup;
                while (ugsInitInProgress && Time.realtimeSinceStartup - waitStart < 10f)
                {
                    await Task.Delay(50);
                }
                return ugsInitialized && AuthenticationService.Instance.IsSignedIn;
            }

            ugsInitInProgress = true;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                ugsInitialized = AuthenticationService.Instance.IsSignedIn;
                return ugsInitialized;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSessionManager2D] UGS init failed (LAN fallback remains active): {ex.Message}");
                return false;
            }
            finally
            {
                ugsInitInProgress = false;
            }
        }

        private SessionOptions BuildUgsSessionOptions(bool isPrivate)
        {
            return new SessionOptions
            {
                Name = $"KOS_{roomCode}",
                MaxPlayers = 2,
                IsPrivate = isPrivate,
                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    { "mode", new SessionProperty(((int)currentMode).ToString(), VisibilityPropertyOptions.Public, PropertyIndex.String1) },
                    { "planet", new SessionProperty(selectedPlanetIndex.ToString(), VisibilityPropertyOptions.Public) },
                    { "seed", new SessionProperty(matchOrderSeed.ToString(), VisibilityPropertyOptions.Member) },
                    { "hostName", new SessionProperty(SystemInfo.deviceName, VisibilityPropertyOptions.Member) }
                },
                PlayerProperties = new Dictionary<string, PlayerProperty>
                {
                    { "name", new PlayerProperty(SystemInfo.deviceName, VisibilityPropertyOptions.Member) }
                }
            };
        }

        private async Task CreateUgsRoomAsync()
        {
            if (!await EnsureUgsInitializedAsync()) return;
            try
            {
                var options = BuildUgsSessionOptions(isPrivate: true);
                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                AttachUgsSession(session, isSessionHost: true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSessionManager2D] UGS CreateSessionAsync failed: {ex.Message}");
            }
        }

        private async Task JoinUgsRoomByCodeAsync(string code)
        {
            if (!await EnsureUgsInitializedAsync()) return;
            try
            {
                var joinOptions = new JoinSessionOptions
                {
                    PlayerProperties = new Dictionary<string, PlayerProperty>
                    {
                        { "name", new PlayerProperty(SystemInfo.deviceName, VisibilityPropertyOptions.Member) }
                    }
                };
                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code, joinOptions);
                AttachUgsSession(session, isSessionHost: false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSessionManager2D] UGS JoinSessionByCodeAsync failed: {ex.Message}");
            }
        }

        private async Task QuickJoinOrHostUgsAsync()
        {
            if (!await EnsureUgsInitializedAsync()) return;
            try
            {
                var quickOptions = new QuickJoinOptions
                {
                    CreateSession = true,
                    Timeout = TimeSpan.FromSeconds(10),
                    Filters = new List<FilterOption>
                    {
                        new FilterOption(FilterField.StringIndex1, ((int)currentMode).ToString(), FilterOperation.Equal)
                    }
                };
                var sessionOptions = BuildUgsSessionOptions(isPrivate: false);
                var session = await MultiplayerService.Instance.MatchmakeSessionAsync(quickOptions, sessionOptions);
                AttachUgsSession(session, isSessionHost: session.IsHost);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSessionManager2D] UGS MatchmakeSessionAsync failed: {ex.Message}");
            }
        }

        private void AttachUgsSession(ISession session, bool isSessionHost)
        {
            if (session == null) return;

            DetachUgsSessionEvents(activeUgsSession);
            activeUgsSession = session;
            ugsLocalCmdSeq = 0;
            ugsLastRemoteCmdSeq = 0;
            lock (queueLock)
            {
                ugsOutgoingCmds.Clear();
            }

            if (!string.IsNullOrEmpty(session.Code))
            {
                roomCode = session.Code.ToUpperInvariant();
            }

            isHost = isSessionHost;
            isBotPartner = false;

            if (!isSessionHost)
            {
                ApplyUgsSessionMetadata(session);
            }

            session.PlayerJoined += HandleUgsPlayerJoined;
            session.PlayerPropertiesChanged += HandleUgsPlayerPropertiesChanged;
            session.PlayerLeaving += HandleUgsPlayerLeft;
            session.Deleted += HandleUgsSessionEnded;
            session.RemovedFromSession += HandleUgsSessionEnded;

            if (!isSessionHost || session.PlayerCount >= 2)
            {
                ReadPartnerNameFromSession(session);
                ugsPendingLaunch = true;
            }

            OnSessionStateChanged?.Invoke();
        }

        private void DetachUgsSessionEvents(ISession session)
        {
            if (session == null) return;
            session.PlayerJoined -= HandleUgsPlayerJoined;
            session.PlayerPropertiesChanged -= HandleUgsPlayerPropertiesChanged;
            session.PlayerLeaving -= HandleUgsPlayerLeft;
            session.Deleted -= HandleUgsSessionEnded;
            session.RemovedFromSession -= HandleUgsSessionEnded;
        }

        private void ApplyUgsSessionMetadata(ISession session)
        {
            if (session == null || session.Properties == null) return;

            if (session.Properties.TryGetValue("mode", out var modeProp) && int.TryParse(modeProp.Value, out int m))
            {
                currentMode = (OnlineGameMode)m;
            }
            if (session.Properties.TryGetValue("planet", out var planetProp) && int.TryParse(planetProp.Value, out int pIdx))
            {
                selectedPlanetIndex = pIdx == 2 ? 2 : 1;
            }
            if (session.Properties.TryGetValue("seed", out var seedProp) && int.TryParse(seedProp.Value, out int s))
            {
                matchOrderSeed = s;
            }
            if (session.Properties.TryGetValue("hostName", out var hostProp) && !string.IsNullOrEmpty(hostProp.Value))
            {
                partnerName = hostProp.Value;
            }
        }

        private void ReadPartnerNameFromSession(ISession session)
        {
            if (session == null || session.Players == null) return;
            string myId = AuthenticationService.Instance.PlayerId;
            for (int i = 0; i < session.Players.Count; i++)
            {
                var p = session.Players[i];
                if (p == null || p.Id == myId) continue;
                if (p.Properties != null && p.Properties.TryGetValue("name", out var nameProp) && !string.IsNullOrEmpty(nameProp.Value))
                {
                    partnerName = nameProp.Value;
                }
                else
                {
                    partnerName = isHost ? "Chef #2" : "Host Chef";
                }
                return;
            }
        }

        private void HandleUgsPlayerJoined(string playerId)
        {
            if (activeUgsSession == null) return;
            ReadPartnerNameFromSession(activeUgsSession);
            if (activeUgsSession.PlayerCount >= 2 && (connectionState == OnlineConnectionState.WaitingForPartner || connectionState == OnlineConnectionState.Connecting))
            {
                ugsPendingLaunch = true;
            }
        }

        private void HandleUgsPlayerPropertiesChanged()
        {
            ugsPendingSessionRefresh = true;
        }

        private void HandleUgsPlayerLeft(string playerId)
        {
            if (IsActiveOnlineSession && !isBotPartner)
            {
                Debug.Log("[OnlineSessionManager2D] Remote UGS player left session.");
            }
        }

        private void HandleUgsSessionEnded()
        {
            activeUgsSession = null;
        }

        private void EnqueueUgsCommand(string payload)
        {
            if (activeUgsSession == null || string.IsNullOrEmpty(payload)) return;
            lock (queueLock)
            {
                ugsLocalCmdSeq++;
                ugsOutgoingCmds.Enqueue($"{ugsLocalCmdSeq}:{payload}");
            }
        }

        private void UpdateUgsSessionLifecycle()
        {
            if (ugsPendingLaunch)
            {
                ugsPendingLaunch = false;
                if (connectionState == OnlineConnectionState.WaitingForPartner || connectionState == OnlineConnectionState.Connecting)
                {
                    isBotPartner = false;
                    LaunchMatchScene();
                    return;
                }
            }

            if (activeUgsSession == null) return;

            if (ugsPendingSessionRefresh)
            {
                ugsPendingSessionRefresh = false;
                ProcessRemoteUgsPlayerCommands();
            }

            ugsFlushTimer += Time.unscaledDeltaTime;
            if (!ugsFlushInProgress && ugsFlushTimer >= 0.35f)
            {
                bool hasOutgoing;
                lock (queueLock)
                {
                    hasOutgoing = ugsOutgoingCmds.Count > 0;
                }

                if (hasOutgoing)
                {
                    ugsFlushTimer = 0f;
                    _ = FlushUgsOutgoingCommandsAsync();
                }
            }
        }

        private void ProcessRemoteUgsPlayerCommands()
        {
            if (activeUgsSession == null || activeUgsSession.Players == null) return;
            string myId = AuthenticationService.Instance.PlayerId;

            for (int i = 0; i < activeUgsSession.Players.Count; i++)
            {
                var player = activeUgsSession.Players[i];
                if (player == null || player.Id == myId || player.Properties == null) continue;
                if (!player.Properties.TryGetValue("cmd", out var cmdProp) || string.IsNullOrEmpty(cmdProp.Value)) continue;

                string[] lines = cmdProp.Value.Split('\n');
                for (int j = 0; j < lines.Length; j++)
                {
                    string line = lines[j];
                    int colonIdx = line.IndexOf(':');
                    if (colonIdx <= 0) continue;
                    if (!int.TryParse(line.Substring(0, colonIdx), out int seq)) continue;
                    if (seq <= ugsLastRemoteCmdSeq) continue;

                    ugsLastRemoteCmdSeq = seq;
                    string payload = line.Substring(colonIdx + 1);
                    if (!string.IsNullOrEmpty(payload))
                    {
                        ProcessPeerCommand("ugs", payload.Split('|'));
                    }
                }
            }
        }

        private async Task FlushUgsOutgoingCommandsAsync()
        {
            if (activeUgsSession == null || ugsFlushInProgress) return;
            ugsFlushInProgress = true;
            try
            {
                var sb = new StringBuilder();
                lock (queueLock)
                {
                    while (ugsOutgoingCmds.Count > 0)
                    {
                        if (sb.Length > 0) sb.Append('\n');
                        sb.Append(ugsOutgoingCmds.Dequeue());
                    }
                }

                if (sb.Length > 0 && activeUgsSession.CurrentPlayer != null)
                {
                    activeUgsSession.CurrentPlayer.SetProperty("cmd", new PlayerProperty(sb.ToString(), VisibilityPropertyOptions.Member));
                    await activeUgsSession.SaveCurrentPlayerDataAsync();
                }
            }
            catch (Exception) { }
            finally
            {
                ugsFlushInProgress = false;
            }
        }

        private async void CleanupUgsSessionAsync()
        {
            var session = activeUgsSession;
            activeUgsSession = null;
            ugsPendingLaunch = false;
            ugsPendingSessionRefresh = false;
            lock (queueLock)
            {
                ugsOutgoingCmds.Clear();
            }

            if (session == null) return;
            DetachUgsSessionEvents(session);
            try
            {
                if (session.IsHost)
                {
                    await session.AsHost().DeleteAsync();
                }
                else
                {
                    await session.LeaveAsync();
                }
            }
            catch (Exception) { }
        }

        #endregion

        private static string GenerateRoomCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            char[] buf = new char[6];
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
            }
            return new string(buf);
        }

        private static string NormalizeCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var sb = new StringBuilder(8);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = char.ToUpperInvariant(raw[i]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}

using System;
using System.Text;
using SpaceKitchen.Localization;
using UnityEngine;

#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Google Play Games Services (GPGS v2 / com.google.play.games v2.x) manager for:
    /// - Optional player sign-in & silent reconnect on startup if opted in
    /// - Cloud Save (Saved Games) JSON snapshot sync & monotonic progress merge
    /// - 18 Achievement mappings (6 quest tracks x 3 tiers) + Achievements UI
    /// - Play Games Events hook for Store LiveOps / retention tracking
    /// Uses native PlayGamesPlatform on Android device builds and a local cloud-cache simulation inside the Unity Editor.
    /// </summary>
    [DisallowMultipleComponent]
    public class GooglePlayGamesManager2D : MonoBehaviour
    {
        public static GooglePlayGamesManager2D Instance { get; private set; }

        private const string CloudSaveFileName = "SpaceKitchen_CloudSave_v1";
        private const string PlaceholderPrefix = "CgkI_REPLACE_";
        private const float CloudSaveDebounceSeconds = 1.5f;

        // Replace these placeholder IDs after registering your Achievements in Google Play Console (4 tracks x 3 tiers)
        private static readonly string[,] DefaultAchievementIds = new string[QuestManager2D.TrackCount, QuestManager2D.TiersPerTrack]
        {
            { "CgkI_REPLACE_SERVED_1", "CgkI_REPLACE_SERVED_2", "CgkI_REPLACE_SERVED_3" },
            { "CgkI_REPLACE_COOK_1", "CgkI_REPLACE_COOK_2", "CgkI_REPLACE_COOK_3" },
            { "CgkI_REPLACE_TIPS_1", "CgkI_REPLACE_TIPS_2", "CgkI_REPLACE_TIPS_3" },
            { "CgkI_REPLACE_EMPIRE_1", "CgkI_REPLACE_EMPIRE_2", "CgkI_REPLACE_EMPIRE_3" }
        };

        // Optional Play Games Events IDs (register in Play Console -> Play Games Services -> Events)
        public const string EventOrdersServedId = "CgkI_REPLACE_EVENT_SERVED";
        public const string EventDishesUnlockedId = "CgkI_REPLACE_EVENT_DISHES";

        // Google Play Games Leaderboard ID for Galactic Chef XP ("Galaktik Şef Sıralaması")
        public const string LeaderboardChefXpId = "CgkI37OBh98bEAIQAQ";

        public const int FirstConnectBonusGold = 50;
        public const int DailyLeaderboardSyncBonusGold = 15;
        public const int DailyLeaderboardSyncBonusXp = 10;

        public bool IsAuthenticated { get; private set; }
        public bool IsBusy { get; private set; }
        public string PlayerDisplayName { get; private set; } = string.Empty;

        public bool IsNativePluginAvailable
        {
            get
            {
#if UNITY_ANDROID
                return true;
#else
                return false;
#endif
            }
        }

        public event Action OnStateChanged;

        private bool sdkActivated;
        private bool hasPendingCloudSave;
        private float pendingCloudSaveTimer;
        private string pendingCloudSaveReason = string.Empty;
        private bool loggedPlaceholderAchievementWarning;
        private float sessionStartRealtime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            EnsureInstance();
        }

        public static GooglePlayGamesManager2D EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            var existing = FindAnyObjectByType<GooglePlayGamesManager2D>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("GooglePlayGamesManager2D");
            Instance = go.AddComponent<GooglePlayGamesManager2D>();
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
            sessionStartRealtime = Time.realtimeSinceStartup;

            InitializePlatform();

#if UNITY_ANDROID && !UNITY_EDITOR
            // Always run standard GPGS v2 startup authentication on Android device builds
            TrySilentReconnect();
#else
            // In Editor, restore connection only if previously opted in
            if (SaveDataManager2D.IsGpgsUserConnected())
            {
                TrySilentReconnect();
            }
#endif
        }

        private void Update()
        {
            if (!hasPendingCloudSave)
            {
                return;
            }

            pendingCloudSaveTimer -= Time.unscaledDeltaTime;
            if (pendingCloudSaveTimer <= 0f)
            {
                string reason = pendingCloudSaveReason;
                hasPendingCloudSave = false;
                pendingCloudSaveReason = string.Empty;
                SaveToCloud(reason);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && hasPendingCloudSave)
            {
                FlushPendingCloudSave();
            }
        }

        private void OnApplicationQuit()
        {
            if (hasPendingCloudSave)
            {
                FlushPendingCloudSave();
            }
        }

        private void InitializePlatform()
        {
            if (sdkActivated)
            {
                return;
            }

            sdkActivated = true;

#if UNITY_ANDROID && !UNITY_EDITOR
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();
#endif
        }

        private void TrySilentReconnect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            IsBusy = true;
            NotifyStateChanged();
            PlayGamesPlatform.Instance.Authenticate(status =>
            {
                IsBusy = false;
                if (status == SignInStatus.Success)
                {
                    SaveDataManager2D.SetGpgsUserConnected(true);
                    OnNativeSignInSucceeded(syncCloud: true, onComplete: null);
                }
                else
                {
                    IsAuthenticated = false;
                    PlayerDisplayName = string.Empty;
                    NotifyStateChanged();
                }
            });
#else
            IsAuthenticated = true;
            PlayerDisplayName = "Space Chef";
            MergeWithLocalCloudCache();
            NotifyStateChanged();
#endif
        }

        /// <summary>
        /// Called from Settings or Quests modal button.
        /// Connects Play Games if not signed in yet; if already connected, runs a cloud sync & achievement flush.
        /// </summary>
        public void SignInOrSync(Action<bool, string> onComplete = null)
        {
            if (IsBusy)
            {
                return;
            }

            if (IsAuthenticated)
            {
                SyncCloudAndAchievements(onComplete);
                return;
            }

            IsBusy = true;
            NotifyStateChanged();

#if UNITY_ANDROID && !UNITY_EDITOR
            InitializePlatform();
            PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
            {
                if (status == SignInStatus.Success)
                {
                    SaveDataManager2D.SetGpgsUserConnected(true);
                    OnNativeSignInSucceeded(syncCloud: true, onComplete: onComplete);
                }
                else
                {
                    Debug.LogWarning($"[GooglePlayGamesManager2D] ManuallyAuthenticate failed with status: {status}");
                    IsBusy = false;
                    IsAuthenticated = false;
                    PlayerDisplayName = string.Empty;
                    NotifyStateChanged();
                    onComplete?.Invoke(false, LocalizationManager2D.Format("gpgs.toast_signin_status_fmt", status));
                }
            });
#else
            IsBusy = false;
            SaveDataManager2D.SetGpgsUserConnected(true);
            IsAuthenticated = true;
            PlayerDisplayName = "Space Chef";
            MergeWithLocalCloudCache();
            SyncAllUnlockedAchievements();
            string rewardNotice = TryGrantConnectOrDailySyncBonus();
            SubmitChefXpToLeaderboard(PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0));
            NotifyStateChanged();
            string finalMsg = !string.IsNullOrEmpty(rewardNotice)
                ? rewardNotice
                : LocalizationManager2D.Get("gpgs.toast_connected");
            onComplete?.Invoke(true, finalMsg);
#endif
        }

        private void SyncCloudAndAchievements(Action<bool, string> onComplete)
        {
            // Grant any pending first-connect (+50 Gold) or daily sync (+15 Gold) bonus immediately
            // so the player receives their reward even if Saved Games is disabled or slow in Play Console.
            string immediateReward = TryGrantConnectOrDailySyncBonus();
            SubmitChefXpToLeaderboard(PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0));
            SyncAllUnlockedAchievements();
            NotifyStateChanged();

            if (!string.IsNullOrEmpty(immediateReward))
            {
                onComplete?.Invoke(true, immediateReward);
            }

            IsBusy = true;
            NotifyStateChanged();

            LoadAndMergeFromCloud(loadOk =>
            {
                SaveToCloud("manual_sync", saveOk =>
                {
                    string postMergeReward = string.IsNullOrEmpty(immediateReward)
                        ? TryGrantConnectOrDailySyncBonus()
                        : immediateReward;
                    IsBusy = false;
                    NotifyStateChanged();
                    if (string.IsNullOrEmpty(immediateReward))
                    {
                        bool ok = IsAuthenticated || loadOk || saveOk;
                        string msg = ok
                            ? (!string.IsNullOrEmpty(postMergeReward) ? postMergeReward : LocalizationManager2D.Get("gpgs.toast_synced"))
                            : LocalizationManager2D.Get("gpgs.toast_connect_failed");
                        onComplete?.Invoke(ok, msg);
                    }
                });
            });
        }

        public void ScheduleCloudSave(string reason)
        {
            SaveDataManager2D.CaptureLocalSnapshot();
            if (!SaveDataManager2D.IsGpgsUserConnected() && !IsAuthenticated)
            {
                return;
            }

            hasPendingCloudSave = true;
            pendingCloudSaveTimer = CloudSaveDebounceSeconds;
            pendingCloudSaveReason = reason ?? "auto";
        }

        public void FlushPendingCloudSave()
        {
            if (!hasPendingCloudSave)
            {
                return;
            }

            string reason = pendingCloudSaveReason;
            hasPendingCloudSave = false;
            pendingCloudSaveReason = string.Empty;
            SaveToCloud(reason);
        }

        public void SaveToCloud(string reason, Action<bool> onComplete = null)
        {
            string json = SaveDataManager2D.ExportCloudSaveJson();
            PlayerPrefs.SetString(SaveDataManager2D.KeyCloudSnapshotCache, json);
            PlayerPrefs.Save();

            if (!IsAuthenticated && !SaveDataManager2D.IsGpgsUserConnected())
            {
                onComplete?.Invoke(false);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!PlayGamesPlatform.Instance.IsAuthenticated())
            {
                onComplete?.Invoke(false);
                return;
            }

            ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
            if (savedGameClient == null)
            {
                onComplete?.Invoke(false);
                return;
            }

            try
            {
                savedGameClient.OpenWithAutomaticConflictResolution(
                    CloudSaveFileName,
                    DataSource.ReadCacheOrNetwork,
                    ConflictResolutionStrategy.UseMostRecentlySaved,
                    (status, metadata) =>
                    {
                        if (status != SavedGameRequestStatus.Success || metadata == null)
                        {
                            onComplete?.Invoke(false);
                            return;
                        }

                        byte[] bytes = Encoding.UTF8.GetBytes(json);
                        TimeSpan playedSpan = TimeSpan.FromSeconds(Mathf.Max(1f, Time.realtimeSinceStartup - sessionStartRealtime));
                        var builder = new SavedGameMetadataUpdate.Builder()
                            .WithUpdatedPlayedTime(metadata.TotalTimePlayed + playedSpan)
                            .WithUpdatedDescription("Kitchen of Space (" + (string.IsNullOrEmpty(reason) ? "auto" : reason) + ")");

                        sessionStartRealtime = Time.realtimeSinceStartup;
                        savedGameClient.CommitUpdate(metadata, builder.Build(), bytes, (commitStatus, _) =>
                        {
                            onComplete?.Invoke(commitStatus == SavedGameRequestStatus.Success);
                        });
                    });
            }
            catch (Exception)
            {
                onComplete?.Invoke(false);
            }
#else
            onComplete?.Invoke(true);
#endif
        }

        public void LoadAndMergeFromCloud(Action<bool> onComplete = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!PlayGamesPlatform.Instance.IsAuthenticated())
            {
                MergeWithLocalCloudCache();
                onComplete?.Invoke(false);
                return;
            }

            ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
            if (savedGameClient == null)
            {
                MergeWithLocalCloudCache();
                onComplete?.Invoke(false);
                return;
            }

            try
            {
                savedGameClient.OpenWithAutomaticConflictResolution(
                    CloudSaveFileName,
                    DataSource.ReadCacheOrNetwork,
                    ConflictResolutionStrategy.UseMostRecentlySaved,
                    (status, metadata) =>
                    {
                        if (status != SavedGameRequestStatus.Success || metadata == null)
                        {
                            MergeWithLocalCloudCache();
                            onComplete?.Invoke(false);
                            return;
                        }

                        savedGameClient.ReadBinaryData(metadata, (readStatus, data) =>
                        {
                            if (readStatus == SavedGameRequestStatus.Success && data != null && data.Length > 0)
                            {
                                string cloudJson = Encoding.UTF8.GetString(data);
                                if (SaveDataManager2D.ImportAndMergeCloudSaveJson(cloudJson))
                                {
                                    PlayerPrefs.SetString(SaveDataManager2D.KeyCloudSnapshotCache, SaveDataManager2D.ExportCloudSaveJson());
                                    PlayerPrefs.Save();
                                    RefreshActiveManagersAfterCloudMerge();
                                }
                                onComplete?.Invoke(true);
                            }
                            else
                            {
                                SaveToCloud("initial_upload", onComplete);
                            }
                        });
                    });
            }
            catch (Exception)
            {
                MergeWithLocalCloudCache();
                onComplete?.Invoke(false);
            }
#else
            bool merged = MergeWithLocalCloudCache();
            onComplete?.Invoke(merged);
#endif
        }

        public void UnlockQuestTierAchievement(int trackIndex, int tierIndex)
        {
            if (trackIndex < 0 || trackIndex >= QuestManager2D.TrackCount ||
                tierIndex < 0 || tierIndex >= QuestManager2D.TiersPerTrack)
            {
                return;
            }

            string achId = DefaultAchievementIds[trackIndex, tierIndex];
            if (!IsValidConfiguredId(achId))
            {
                if (!loggedPlaceholderAchievementWarning && Debug.isDebugBuild)
                {
                    loggedPlaceholderAchievementWarning = true;
                    Debug.Log($"[GooglePlayGamesManager2D] Quest tier completed (track {trackIndex}, tier {tierIndex}). Replace DefaultAchievementIds placeholders after configuring Play Console GPGS.");
                }
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsAuthenticated || !PlayGamesPlatform.Instance.IsAuthenticated())
            {
                return;
            }

            PlayGamesPlatform.Instance.ReportProgress(achId, 100.0f, success =>
            {
                if (!success && Debug.isDebugBuild)
                {
                    Debug.LogWarning($"[GooglePlayGamesManager2D] Failed to report achievement '{achId}'.");
                }
            });
#endif
        }

        public void SyncAllUnlockedAchievements()
        {
            for (int track = 0; track < QuestManager2D.TrackCount; track++)
            {
                int completedTierCount = Mathf.Clamp(
                    PlayerPrefs.GetInt(SaveDataManager2D.KeyQuestTierPrefix + track, 0),
                    0,
                    QuestManager2D.TiersPerTrack
                );

                for (int tier = 0; tier < completedTierCount; tier++)
                {
                    UnlockQuestTierAchievement(track, tier);
                }
            }
        }

        public void ShowAchievementsUI(Action<bool, string> onFallbackNotice = null)
        {
            if (IsBusy) return;

            if (!IsAuthenticated)
            {
                SignInOrSync((ok, msg) =>
                {
                    if (ok)
                    {
                        OpenNativeAchievementsOrNotify(onFallbackNotice);
                    }
                    else
                    {
                        onFallbackNotice?.Invoke(false, msg);
                    }
                });
                return;
            }

            OpenNativeAchievementsOrNotify(onFallbackNotice);
        }

        private void OpenNativeAchievementsOrNotify(Action<bool, string> onFallbackNotice)
        {
            SyncAllUnlockedAchievements();
            SubmitChefXpToLeaderboard(PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0));
            string bonusMsg = TryGrantConnectOrDailySyncBonus();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (PlayGamesPlatform.Instance.IsAuthenticated())
            {
                if (IsValidConfiguredId(LeaderboardChefXpId))
                {
                    PlayGamesPlatform.Instance.ShowLeaderboardUI(LeaderboardChefXpId);
                }
                else
                {
                    PlayGamesPlatform.Instance.ShowAchievementsUI();
                }
                onFallbackNotice?.Invoke(true, bonusMsg);
                return;
            }
#endif
            string msg = !string.IsNullOrEmpty(bonusMsg)
                ? bonusMsg
                : LocalizationManager2D.Get("gpgs.toast_synced");
            onFallbackNotice?.Invoke(true, msg);
        }

        /// <summary>
        /// Opens the 100% real Google Play Games Native Leaderboard UI showing real players worldwide.
        /// Signs in automatically first if the player is not yet authenticated.
        /// </summary>
        public void ShowRealLeaderboardUI(Action<bool, string> onNotice = null)
        {
            if (IsBusy) return;

            if (!IsAuthenticated)
            {
                SignInOrSync((ok, msg) =>
                {
                    if (ok)
                    {
                        OpenNativeLeaderboardInternal(onNotice);
                    }
                    else
                    {
                        onNotice?.Invoke(false, msg);
                    }
                });
                return;
            }

            OpenNativeLeaderboardInternal(onNotice);
        }

        private void OpenNativeLeaderboardInternal(Action<bool, string> onNotice)
        {
            int currentXp = ChefExperienceManager2D.Instance != null
                ? ChefExperienceManager2D.Instance.TotalXp
                : PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0);
            SubmitChefXpToLeaderboard(currentXp);
            string bonusMsg = TryGrantConnectOrDailySyncBonus();

#if UNITY_ANDROID && !UNITY_EDITOR
            if (PlayGamesPlatform.Instance.IsAuthenticated())
            {
                string resolvedLbId = ResolveRealLeaderboardId();
                if (IsValidConfiguredId(resolvedLbId))
                {
                    PlayGamesPlatform.Instance.ShowLeaderboardUI(resolvedLbId);
                }
                else
                {
                    // Opens Google Play Games's real native Leaderboards list for this app!
                    PlayGamesPlatform.Instance.ShowLeaderboardUI();
                }
                onNotice?.Invoke(true, bonusMsg);
                return;
            }
            onNotice?.Invoke(false, LocalizationManager2D.Get("gpgs.toast_connect_failed"));
#else
            string editorMsg = !string.IsNullOrEmpty(bonusMsg)
                ? bonusMsg
                : LocalizationManager2D.Get("lb.editor_sim_notice");
            onNotice?.Invoke(true, editorMsg);
#endif
        }

        private static string ResolveRealLeaderboardId()
        {
            if (IsValidConfiguredId(LeaderboardChefXpId))
            {
                return LeaderboardChefXpId;
            }

            // Auto-detect from GPGSIds.cs if generated via Window -> Google Play Games -> Setup -> Android setup
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var gpgsType = asm.GetType("GPGSIds");
                    if (gpgsType == null) continue;
                    foreach (var field in gpgsType.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    {
                        if (field.FieldType == typeof(string) && field.Name.StartsWith("leaderboard_", StringComparison.OrdinalIgnoreCase))
                        {
                            string val = field.GetValue(null) as string;
                            if (IsValidConfiguredId(val))
                            {
                                return val;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Ignore reflection lookup errors
            }

            return LeaderboardChefXpId;
        }

        public void SubmitChefXpToLeaderboard(int totalXp)
        {
            if (totalXp <= 0) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsAuthenticated || !PlayGamesPlatform.Instance.IsAuthenticated())
            {
                return;
            }
            string resolvedLbId = ResolveRealLeaderboardId();
            if (!IsValidConfiguredId(resolvedLbId))
            {
                return;
            }

            PlayGamesPlatform.Instance.ReportScore(totalXp, resolvedLbId, _ => { });
#endif
        }

        public static bool HasClaimedFirstConnectBonus()
        {
            return PlayerPrefs.GetInt(SaveDataManager2D.KeyGpgsConnectBonusClaimed, 0) == 1;
        }

        /// <summary>
        /// Voluntary online magnet:
        /// - Grants +50 Gold on first Google Play Games sign-in!
        /// - Grants +15 Gold & +10 XP once per day when syncing with Play Games / Leaderboard while online!
        /// </summary>
        public string TryGrantConnectOrDailySyncBonus()
        {
            if (!IsAuthenticated && !SaveDataManager2D.IsGpgsUserConnected())
            {
                return string.Empty;
            }

            // 1. First-time Play Games Connect +50 Gold Bonus
            if (!HasClaimedFirstConnectBonus())
            {
                PlayerPrefs.SetInt(SaveDataManager2D.KeyGpgsConnectBonusClaimed, 1);
                PlayerPrefs.SetString(SaveDataManager2D.KeyGpgsDailySyncDate, DateTime.UtcNow.ToString("yyyy-MM-dd"));
                PlayerPrefs.Save();

                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.AddCredits(FirstConnectBonusGold);
                }
                else
                {
                    int cr = PlayerPrefs.GetInt(SaveDataManager2D.KeyCredits, 30) + FirstConnectBonusGold;
                    PlayerPrefs.SetInt(SaveDataManager2D.KeyCredits, cr);
                    PlayerPrefs.Save();
                }

                if (ChefExperienceManager2D.Instance != null)
                {
                    ChefExperienceManager2D.Instance.AwardXp(25);
                }
                else
                {
                    int xp = PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0) + 25;
                    PlayerPrefs.SetInt(SaveDataManager2D.KeyChefXp, xp);
                    PlayerPrefs.Save();
                }

                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayCookComplete();
                }

                ScheduleCloudSave("first_connect_bonus");
                return LocalizationManager2D.Format("gpgs.bonus_first_connect", FirstConnectBonusGold);
            }

            // 2. Daily Galactic Chef Leaderboard Sync Bonus (+15 Gold, +10 XP) when online
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
                string lastSyncDate = PlayerPrefs.GetString(SaveDataManager2D.KeyGpgsDailySyncDate, string.Empty);
                if (!string.Equals(today, lastSyncDate, StringComparison.Ordinal))
                {
                    PlayerPrefs.SetString(SaveDataManager2D.KeyGpgsDailySyncDate, today);
                    PlayerPrefs.Save();

                    if (GameManager2D.Instance != null)
                    {
                        GameManager2D.Instance.AddCredits(DailyLeaderboardSyncBonusGold);
                    }
                    else
                    {
                        int cr = PlayerPrefs.GetInt(SaveDataManager2D.KeyCredits, 30) + DailyLeaderboardSyncBonusGold;
                        PlayerPrefs.SetInt(SaveDataManager2D.KeyCredits, cr);
                        PlayerPrefs.Save();
                    }

                    if (ChefExperienceManager2D.Instance != null)
                    {
                        ChefExperienceManager2D.Instance.AwardXp(DailyLeaderboardSyncBonusXp);
                    }
                    else
                    {
                        int xp = PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0) + DailyLeaderboardSyncBonusXp;
                        PlayerPrefs.SetInt(SaveDataManager2D.KeyChefXp, xp);
                        PlayerPrefs.Save();
                    }

                    if (SoundManager2D.Instance != null)
                    {
                        SoundManager2D.Instance.PlayCookComplete();
                    }

                    ScheduleCloudSave("daily_leaderboard_bonus");
                    return LocalizationManager2D.Format("gpgs.bonus_daily_sync", DailyLeaderboardSyncBonusGold, DailyLeaderboardSyncBonusXp);
                }
            }

            return string.Empty;
        }

        public void RecordPlayGamesEvent(string eventId, uint increment = 1)
        {
            if (increment == 0 || !IsValidConfiguredId(eventId))
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsAuthenticated || !PlayGamesPlatform.Instance.IsAuthenticated())
            {
                return;
            }

            PlayGamesPlatform.Instance.Events?.IncrementEvent(eventId, increment);
#endif
        }

        private bool MergeWithLocalCloudCache()
        {
            string cachedJson = PlayerPrefs.GetString(SaveDataManager2D.KeyCloudSnapshotCache, string.Empty);
            bool applied = false;
            if (!string.IsNullOrEmpty(cachedJson))
            {
                applied = SaveDataManager2D.ImportAndMergeCloudSaveJson(cachedJson);
                if (applied)
                {
                    RefreshActiveManagersAfterCloudMerge();
                }
            }

            string mergedJson = SaveDataManager2D.ExportCloudSaveJson();
            PlayerPrefs.SetString(SaveDataManager2D.KeyCloudSnapshotCache, mergedJson);
            PlayerPrefs.Save();
            return applied || !string.IsNullOrEmpty(mergedJson);
        }

        private static void RefreshActiveManagersAfterCloudMerge()
        {
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.ReloadFromPrefs();
            }

            if (QuestManager2D.Instance != null)
            {
                QuestManager2D.Instance.ReloadFromPrefs();
            }

            if (ChefExperienceManager2D.Instance != null)
            {
                ChefExperienceManager2D.Instance.ReloadFromPrefs();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnNativeSignInSucceeded(bool syncCloud, Action<bool, string> onComplete)
        {
            IsAuthenticated = true;
            PlayerDisplayName = PlayGamesPlatform.Instance.GetUserDisplayName() ?? string.Empty;

            // Grant +50 Gold welcome bonus immediately if user manually clicked Connect or is already in SampleScene!
            string immediateReward = (onComplete != null || GameManager2D.Instance != null)
                ? TryGrantConnectOrDailySyncBonus()
                : string.Empty;

            NotifyStateChanged();

            if (!string.IsNullOrEmpty(immediateReward))
            {
                onComplete?.Invoke(true, immediateReward);
            }

            if (!syncCloud)
            {
                IsBusy = false;
                NotifyStateChanged();
                if (string.IsNullOrEmpty(immediateReward))
                {
                    onComplete?.Invoke(true, BuildStatusToast(true));
                }
                return;
            }

            LoadAndMergeFromCloud(_ =>
            {
                string rewardNotice = !string.IsNullOrEmpty(immediateReward)
                    ? immediateReward
                    : ((onComplete != null || GameManager2D.Instance != null) ? TryGrantConnectOrDailySyncBonus() : string.Empty);
                SubmitChefXpToLeaderboard(PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0));
                SaveToCloud("signin_sync", __ =>
                {
                    SyncAllUnlockedAchievements();
                    IsBusy = false;
                    NotifyStateChanged();
                    if (string.IsNullOrEmpty(immediateReward))
                    {
                        string finalMsg = !string.IsNullOrEmpty(rewardNotice)
                            ? rewardNotice
                            : LocalizationManager2D.Get("gpgs.toast_connected");
                        onComplete?.Invoke(true, finalMsg);
                    }
                });
            });
        }
#endif

        private static string BuildStatusToast(bool connected)
        {
            return connected
                ? LocalizationManager2D.Get("gpgs.toast_synced")
                : LocalizationManager2D.Get("gpgs.toast_connect_failed");
        }

        private static bool IsValidConfiguredId(string id)
        {
            return !string.IsNullOrEmpty(id) && !id.StartsWith(PlaceholderPrefix, StringComparison.Ordinal);
        }

        private void NotifyStateChanged()
        {
            OnStateChanged?.Invoke();
        }
    }
}

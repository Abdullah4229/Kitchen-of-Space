using UnityEngine;
using UnityEngine.UI;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Full-featured Dual-Mode Online Hub Modal in MainMenuScene:
    /// - Tab 1: 2-Player Co-op Kitchen (Room Code / Quick Match + Planet 1 or Planet 2 selection)
    /// - Tab 2: 1v1 Live Cooking Duel (90s live score race + Victory Prize)
    /// </summary>
    [DisallowMultipleComponent]
    public class OnlineHubModalUI2D : MonoBehaviour
    {
        private GameObject modalRoot;
        private Text titleText;
        private Text subtitleText;

        private Button btnTabCoop;
        private Image imgTabCoop;
        private Text txtTabCoop;

        private Button btnTabDuel;
        private Image imgTabDuel;
        private Text txtTabDuel;

        private Text modeDescText;

        private Button btnPlanet1;
        private Image imgPlanet1;
        private Text txtPlanet1;

        private Button btnPlanet2;
        private Image imgPlanet2;
        private Text txtPlanet2;

        private Button btnQuickMatch;
        private Text txtQuickMatch;

        private Button btnCreateRoom;
        private Text txtCreateRoom;

        private InputField inputRoomCode;
        private Text txtPlaceholder;
        private Button btnJoinCode;
        private Text txtJoinCode;

        private Image statusBoxBg;
        private Text roomCodeBadgeText;
        private Text statusText;

        private Button btnStartInstantBot;
        private Text txtStartInstantBot;

        private Button btnCancelLobby;
        private Text txtCancelLobby;

        private Button btnClose;
        private Text txtClose;

        private OnlineGameMode selectedTabMode = OnlineGameMode.Coop2P;
        private int selectedPlanet = 1;
        private string customStatusNote;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public static OnlineHubModalUI2D EnsureOnCanvas(Transform canvasTransform)
        {
            if (canvasTransform == null) return null;
            var existing = canvasTransform.GetComponentInChildren<OnlineHubModalUI2D>(true);
            if (existing != null) return existing;

            var hostGo = new GameObject("Modal_OnlineHub");
            hostGo.transform.SetParent(canvasTransform, false);
            var rt = hostGo.AddComponent<RectTransform>();
            StretchFull(rt);

            var hub = hostGo.AddComponent<OnlineHubModalUI2D>();
            hub.BuildUI(hostGo);
            hostGo.SetActive(false);
            return hub;
        }

        private void OnEnable()
        {
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            OnlineSessionManager2D.EnsureInstance().OnSessionStateChanged += RefreshUI;
            RefreshUI();
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            if (OnlineSessionManager2D.Instance != null)
            {
                OnlineSessionManager2D.Instance.OnSessionStateChanged -= RefreshUI;
            }
        }

        public void Open()
        {
            OnlineSessionManager2D.EnsureInstance();
            customStatusNote = null;
            if (modalRoot == null)
            {
                BuildUI(gameObject);
            }
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            RefreshUI();
        }

        public void Close()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (OnlineSessionManager2D.Instance != null && OnlineSessionManager2D.Instance.IsWaitingInLobby)
            {
                OnlineSessionManager2D.Instance.LeaveSession();
            }

            gameObject.SetActive(false);
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshUI();
        }

        private void BuildUI(GameObject root)
        {
            modalRoot = root;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Dimmed fullscreen backdrop
            var dimImg = root.GetComponent<Image>();
            if (dimImg == null) dimImg = root.AddComponent<Image>();
            dimImg.color = new Color(0.03f, 0.02f, 0.08f, 0.88f);
            dimImg.raycastTarget = true;

            // Main cosmic card (940 x 1360)
            var cardGo = new GameObject("OnlineHub_Card");
            cardGo.transform.SetParent(root.transform, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940f, 1360f);
            cardRt.anchoredPosition = Vector2.zero;

            var cardImg = cardGo.AddComponent<Image>();
            cardImg.color = new Color(0.09f, 0.08f, 0.18f, 0.99f);

            var cardOutline = cardGo.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.32f, 0.78f, 1.0f, 0.90f);
            cardOutline.effectDistance = new Vector2(3f, -3f);

            // Title & Subtitle
            titleText = CreateLabel(cardGo.transform, "Title", font, 36, FontStyle.Bold, new Color(1f, 0.88f, 0.34f, 1f),
                new Vector2(0f, 610f), new Vector2(860f, 58f));
            subtitleText = CreateLabel(cardGo.transform, "Subtitle", font, 21, FontStyle.Normal, new Color(0.80f, 0.88f, 0.98f, 0.95f),
                new Vector2(0f, 558f), new Vector2(860f, 46f));

            // Mode Tabs Row (2P Co-op vs 1v1 Duel)
            btnTabCoop = CreateButton(cardGo.transform, "Btn_TabCoop", font, 24, new Vector2(-215f, 472f), new Vector2(410f, 84f),
                new Color(0.14f, 0.58f, 0.46f, 1f), out imgTabCoop, out txtTabCoop);
            btnTabCoop.onClick.AddListener(() => SelectModeTab(OnlineGameMode.Coop2P));

            btnTabDuel = CreateButton(cardGo.transform, "Btn_TabDuel", font, 24, new Vector2(215f, 472f), new Vector2(410f, 84f),
                new Color(0.20f, 0.18f, 0.32f, 1f), out imgTabDuel, out txtTabDuel);
            btnTabDuel.onClick.AddListener(() => SelectModeTab(OnlineGameMode.Duel1v1));

            // Mode Description Box
            var descBgGo = new GameObject("ModeDesc_Box");
            descBgGo.transform.SetParent(cardGo.transform, false);
            var descRt = descBgGo.AddComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.5f, 0.5f);
            descRt.anchorMax = new Vector2(0.5f, 0.5f);
            descRt.sizeDelta = new Vector2(840f, 128f);
            descRt.anchoredPosition = new Vector2(0f, 344f);
            var descBgImg = descBgGo.AddComponent<Image>();
            descBgImg.color = new Color(0.14f, 0.13f, 0.26f, 0.96f);

            modeDescText = CreateLabel(descBgGo.transform, "DescText", font, 22, FontStyle.Normal, new Color(0.94f, 0.95f, 1f, 1f),
                Vector2.zero, new Vector2(796f, 108f));

            // Planet Selector Row
            btnPlanet1 = CreateButton(cardGo.transform, "Btn_Planet1", font, 22, new Vector2(-215f, 222f), new Vector2(410f, 76f),
                new Color(0.20f, 0.46f, 0.76f, 1f), out imgPlanet1, out txtPlanet1);
            btnPlanet1.onClick.AddListener(() => SelectPlanet(1));

            btnPlanet2 = CreateButton(cardGo.transform, "Btn_Planet2", font, 22, new Vector2(215f, 222f), new Vector2(410f, 76f),
                new Color(0.32f, 0.18f, 0.42f, 1f), out imgPlanet2, out txtPlanet2);
            btnPlanet2.onClick.AddListener(() => SelectPlanet(2));

            // Quick Match + Create Room Row
            btnQuickMatch = CreateButton(cardGo.transform, "Btn_QuickMatch", font, 26, new Vector2(-215f, 106f), new Vector2(410f, 94f),
                new Color(0.95f, 0.70f, 0.16f, 1f), out _, out txtQuickMatch);
            txtQuickMatch.color = new Color(0.14f, 0.08f, 0.02f, 1f);
            btnQuickMatch.onClick.AddListener(HandleQuickMatchClicked);

            btnCreateRoom = CreateButton(cardGo.transform, "Btn_CreateRoom", font, 24, new Vector2(215f, 106f), new Vector2(410f, 94f),
                new Color(0.22f, 0.64f, 0.88f, 1f), out _, out txtCreateRoom);
            btnCreateRoom.onClick.AddListener(HandleCreateRoomClicked);

            // Room Code Input + Join Button Row
            var inputGo = new GameObject("Input_RoomCode");
            inputGo.transform.SetParent(cardGo.transform, false);
            var inputRt = inputGo.AddComponent<RectTransform>();
            inputRt.anchorMin = new Vector2(0.5f, 0.5f);
            inputRt.anchorMax = new Vector2(0.5f, 0.5f);
            inputRt.sizeDelta = new Vector2(470f, 86f);
            inputRt.anchoredPosition = new Vector2(-185f, -12f);
            var inputBg = inputGo.AddComponent<Image>();
            inputBg.color = new Color(0.06f, 0.06f, 0.12f, 1f);
            var inputOutline = inputGo.AddComponent<Outline>();
            inputOutline.effectColor = new Color(0.45f, 0.65f, 0.95f, 0.75f);
            inputOutline.effectDistance = new Vector2(2f, -2f);

            txtPlaceholder = CreateLabel(inputGo.transform, "Placeholder", font, 23, FontStyle.Italic, new Color(0.56f, 0.62f, 0.76f, 0.85f),
                Vector2.zero, new Vector2(430f, 68f));
            var txtInputVal = CreateLabel(inputGo.transform, "Text", font, 30, FontStyle.Bold, new Color(1f, 0.94f, 0.55f, 1f),
                Vector2.zero, new Vector2(430f, 68f));
            txtInputVal.supportRichText = false;

            inputRoomCode = inputGo.AddComponent<InputField>();
            inputRoomCode.textComponent = txtInputVal;
            inputRoomCode.placeholder = txtPlaceholder;
            inputRoomCode.characterLimit = 6;
            inputRoomCode.contentType = InputField.ContentType.Alphanumeric;
            inputRoomCode.onValueChanged.AddListener(v =>
            {
                if (!string.IsNullOrEmpty(v))
                {
                    string upper = v.ToUpperInvariant();
                    if (upper != v) inputRoomCode.text = upper;
                }
            });

            btnJoinCode = CreateButton(cardGo.transform, "Btn_JoinRoom", font, 24, new Vector2(245f, -12f), new Vector2(350f, 86f),
                new Color(0.24f, 0.74f, 0.44f, 1f), out _, out txtJoinCode);
            btnJoinCode.onClick.AddListener(HandleJoinCodeClicked);

            // Live Lobby & Room Code Status Card
            var statusGo = new GameObject("Status_Box");
            statusGo.transform.SetParent(cardGo.transform, false);
            var statusRt = statusGo.AddComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0.5f, 0.5f);
            statusRt.anchorMax = new Vector2(0.5f, 0.5f);
            statusRt.sizeDelta = new Vector2(840f, 220f);
            statusRt.anchoredPosition = new Vector2(0f, -195f);
            statusBoxBg = statusGo.AddComponent<Image>();
            statusBoxBg.color = new Color(0.12f, 0.14f, 0.26f, 0.98f);

            roomCodeBadgeText = CreateLabel(statusGo.transform, "RoomCodeBadge", font, 32, FontStyle.Bold, new Color(1f, 0.88f, 0.28f, 1f),
                new Vector2(0f, 54f), new Vector2(790f, 54f));

            statusText = CreateLabel(statusGo.transform, "StatusText", font, 22, FontStyle.Bold, new Color(0.75f, 0.96f, 0.86f, 1f),
                new Vector2(0f, -28f), new Vector2(790f, 86f));

            // Instant Start w/ Partner Chef / Cancel Wait Row
            btnStartInstantBot = CreateButton(cardGo.transform, "Btn_StartInstant", font, 22, new Vector2(-165f, -372f), new Vector2(510f, 82f),
                new Color(0.26f, 0.68f, 0.48f, 1f), out _, out txtStartInstantBot);
            btnStartInstantBot.onClick.AddListener(HandleInstantStartWithBotClicked);

            btnCancelLobby = CreateButton(cardGo.transform, "Btn_CancelLobby", font, 22, new Vector2(265f, -372f), new Vector2(310f, 82f),
                new Color(0.68f, 0.30f, 0.26f, 1f), out _, out txtCancelLobby);
            btnCancelLobby.onClick.AddListener(HandleLeaveLobbyClicked);

            // Close Button
            btnClose = CreateButton(cardGo.transform, "Btn_CloseHub", font, 26, new Vector2(0f, -565f), new Vector2(460f, 86f),
                new Color(0.78f, 0.22f, 0.26f, 1f), out _, out txtClose);
            btnClose.onClick.AddListener(Close);
        }

        private void SelectModeTab(OnlineGameMode mode)
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            selectedTabMode = mode;
            customStatusNote = null;
            RefreshUI();
        }

        private void SelectPlanet(int planetIdx)
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();

            bool planet2Unlocked = PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1;
            if (planetIdx == 2 && !planet2Unlocked)
            {
                customStatusNote = LocalizationManager2D.Get("online.planet2_locked_hint");
                selectedPlanet = 1;
                RefreshUI();
                return;
            }

            selectedPlanet = planetIdx;
            customStatusNote = null;
            OnlineSessionManager2D.EnsureInstance().SetSelectedPlanet(selectedPlanet);
            RefreshUI();
        }

        private void HandleQuickMatchClicked()
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            customStatusNote = null;
            OnlineSessionManager2D.EnsureInstance().StartQuickMatch(selectedTabMode, selectedPlanet);
            RefreshUI();
        }

        private void HandleCreateRoomClicked()
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            customStatusNote = null;
            OnlineSessionManager2D.EnsureInstance().CreateRoom(selectedTabMode, selectedPlanet);
            RefreshUI();
        }

        private void HandleJoinCodeClicked()
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            string code = inputRoomCode != null ? inputRoomCode.text : string.Empty;
            if (!OnlineSessionManager2D.EnsureInstance().JoinRoomByCode(selectedTabMode, code))
            {
                customStatusNote = LocalizationManager2D.Get("online.status_invalid_code");
            }
            else
            {
                customStatusNote = null;
            }
            RefreshUI();
        }

        private void HandleInstantStartWithBotClicked()
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            var mgr = OnlineSessionManager2D.EnsureInstance();
            mgr.SetSelectedPlanet(selectedPlanet);
            if (mgr.CurrentMode == OnlineGameMode.None)
            {
                mgr.CreateRoom(selectedTabMode, selectedPlanet);
            }
            mgr.ForceStartMatchWithPartnerBot();
        }

        private void HandleLeaveLobbyClicked()
        {
            if (SoundManager2D.Instance != null) SoundManager2D.Instance.PlayButtonClick();
            customStatusNote = null;
            OnlineSessionManager2D.EnsureInstance().LeaveSession();
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (modalRoot == null) return;

            var mgr = OnlineSessionManager2D.EnsureInstance();
            bool isCoop = selectedTabMode == OnlineGameMode.Coop2P;
            bool planet2Unlocked = PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1;
            if (!planet2Unlocked) selectedPlanet = 1;

            if (titleText != null) titleText.text = LocalizationManager2D.Get("online.hub_title");
            if (subtitleText != null) subtitleText.text = LocalizationManager2D.Get("online.hub_subtitle");

            if (txtTabCoop != null) txtTabCoop.text = LocalizationManager2D.Get("online.tab_coop");
            if (txtTabDuel != null) txtTabDuel.text = LocalizationManager2D.Get("online.tab_duel");

            if (imgTabCoop != null)
            {
                imgTabCoop.color = isCoop
                    ? new Color(0.14f, 0.66f, 0.50f, 1f)
                    : new Color(0.16f, 0.16f, 0.28f, 0.92f);
            }
            if (imgTabDuel != null)
            {
                imgTabDuel.color = !isCoop
                    ? new Color(0.86f, 0.28f, 0.26f, 1f)
                    : new Color(0.16f, 0.16f, 0.28f, 0.92f);
            }

            if (modeDescText != null)
            {
                modeDescText.text = LocalizationManager2D.Get(isCoop ? "online.coop_desc" : "online.duel_desc");
            }

            if (txtPlanet1 != null) txtPlanet1.text = LocalizationManager2D.Get("online.planet_select_1");
            if (txtPlanet2 != null)
            {
                string p2Base = LocalizationManager2D.Get("online.planet_select_2");
                txtPlanet2.text = planet2Unlocked ? p2Base : ("🔒 " + p2Base);
            }

            if (imgPlanet1 != null)
            {
                imgPlanet1.color = selectedPlanet == 1
                    ? new Color(0.20f, 0.54f, 0.88f, 1f)
                    : new Color(0.15f, 0.16f, 0.26f, 0.9f);
            }
            if (imgPlanet2 != null)
            {
                imgPlanet2.color = !planet2Unlocked
                    ? new Color(0.22f, 0.18f, 0.28f, 0.72f)
                    : (selectedPlanet == 2
                        ? new Color(0.78f, 0.26f, 0.64f, 1f)
                        : new Color(0.22f, 0.15f, 0.30f, 0.9f));
            }

            if (txtQuickMatch != null) txtQuickMatch.text = LocalizationManager2D.Get("online.btn_quick_match");
            if (txtCreateRoom != null) txtCreateRoom.text = LocalizationManager2D.Get("online.btn_create_room");
            if (txtJoinCode != null) txtJoinCode.text = LocalizationManager2D.Get("online.btn_join_code");
            if (txtPlaceholder != null) txtPlaceholder.text = LocalizationManager2D.Get("online.code_placeholder");
            if (txtCancelLobby != null) txtCancelLobby.text = LocalizationManager2D.Get("online.btn_cancel_wait");
            if (txtClose != null) txtClose.text = LocalizationManager2D.Get("online.btn_close");

            bool isWaiting = mgr.IsWaitingInLobby;
            if (btnStartInstantBot != null)
            {
                btnStartInstantBot.gameObject.SetActive(isWaiting);
            }
            if (btnCancelLobby != null)
            {
                btnCancelLobby.gameObject.SetActive(isWaiting);
                btnCancelLobby.interactable = isWaiting;
            }

            bool isTr = LocalizationManager2D.CurrentLanguage == GameLanguage.Turkish;
            bool isPt = LocalizationManager2D.CurrentLanguage == GameLanguage.Portuguese;
            if (txtStartInstantBot != null)
            {
                txtStartInstantBot.text = isCoop
                    ? (isTr ? "🤖 KİMSE YOKSA BOT ŞEFLE BAŞLA" : (isPt ? "🤖 JOGAR COM CHEF IA" : "🤖 PRACTICE WITH PARTNER BOT"))
                    : (isTr ? "🤖 KİMSE YOKSA BOT RAKİPLE BAŞLA" : (isPt ? "🤖 DUELO CONTRA IA" : "🤖 PRACTICE VS RIVAL BOT"));
            }

            bool hasActiveCode = !string.IsNullOrEmpty(mgr.RoomCode) && mgr.State != OnlineConnectionState.Offline;
            if (roomCodeBadgeText != null)
            {
                roomCodeBadgeText.text = hasActiveCode
                    ? LocalizationManager2D.Format("online.room_code_fmt", mgr.RoomCode)
                    : (isCoop ? LocalizationManager2D.Get("online.tab_coop") : LocalizationManager2D.Get("online.tab_duel"));
            }

            if (statusText != null)
            {
                if (!string.IsNullOrEmpty(customStatusNote))
                {
                    statusText.text = customStatusNote;
                    statusText.color = new Color(1f, 0.82f, 0.42f, 1f);
                }
                else
                {
                    statusText.color = new Color(0.75f, 0.96f, 0.86f, 1f);
                    switch (mgr.State)
                    {
                        case OnlineConnectionState.Connecting:
                            statusText.text = LocalizationManager2D.Get("online.status_connecting");
                            break;
                        case OnlineConnectionState.WaitingForPartner:
                            statusText.text = LocalizationManager2D.Format("online.status_waiting_partner", mgr.RoomCode, 1);
                            break;
                        case OnlineConnectionState.MatchedStarting:
                            statusText.text = LocalizationManager2D.Get("online.status_matched");
                            break;
                        default:
                            statusText.text = LocalizationManager2D.Get("online.status_idle");
                            break;
                    }
                }
            }

            if (btnCancelLobby != null)
            {
                btnCancelLobby.interactable = mgr.State != OnlineConnectionState.Offline;
            }
        }

        private static Text CreateLabel(Transform parent, string name, Font font, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = fontSize;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, Font font, int fontSize, Vector2 pos, Vector2 size, Color bgColor, out Image bgImg, out Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            bgImg = go.AddComponent<Image>();
            bgImg.color = bgColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            label = CreateLabel(go.transform, "Text", font, fontSize, FontStyle.Bold, Color.white, Vector2.zero, size - new Vector2(24f, 12f));
            return btn;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Live in-game HUD overlay for Online Modes (attached automatically inside SampleScene & SweetPlanetScene):
    /// - 2P Co-op: Displays Room Code & live Partner Room indicator (Kitchen vs Service Room).
    /// - 1v1 Live Duel: Displays 90s countdown & live head-to-head score (YOU vs RIVAL) + Duel Result Victory Modal.
    /// Hidden automatically during Singleplayer sessions.
    /// </summary>
    [DisallowMultipleComponent]
    public class OnlineMatchHUD2D : MonoBehaviour
    {
        private GameObject topBannerGo;
        private Image topBannerBg;
        private Text topBannerText;

        private GameObject duelResultModal;
        private Text duelResultTitleText;
        private Text duelResultBodyText;
        private Button btnReturnMainMenu;
        private Text btnReturnMainMenuText;

        public bool IsDuelModalOpen => duelResultModal != null && duelResultModal.activeInHierarchy;

        public static OnlineMatchHUD2D EnsureOnHud(Transform hudContainer)
        {
            if (hudContainer == null) return null;
            var existing = hudContainer.GetComponentInChildren<OnlineMatchHUD2D>(true);
            if (existing != null) return existing;

            var go = new GameObject("OnlineMatch_HUD");
            go.transform.SetParent(hudContainer, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var comp = go.AddComponent<OnlineMatchHUD2D>();
            comp.BuildUI(go.transform);
            comp.RefreshAll();
            return comp;
        }

        private void OnEnable()
        {
            var mgr = OnlineSessionManager2D.EnsureInstance();
            mgr.OnSessionStateChanged += RefreshAll;
            mgr.OnDuelStateUpdated += HandleDuelStateUpdated;
            mgr.OnDuelCompleted += HandleDuelCompleted;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            RefreshAll();
        }

        private void OnDisable()
        {
            if (OnlineSessionManager2D.Instance != null)
            {
                OnlineSessionManager2D.Instance.OnSessionStateChanged -= RefreshAll;
                OnlineSessionManager2D.Instance.OnDuelStateUpdated -= HandleDuelStateUpdated;
                OnlineSessionManager2D.Instance.OnDuelCompleted -= HandleDuelCompleted;
            }
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Update()
        {
            if (IsDuelModalOpen)
            {
                if (GameManager2D.Instance != null && !GameManager2D.Instance.IsPaused)
                {
                    GameManager2D.Instance.SetPaused(true);
                }
                if (Time.timeScale != 0f)
                {
                    Time.timeScale = 0f;
                }
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshAll();
        }

        private void BuildUI(Transform root)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-center floating pill below the main HUD bar (non-blocking raycastTarget=false)
            topBannerGo = new GameObject("Online_LiveTopPill");
            topBannerGo.transform.SetParent(root, false);
            var pillRt = topBannerGo.AddComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.14f, 1f);
            pillRt.anchorMax = new Vector2(0.86f, 1f);
            pillRt.pivot = new Vector2(0.5f, 1f);
            pillRt.offsetMin = new Vector2(0f, -134f);
            pillRt.offsetMax = new Vector2(0f, -86f);

            topBannerBg = topBannerGo.AddComponent<Image>();
            topBannerBg.color = new Color(0.10f, 0.24f, 0.36f, 0.94f);
            topBannerBg.raycastTarget = false;

            var pillOutline = topBannerGo.AddComponent<Outline>();
            pillOutline.effectColor = new Color(0.45f, 0.90f, 1.0f, 0.80f);
            pillOutline.effectDistance = new Vector2(2f, -2f);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(topBannerGo.transform, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 2f);
            txtRt.offsetMax = new Vector2(-14f, -2f);

            topBannerText = txtGo.AddComponent<Text>();
            topBannerText.font = font;
            topBannerText.fontSize = 22;
            topBannerText.fontStyle = FontStyle.Bold;
            topBannerText.alignment = TextAnchor.MiddleCenter;
            topBannerText.color = Color.white;
            topBannerText.resizeTextForBestFit = true;
            topBannerText.resizeTextMinSize = 13;
            topBannerText.resizeTextMaxSize = 23;
            topBannerText.raycastTarget = false;

            // 1v1 Duel Result Modal
            duelResultModal = new GameObject("Modal_DuelResult");
            duelResultModal.transform.SetParent(root, false);
            var modalRt = duelResultModal.AddComponent<RectTransform>();
            modalRt.anchorMin = Vector2.zero;
            modalRt.anchorMax = Vector2.one;
            modalRt.offsetMin = Vector2.zero;
            modalRt.offsetMax = Vector2.zero;

            var dimImg = duelResultModal.AddComponent<Image>();
            dimImg.color = new Color(0.03f, 0.02f, 0.08f, 0.88f);
            dimImg.raycastTarget = true;

            var cardGo = new GameObject("Result_Card");
            cardGo.transform.SetParent(duelResultModal.transform, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(840f, 660f);
            cardRt.anchoredPosition = Vector2.zero;

            var cardImg = cardGo.AddComponent<Image>();
            cardImg.color = new Color(0.11f, 0.09f, 0.22f, 0.99f);
            var cardOutline = cardGo.AddComponent<Outline>();
            cardOutline.effectColor = new Color(1.0f, 0.84f, 0.28f, 0.95f);
            cardOutline.effectDistance = new Vector2(3f, -3f);

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(cardGo.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(760f, 84f);
            titleRt.anchoredPosition = new Vector2(0f, 210f);
            duelResultTitleText = titleGo.AddComponent<Text>();
            duelResultTitleText.font = font;
            duelResultTitleText.fontSize = 40;
            duelResultTitleText.fontStyle = FontStyle.Bold;
            duelResultTitleText.alignment = TextAnchor.MiddleCenter;
            duelResultTitleText.color = new Color(1f, 0.88f, 0.30f, 1f);
            duelResultTitleText.resizeTextForBestFit = true;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(cardGo.transform, false);
            var bodyRt = bodyGo.AddComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRt.sizeDelta = new Vector2(760f, 240f);
            bodyRt.anchoredPosition = new Vector2(0f, 20f);
            duelResultBodyText = bodyGo.AddComponent<Text>();
            duelResultBodyText.font = font;
            duelResultBodyText.fontSize = 28;
            duelResultBodyText.fontStyle = FontStyle.Bold;
            duelResultBodyText.alignment = TextAnchor.MiddleCenter;
            duelResultBodyText.color = Color.white;
            duelResultBodyText.resizeTextForBestFit = true;

            var btnGo = new GameObject("Btn_ReturnMenu");
            btnGo.transform.SetParent(cardGo.transform, false);
            var btnRt = btnGo.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.sizeDelta = new Vector2(520f, 94f);
            btnRt.anchoredPosition = new Vector2(0f, -205f);
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.94f, 0.72f, 0.18f, 1f);
            btnReturnMainMenu = btnGo.AddComponent<Button>();
            btnReturnMainMenu.targetGraphic = btnImg;
            btnReturnMainMenu.onClick.AddListener(HandleReturnMainMenuClicked);

            var btnTxtGo = new GameObject("Text");
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var btnTxtRt = btnTxtGo.AddComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = new Vector2(16f, 6f);
            btnTxtRt.offsetMax = new Vector2(-16f, -6f);
            btnReturnMainMenuText = btnTxtGo.AddComponent<Text>();
            btnReturnMainMenuText.font = font;
            btnReturnMainMenuText.fontSize = 26;
            btnReturnMainMenuText.fontStyle = FontStyle.Bold;
            btnReturnMainMenuText.alignment = TextAnchor.MiddleCenter;
            btnReturnMainMenuText.color = new Color(0.14f, 0.08f, 0.02f, 1f);

            duelResultModal.SetActive(false);
        }

        public void RefreshAll()
        {
            var mgr = OnlineSessionManager2D.Instance;
            bool active = mgr != null && mgr.IsActiveOnlineSession;

            if (topBannerGo != null)
            {
                topBannerGo.SetActive(active);
            }

            if (!active)
            {
                if (duelResultModal != null) duelResultModal.SetActive(false);
                return;
            }

            if (mgr.CurrentMode == OnlineGameMode.Coop2P)
            {
                if (topBannerBg != null)
                {
                    topBannerBg.color = new Color(0.08f, 0.38f, 0.34f, 0.95f);
                }
                if (topBannerText != null)
                {
                    string roomStr = mgr.PartnerRoom == RoomView.Kitchen
                        ? LocalizationManager2D.Get("online.room_kitchen")
                        : LocalizationManager2D.Get("online.room_dining");
                    topBannerText.text = LocalizationManager2D.Format("online.hud_coop_fmt", mgr.RoomCode, roomStr);
                }
            }
            else if (mgr.CurrentMode == OnlineGameMode.Duel1v1)
            {
                HandleDuelStateUpdated(mgr.MyDuelScore, mgr.RivalDuelScore, mgr.DuelTimeRemaining);
            }
        }

        private void HandleDuelStateUpdated(int myScore, int rivalScore, float remaining)
        {
            if (topBannerGo == null || topBannerText == null) return;

            int totalSec = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            int mins = totalSec / 60;
            int secs = totalSec % 60;

            topBannerText.text = LocalizationManager2D.Format("online.hud_duel_fmt", mins, secs, myScore, rivalScore);

            if (topBannerBg != null)
            {
                if (totalSec <= 15)
                {
                    topBannerBg.color = new Color(0.76f, 0.16f, 0.18f, 0.96f);
                }
                else if (myScore >= rivalScore)
                {
                    topBannerBg.color = new Color(0.18f, 0.44f, 0.24f, 0.95f);
                }
                else
                {
                    topBannerBg.color = new Color(0.38f, 0.16f, 0.46f, 0.95f);
                }
            }
        }

        private void HandleDuelCompleted(int myScore, int rivalScore, bool didWin)
        {
            if (duelResultModal == null) return;

            bool isDraw = myScore == rivalScore;
            if (duelResultTitleText != null)
            {
                duelResultTitleText.text = didWin
                    ? LocalizationManager2D.Get("online.duel_win_title")
                    : (isDraw ? LocalizationManager2D.Get("online.duel_draw_title") : LocalizationManager2D.Get("online.duel_lose_title"));
                duelResultTitleText.color = didWin
                    ? new Color(1f, 0.88f, 0.28f, 1f)
                    : new Color(0.85f, 0.92f, 1f, 1f);
            }

            if (duelResultBodyText != null)
            {
                string prizeLine = didWin
                    ? LocalizationManager2D.Get("online.duel_prize_win")
                    : LocalizationManager2D.Get("online.duel_prize_consolation");
                duelResultBodyText.text = LocalizationManager2D.Format("online.duel_result_body", myScore, rivalScore, prizeLine);
            }

            if (btnReturnMainMenuText != null)
            {
                btnReturnMainMenuText.text = LocalizationManager2D.Get("online.duel_return_menu");
            }

            duelResultModal.transform.SetAsLastSibling();
            duelResultModal.SetActive(true);

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(true);
            }
            Time.timeScale = 0f;
        }

        private void HandleReturnMainMenuClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (OnlineSessionManager2D.Instance != null)
            {
                OnlineSessionManager2D.Instance.LeaveSession();
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenuScene");
        }
    }
}

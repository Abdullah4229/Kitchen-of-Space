using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Reusable Settings modal controller used in both MainMenuScene and SampleScene (in-game pause/settings).
    /// Handles:
    /// - Language switching (English / Turkish / Brazilian Portuguese) with immediate live updates.
    /// - SFX & Music volume/mute toggles via SoundManager2D.
    /// - Return to Main Menu (when in gameplay scene).
    /// - Social media buttons (Instagram & YouTube) replacing the legacy Reset Data button.
    /// </summary>
    [DisallowMultipleComponent]
    public class SettingsModalUI2D : MonoBehaviour
    {
        [Header("Modal Panels")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject resetConfirmModal;
        [SerializeField] private GameObject toastBanner;
        [SerializeField] private Text toastText;

        [Header("Header & Close")]
        [SerializeField] private Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button closeXButton;

        [Header("Pause Game While Open")]
        [SerializeField] private bool pauseGameWhileOpen = false;

        [Header("Language Buttons")]
        [SerializeField] private Button btnEnglish;
        [SerializeField] private Image imgEnglishBg;
        [SerializeField] private Text txtEnglish;
        [SerializeField] private Button btnTurkish;
        [SerializeField] private Image imgTurkishBg;
        [SerializeField] private Text txtTurkish;
        [SerializeField] private Button btnPortuguese;
        [SerializeField] private Image imgPortugueseBg;
        [SerializeField] private Text txtPortuguese;

        [Header("Audio Toggles")]
        [SerializeField] private Button btnSfxToggle;
        [SerializeField] private Text txtSfxLabel;
        [SerializeField] private Text txtSfxStatus;
        [SerializeField] private Button btnMusicToggle;
        [SerializeField] private Text txtMusicLabel;
        [SerializeField] private Text txtMusicStatus;

        [Header("Legacy Reset Data (Hidden)")]
        [SerializeField] private Button btnResetData;
        [SerializeField] private Text txtResetData;
        [SerializeField] private Button btnConfirmReset;
        [SerializeField] private Button btnCancelReset;

        [Header("In-Game Return To Menu (Optional)")]
        [SerializeField] private Button btnMainMenu;
        [SerializeField] private Text txtMainMenu;

        [Header("Social Links (Instagram & YouTube)")]
        [Tooltip("Your Instagram profile URL opened when the player taps the Instagram button.")]
        [SerializeField] private string instagramUrl = "https://www.instagram.com/vektis_game/";
        [Tooltip("Your YouTube channel URL opened when the player taps the YouTube button.")]
        [SerializeField] private string youtubeUrl = "https://www.youtube.com/@Vektis-game";
        [Tooltip("Google Play Store listing URL opened when the player taps the Rate Us button.")]
        [SerializeField] private string playStoreUrl = "https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace";
        [SerializeField] private Button btnInstagram;
        [SerializeField] private Text txtInstagram;
        [SerializeField] private Button btnYouTube;
        [SerializeField] private Text txtYouTube;

        [Header("Google Play Games (Optional Cloud Sync)")]
        [SerializeField] private Button btnGooglePlay;
        [SerializeField] private Image imgGooglePlayBg;
        [SerializeField] private Text txtGooglePlay;
        [SerializeField] private Button btnGooglePlayAchievements;
        [SerializeField] private Image imgGooglePlayAchievementsBg;
        [SerializeField] private Text txtGooglePlayAchievements;
        [SerializeField] private Text txtSettingsVersion;

        [Header("Pastel Palette")]
        [SerializeField] private Color activeLangBg = new Color(0.96f, 0.82f, 0.44f, 1f); // Warm Pastel Gold
        [SerializeField] private Color inactiveLangBg = new Color(0.90f, 0.90f, 0.94f, 0.85f); // Soft Grayish Lavender
        [SerializeField] private Color activeLangText = new Color(0.20f, 0.16f, 0.10f, 1f);
        [SerializeField] private Color inactiveLangText = new Color(0.40f, 0.38f, 0.44f, 1f);

        [SerializeField] private Color audioOnColor = new Color(0.48f, 0.78f, 0.52f, 1f); // Pastel Mint
        [SerializeField] private Color audioOffColor = new Color(0.88f, 0.48f, 0.44f, 1f); // Pastel Coral

        private float toastTimer;
        private bool isTransitioningToMenu;

        private void Awake()
        {
            isTransitioningToMenu = false;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (closeXButton != null)
            {
                closeXButton.onClick.RemoveAllListeners();
                closeXButton.onClick.AddListener(Close);
            }

            EnsurePortugueseButtonAndLayout();

            if (btnEnglish != null)
            {
                btnEnglish.onClick.RemoveAllListeners();
                btnEnglish.onClick.AddListener(() => SetLanguage(GameLanguage.English));
            }

            if (btnTurkish != null)
            {
                btnTurkish.onClick.RemoveAllListeners();
                btnTurkish.onClick.AddListener(() => SetLanguage(GameLanguage.Turkish));
            }

            if (btnPortuguese != null)
            {
                btnPortuguese.onClick.RemoveAllListeners();
                btnPortuguese.onClick.AddListener(() => SetLanguage(GameLanguage.Portuguese));
            }

            if (btnSfxToggle != null)
            {
                btnSfxToggle.onClick.RemoveAllListeners();
                btnSfxToggle.onClick.AddListener(ToggleSfx);
            }

            if (btnMusicToggle != null)
            {
                btnMusicToggle.onClick.RemoveAllListeners();
                btnMusicToggle.onClick.AddListener(ToggleMusic);
            }

            // Hide legacy Reset Data UI completely
            if (btnResetData != null)
            {
                btnResetData.onClick.RemoveAllListeners();
                btnResetData.gameObject.SetActive(false);
            }

            if (resetConfirmModal != null)
            {
                resetConfirmModal.SetActive(false);
            }

            if (btnInstagram != null)
            {
                btnInstagram.onClick.RemoveAllListeners();
                btnInstagram.onClick.AddListener(OpenInstagram);
            }

            if (btnYouTube != null)
            {
                btnYouTube.onClick.RemoveAllListeners();
                btnYouTube.onClick.AddListener(OpenYouTube);
            }

            if (btnMainMenu != null)
            {
                btnMainMenu.onClick.RemoveAllListeners();
                btnMainMenu.onClick.AddListener(GoToMainMenu);
            }

            if (toastBanner != null)
            {
                toastBanner.SetActive(false);
            }
        }

        private void OnEnable()
        {
            isTransitioningToMenu = false;
            if (btnMainMenu != null)
            {
                btnMainMenu.interactable = true;
            }

            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            GooglePlayGamesManager2D.EnsureInstance().OnStateChanged += RefreshUI;
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.OnAudioSettingsChanged += RefreshAudioUI;
            }
            RefreshUI();
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.OnStateChanged -= RefreshUI;
            }
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.OnAudioSettingsChanged -= RefreshAudioUI;
            }

            if (pauseGameWhileOpen && !IsAnyGameplayHudModalOpen())
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.SetPaused(false);
                }
                else
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private static bool IsAnyGameplayHudModalOpen()
        {
            var hud = FindAnyObjectByType<GameHUD2D>();
            return hud != null && hud.IsAnyHudModalOpen;
        }

        private void OnDestroy()
        {
            if (pauseGameWhileOpen)
            {
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastBanner != null)
                {
                    toastBanner.SetActive(false);
                }
            }
        }

        public void Open()
        {
            isTransitioningToMenu = false;
            if (btnMainMenu != null)
            {
                btnMainMenu.interactable = true;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (pauseGameWhileOpen)
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.SetPaused(true);
                }
                else
                {
                    Time.timeScale = 0f;
                }
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            if (resetConfirmModal != null)
            {
                resetConfirmModal.SetActive(false);
            }

            RefreshUI();
        }

        public void Close()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (pauseGameWhileOpen && !IsAnyGameplayHudModalOpen())
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.SetPaused(false);
                }
                else
                {
                    Time.timeScale = 1f;
                }
            }

            if (resetConfirmModal != null)
            {
                resetConfirmModal.SetActive(false);
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void Toggle()
        {
            bool isCurrentlyActive = settingsPanel != null ? settingsPanel.activeSelf : gameObject.activeSelf;
            if (isCurrentlyActive)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void SetLanguage(GameLanguage lang)
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            LocalizationManager2D.SetLanguage(lang);
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshUI();
        }

        private void ToggleSfx()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
                SoundManager2D.Instance.SetMuted(!SoundManager2D.Instance.IsMuted);
            }
            RefreshAudioUI();
        }

        private void ToggleMusic()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
                SoundManager2D.Instance.SetMusicMuted(!SoundManager2D.Instance.IsMusicMuted);
            }
            RefreshAudioUI();
        }

        public void OpenInstagram()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (!string.IsNullOrEmpty(instagramUrl))
            {
                Application.OpenURL(instagramUrl);
            }
        }

        public void OpenYouTube()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (!string.IsNullOrEmpty(youtubeUrl))
            {
                Application.OpenURL(youtubeUrl);
            }
        }

        private void GoToMainMenu()
        {
            if (isTransitioningToMenu) return;
            isTransitioningToMenu = true;

            if (btnMainMenu != null)
            {
                btnMainMenu.interactable = false;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(false);
            }
            Time.timeScale = 1f;

            SceneManager.LoadScene("MainMenuScene");
        }

        public void ShowToast(string message, float duration = 2.5f)
        {
            if (toastBanner != null)
            {
                if (toastText != null)
                {
                    toastText.text = message;
                }
                toastBanner.SetActive(true);
                toastTimer = duration;
            }
        }

        public void EnsurePortugueseButtonAndLayout()
        {
            if (btnEnglish == null || btnTurkish == null) return;

            Transform parent = btnEnglish.transform.parent;
            if (parent == null) return;

            // Hide or remove any legacy Btn_Diff1..3 buttons and Reset Data button
            string[] legacyNames = new string[] { "Btn_Diff1", "Btn_Diff2", "Btn_Diff3", "Button_ResetData" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform dTr = parent.Find(legacyNames[i]);
                if (dTr != null) dTr.gameObject.SetActive(false);
            }
            if (btnResetData != null)
            {
                btnResetData.gameObject.SetActive(false);
            }

            if (btnPortuguese == null)
            {
                Transform existingPt = parent.Find("Btn_LangPT");
                if (existingPt == null) existingPt = parent.Find("Button_Portuguese");
                if (existingPt != null)
                {
                    btnPortuguese = existingPt.GetComponent<Button>();
                    imgPortugueseBg = existingPt.GetComponent<Image>();
                    txtPortuguese = existingPt.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject ptGo = Instantiate(btnTurkish.gameObject, parent);
                    ptGo.name = "Btn_LangPT";
                    btnPortuguese = ptGo.GetComponent<Button>();
                    imgPortugueseBg = ptGo.GetComponent<Image>();
                    txtPortuguese = ptGo.GetComponentInChildren<Text>();
                    var loc = ptGo.GetComponentInChildren<LocalizedText2D>();
                    if (loc != null) loc.SetKey("settings.lang_pt");
                    if (txtPortuguese != null) txtPortuguese.text = "PORTUGUÊS";
                }
            }

            // Ensure Instagram, YouTube & Google Play Games buttons in the bottom section
            EnsureSocialButtons(parent);
            EnsureGooglePlayButton(parent);
            EnsureVersionLabel(parent);

            // Restore clean Settings_Card dimensions and row positions
            var cardRt = parent.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.sizeDelta = new Vector2(Mathf.Max(700f, cardRt.sizeDelta.x), 850f);
                Transform closeX = parent.Find("Button_CloseX");
                if (closeX != null && closeX.TryGetComponent<RectTransform>(out var closeRt))
                {
                    closeRt.anchoredPosition = new Vector2(300f, 325f);
                }
            }

            var rtEn = btnEnglish.GetComponent<RectTransform>();
            var rtTr = btnTurkish.GetComponent<RectTransform>();
            var rtPt = btnPortuguese != null ? btnPortuguese.GetComponent<RectTransform>() : null;

            if (rtEn != null && rtTr != null && rtPt != null)
            {
                float btnWidth = 185f;
                float spacing = 197f;
                float langY = 160f;
                float langH = 72f;

                rtEn.anchorMin = new Vector2(0.5f, 0.5f);
                rtEn.anchorMax = new Vector2(0.5f, 0.5f);
                rtTr.anchorMin = new Vector2(0.5f, 0.5f);
                rtTr.anchorMax = new Vector2(0.5f, 0.5f);
                rtPt.anchorMin = new Vector2(0.5f, 0.5f);
                rtPt.anchorMax = new Vector2(0.5f, 0.5f);

                rtEn.sizeDelta = new Vector2(btnWidth, langH);
                rtTr.sizeDelta = new Vector2(btnWidth, langH);
                rtPt.sizeDelta = new Vector2(btnWidth, langH);

                rtEn.anchoredPosition = new Vector2(-spacing, langY);
                rtTr.anchoredPosition = new Vector2(0f, langY);
                rtPt.anchoredPosition = new Vector2(spacing, langY);

                Transform lblLang = parent.Find("Label_Language");
                if (lblLang != null && lblLang.TryGetComponent<RectTransform>(out var lblRt))
                {
                    lblRt.anchorMin = new Vector2(0.5f, 0.5f);
                    lblRt.anchorMax = new Vector2(0.5f, 0.5f);
                    lblRt.anchoredPosition = new Vector2(0f, 225f);
                }

                Transform rowSfx = parent.Find("Row_SFX");
                if (rowSfx != null && rowSfx.TryGetComponent<RectTransform>(out var sfxRt))
                {
                    sfxRt.anchoredPosition = new Vector2(0f, 65f);
                }

                Transform rowMusic = parent.Find("Row_Music");
                if (rowMusic != null && rowMusic.TryGetComponent<RectTransform>(out var musRt))
                {
                    musRt.anchoredPosition = new Vector2(0f, -25f);
                }

                float gpgsY = -130f;
                float socialY = -230f;
                if (btnMainMenu != null && btnMainMenu.TryGetComponent<RectTransform>(out var mmRt))
                {
                    mmRt.anchoredPosition = new Vector2(0f, -125f);
                    gpgsY = -220f;
                    socialY = -320f;
                }

                if (btnGooglePlay != null && btnGooglePlay.TryGetComponent<RectTransform>(out var gpgsRt))
                {
                    gpgsRt.anchorMin = new Vector2(0.5f, 0.5f);
                    gpgsRt.anchorMax = new Vector2(0.5f, 0.5f);
                    gpgsRt.sizeDelta = new Vector2(278f, 76f);
                    gpgsRt.anchoredPosition = new Vector2(-151f, gpgsY);
                }

                if (btnGooglePlayAchievements != null && btnGooglePlayAchievements.TryGetComponent<RectTransform>(out var gpgsAchRt))
                {
                    gpgsAchRt.anchorMin = new Vector2(0.5f, 0.5f);
                    gpgsAchRt.anchorMax = new Vector2(0.5f, 0.5f);
                    gpgsAchRt.sizeDelta = new Vector2(278f, 76f);
                    gpgsAchRt.anchoredPosition = new Vector2(151f, gpgsY);
                }

                if (btnInstagram != null && btnInstagram.TryGetComponent<RectTransform>(out var igRt))
                {
                    igRt.anchorMin = new Vector2(0.5f, 0.5f);
                    igRt.anchorMax = new Vector2(0.5f, 0.5f);
                    igRt.sizeDelta = new Vector2(278f, 78f);
                    igRt.anchoredPosition = new Vector2(-151f, socialY);
                }

                if (btnYouTube != null && btnYouTube.TryGetComponent<RectTransform>(out var ytRt))
                {
                    ytRt.anchorMin = new Vector2(0.5f, 0.5f);
                    ytRt.anchorMax = new Vector2(0.5f, 0.5f);
                    ytRt.sizeDelta = new Vector2(278f, 78f);
                    ytRt.anchoredPosition = new Vector2(151f, socialY);
                }

                if (txtSettingsVersion != null && txtSettingsVersion.TryGetComponent<RectTransform>(out var verRt))
                {
                    verRt.anchorMin = new Vector2(0.5f, 0.5f);
                    verRt.anchorMax = new Vector2(0.5f, 0.5f);
                    verRt.sizeDelta = new Vector2(400f, 34f);
                    verRt.anchoredPosition = new Vector2(0f, socialY - 62f);
                }

                if (txtEnglish != null && txtEnglish.fontSize > 22) txtEnglish.fontSize = 22;
                if (txtTurkish != null && txtTurkish.fontSize > 22) txtTurkish.fontSize = 22;
                if (txtPortuguese != null)
                {
                    txtPortuguese.text = "PORTUGUÊS";
                    if (txtPortuguese.fontSize > 22) txtPortuguese.fontSize = 22;
                }
            }
        }

        private void EnsureSocialButtons(Transform cardParent)
        {
            Button templateBtn = btnMainMenu != null ? btnMainMenu : (btnResetData != null ? btnResetData : btnTurkish);
            if (templateBtn == null) return;

            if (btnInstagram == null)
            {
                Transform existingIg = cardParent.Find("Button_Instagram");
                if (existingIg != null)
                {
                    btnInstagram = existingIg.GetComponent<Button>();
                    txtInstagram = existingIg.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject igGo = Instantiate(templateBtn.gameObject, cardParent);
                    igGo.name = "Button_Instagram";
                    igGo.SetActive(true);
                    btnInstagram = igGo.GetComponent<Button>();
                    var img = igGo.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = new Color(0.78f, 0.24f, 0.52f, 1f); // Rich Instagram Berry/Magenta
                    }
                    txtInstagram = igGo.GetComponentInChildren<Text>();
                    var loc = igGo.GetComponentInChildren<LocalizedText2D>();
                    if (loc != null) loc.SetKey("settings.instagram");
                    if (txtInstagram != null)
                    {
                        txtInstagram.text = "📸 INSTAGRAM";
                        txtInstagram.color = Color.white;
                        txtInstagram.fontSize = 24;
                    }
                }

                if (btnInstagram != null)
                {
                    btnInstagram.onClick.RemoveAllListeners();
                    btnInstagram.onClick.AddListener(OpenInstagram);
                }
            }

            if (btnYouTube == null)
            {
                Transform existingYt = cardParent.Find("Button_YouTube");
                if (existingYt != null)
                {
                    btnYouTube = existingYt.GetComponent<Button>();
                    txtYouTube = existingYt.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject ytGo = Instantiate(templateBtn.gameObject, cardParent);
                    ytGo.name = "Button_YouTube";
                    ytGo.SetActive(true);
                    btnYouTube = ytGo.GetComponent<Button>();
                    var img = ytGo.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = new Color(0.86f, 0.20f, 0.22f, 1f); // Vibrant YouTube Red
                    }
                    txtYouTube = ytGo.GetComponentInChildren<Text>();
                    var loc = ytGo.GetComponentInChildren<LocalizedText2D>();
                    if (loc != null) loc.SetKey("settings.youtube");
                    if (txtYouTube != null)
                    {
                        txtYouTube.text = "▶ YOUTUBE";
                        txtYouTube.color = Color.white;
                        txtYouTube.fontSize = 24;
                    }
                }

                if (btnYouTube != null)
                {
                    btnYouTube.onClick.RemoveAllListeners();
                    btnYouTube.onClick.AddListener(OpenYouTube);
                }
            }
        }

        private void EnsureGooglePlayButton(Transform cardParent)
        {
            Button templateBtn = btnMainMenu != null ? btnMainMenu : (btnResetData != null ? btnResetData : btnTurkish);
            if (templateBtn == null || cardParent == null) return;

            if (btnGooglePlay == null)
            {
                Transform existing = cardParent.Find("Button_GooglePlayGames");
                if (existing != null)
                {
                    btnGooglePlay = existing.GetComponent<Button>();
                    imgGooglePlayBg = existing.GetComponent<Image>();
                    txtGooglePlay = existing.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject go = Instantiate(templateBtn.gameObject, cardParent);
                    go.name = "Button_GooglePlayGames";
                    go.SetActive(true);
                    btnGooglePlay = go.GetComponent<Button>();
                    imgGooglePlayBg = go.GetComponent<Image>();
                    if (imgGooglePlayBg != null)
                    {
                        imgGooglePlayBg.color = new Color(0.13f, 0.42f, 0.28f, 1f);
                    }
                    txtGooglePlay = go.GetComponentInChildren<Text>();
                    var loc = go.GetComponentInChildren<LocalizedText2D>();
                    if (loc != null) Destroy(loc);
                    if (txtGooglePlay != null)
                    {
                        txtGooglePlay.color = Color.white;
                        txtGooglePlay.fontSize = 24;
                        txtGooglePlay.resizeTextForBestFit = true;
                        txtGooglePlay.resizeTextMinSize = 14;
                        txtGooglePlay.resizeTextMaxSize = 24;
                    }
                }
            }

            if (btnGooglePlay != null)
            {
                btnGooglePlay.onClick.RemoveAllListeners();
                btnGooglePlay.onClick.AddListener(HandleGooglePlayClicked);
            }

            if (btnGooglePlayAchievements == null)
            {
                Transform existingAch = cardParent.Find("Button_GooglePlayAchievements");
                if (existingAch != null)
                {
                    btnGooglePlayAchievements = existingAch.GetComponent<Button>();
                    imgGooglePlayAchievementsBg = existingAch.GetComponent<Image>();
                    txtGooglePlayAchievements = existingAch.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject achGo = Instantiate(templateBtn.gameObject, cardParent);
                    achGo.name = "Button_GooglePlayAchievements";
                    achGo.SetActive(true);
                    btnGooglePlayAchievements = achGo.GetComponent<Button>();
                    imgGooglePlayAchievementsBg = achGo.GetComponent<Image>();
                    if (imgGooglePlayAchievementsBg != null)
                    {
                        imgGooglePlayAchievementsBg.color = new Color(0.18f, 0.36f, 0.66f, 1f);
                    }
                    txtGooglePlayAchievements = achGo.GetComponentInChildren<Text>();
                }
            }

            if (btnGooglePlayAchievements != null)
            {
                var loc = btnGooglePlayAchievements.GetComponentInChildren<LocalizedText2D>();
                if (loc != null) loc.SetKey("hud.rate_us_btn");
                if (txtGooglePlayAchievements != null)
                {
                    txtGooglePlayAchievements.color = Color.white;
                    txtGooglePlayAchievements.fontSize = 22;
                    txtGooglePlayAchievements.resizeTextForBestFit = true;
                    txtGooglePlayAchievements.resizeTextMinSize = 13;
                    txtGooglePlayAchievements.resizeTextMaxSize = 22;
                }
                btnGooglePlayAchievements.onClick.RemoveAllListeners();
                btnGooglePlayAchievements.onClick.AddListener(HandleGooglePlayAchievementsClicked);
            }
        }

        private void EnsureVersionLabel(Transform cardParent)
        {
            if (cardParent == null) return;

            if (txtSettingsVersion == null)
            {
                Transform existing = cardParent.Find("Text_SettingsVersion");
                if (existing != null)
                {
                    txtSettingsVersion = existing.GetComponent<Text>();
                }
                else
                {
                    var verGo = new GameObject("Text_SettingsVersion");
                    verGo.transform.SetParent(cardParent, false);
                    var rt = verGo.AddComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(400f, 34f);
                    rt.anchoredPosition = new Vector2(0f, -382f);

                    txtSettingsVersion = verGo.AddComponent<Text>();
                    txtSettingsVersion.font = titleText != null && titleText.font != null
                        ? titleText.font
                        : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    txtSettingsVersion.fontSize = 20;
                    txtSettingsVersion.fontStyle = FontStyle.Bold;
                    txtSettingsVersion.alignment = TextAnchor.MiddleCenter;
                    txtSettingsVersion.color = new Color(0.58f, 0.54f, 0.70f, 0.90f);
                    txtSettingsVersion.raycastTarget = false;
                }
            }
        }

        private void HandleGooglePlayClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            GooglePlayGamesManager2D.EnsureInstance().SignInOrSync((ok, msg) =>
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    ShowToast(msg, 2.8f);
                }
                RefreshUI();
            });
        }

        private void HandleGooglePlayAchievementsClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            string url = string.IsNullOrEmpty(playStoreUrl)
                ? "https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace"
                : playStoreUrl;
            Application.OpenURL(url);
        }

        public void RefreshUI()
        {
            EnsurePortugueseButtonAndLayout();

            // Refresh language buttons visual state
            GameLanguage curLang = LocalizationManager2D.CurrentLanguage;
            bool isEn = curLang == GameLanguage.English;
            bool isTr = curLang == GameLanguage.Turkish;
            bool isPt = curLang == GameLanguage.Portuguese;

            if (imgEnglishBg != null) imgEnglishBg.color = isEn ? activeLangBg : inactiveLangBg;
            if (txtEnglish != null) txtEnglish.color = isEn ? activeLangText : inactiveLangText;

            if (imgTurkishBg != null) imgTurkishBg.color = isTr ? activeLangBg : inactiveLangBg;
            if (txtTurkish != null) txtTurkish.color = isTr ? activeLangText : inactiveLangText;

            if (imgPortugueseBg != null) imgPortugueseBg.color = isPt ? activeLangBg : inactiveLangBg;
            if (txtPortuguese != null) txtPortuguese.color = isPt ? activeLangText : inactiveLangText;

            // Refresh Title
            if (titleText != null)
            {
                titleText.text = LocalizationManager2D.Get("settings.title");
            }

            // Refresh Audio
            RefreshAudioUI();

            if (txtInstagram != null)
            {
                txtInstagram.text = LocalizationManager2D.Get("settings.instagram");
            }

            if (txtYouTube != null)
            {
                txtYouTube.text = LocalizationManager2D.Get("settings.youtube");
            }

            if (txtMainMenu != null)
            {
                txtMainMenu.text = LocalizationManager2D.Get("menu.main_menu");
            }

            bool gpgsBusy = GooglePlayGamesManager2D.Instance != null && GooglePlayGamesManager2D.Instance.IsBusy;
            bool gpgsConnected = GooglePlayGamesManager2D.Instance != null && GooglePlayGamesManager2D.Instance.IsAuthenticated;
            if (btnGooglePlay != null)
            {
                btnGooglePlay.interactable = !gpgsBusy;
            }
            if (btnGooglePlayAchievements != null)
            {
                btnGooglePlayAchievements.interactable = true;
            }
            if (txtGooglePlay != null)
            {
                txtGooglePlay.text = gpgsBusy
                    ? LocalizationManager2D.Get("gpgs.connecting_btn")
                    : (gpgsConnected
                        ? LocalizationManager2D.Get("gpgs.connected_btn")
                        : LocalizationManager2D.Get("gpgs.connect_btn"));
            }
            if (imgGooglePlayBg != null)
            {
                imgGooglePlayBg.color = gpgsConnected
                    ? new Color(0.14f, 0.56f, 0.36f, 1f)
                    : new Color(0.13f, 0.42f, 0.28f, 1f);
            }
            if (txtGooglePlayAchievements != null)
            {
                txtGooglePlayAchievements.text = LocalizationManager2D.Get("hud.rate_us_btn");
            }
            if (txtSettingsVersion != null)
            {
                txtSettingsVersion.text = LocalizationManager2D.Format("menu.version", "6.0");
            }
        }

        private void RefreshAudioUI()
        {
            bool sfxMuted = SoundManager2D.Instance != null && SoundManager2D.Instance.IsMuted;
            bool musicMuted = SoundManager2D.Instance != null && SoundManager2D.Instance.IsMusicMuted;

            if (txtSfxLabel != null)
            {
                txtSfxLabel.text = LocalizationManager2D.Get("settings.sfx");
            }

            if (txtSfxStatus != null)
            {
                txtSfxStatus.text = LocalizationManager2D.Get(sfxMuted ? "settings.off" : "settings.on");
                txtSfxStatus.color = sfxMuted ? audioOffColor : audioOnColor;
            }

            if (txtMusicLabel != null)
            {
                txtMusicLabel.text = LocalizationManager2D.Get("settings.music");
            }

            if (txtMusicStatus != null)
            {
                txtMusicStatus.text = LocalizationManager2D.Get(musicMuted ? "settings.off" : "settings.on");
                txtMusicStatus.color = musicMuted ? audioOffColor : audioOnColor;
            }
        }
    }
}

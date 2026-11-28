using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.Video;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Controller for the dedicated MainMenuScene.
    /// Handles Play game, Settings opening, Quit, and live language updates.
    /// Includes a bulletproof CanvasGroup raycast guard so clicking "Main Menu" in SampleScene
    /// CANNOT accidentally carry over a touch onto the Play button located at the same screen position.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuController2D : MonoBehaviour
    {
        private const float SceneEntryGuardSeconds = 0.75f;

        [Header("Menu Buttons & Raycast Guard")]
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private Button btnPlay;
        [SerializeField] private Text txtPlay;
        [SerializeField] private Button btnOnlinePlay;
        [SerializeField] private Text txtOnlinePlay;
        [SerializeField] private Button btnHowToPlay;
        [SerializeField] private Text txtHowToPlay;
        [SerializeField] private Button btnSettings;
        [SerializeField] private Text txtSettings;
        [SerializeField] private Button btnQuit;
        [SerializeField] private Text txtQuit;

        [Header("Labels")]
        [SerializeField] private Text txtTitle;
        [SerializeField] private Text txtSubtitle;
        [SerializeField] private Text txtVersion;

        [Header("Settings & Online Modals")]
        [SerializeField] private SettingsModalUI2D settingsModal;
        private OnlineHubModalUI2D onlineHubModal;

        [Header("Scene Config")]
        [SerializeField] private string gameSceneName = "SampleScene";
        [SerializeField] private string howToPlaySceneName = "HowToPlayScene";

        [Header("Intro Cinematics (Portrait Sequence)")]
        [SerializeField] private VideoClip introHeroClip;
        [SerializeField] private VideoClip introRestaurantClip;
        [SerializeField] private Sprite companyLogoSprite;
        private bool isPlayingIntro;

        [Header("Toast Notification")]
        [SerializeField] private GameObject toastPanel;
        [SerializeField] private Text toastText;
        private float toastTimer;
        private float sceneLoadedUnscaledTime;
        private bool isInteractionAllowed;
        private Coroutine enableInteractionCoroutine;

        private void Awake()
        {
            sceneLoadedUnscaledTime = Time.unscaledTime;
            isInteractionAllowed = false;
            isPlayingIntro = false;
            IntroCinematicPlayer2D.RegisterDefaultClips(introHeroClip, introRestaurantClip);
            ApplyCompanyLogoIfAssigned();

            EnsureCanvasGroup();
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = false;
                menuCanvasGroup.blocksRaycasts = false;
            }

            if (btnPlay != null)
            {
                btnPlay.onClick.RemoveAllListeners();
                btnPlay.onClick.AddListener(HandlePlayClicked);
            }

            EnsureOnlineButtonAndLayout();
            if (btnOnlinePlay != null)
            {
                btnOnlinePlay.onClick.RemoveAllListeners();
                btnOnlinePlay.onClick.AddListener(HandleOnlinePlayClicked);
            }

            if (btnHowToPlay != null)
            {
                btnHowToPlay.onClick.RemoveAllListeners();
                btnHowToPlay.onClick.AddListener(HandleHowToPlayClicked);
            }

            if (btnSettings != null)
            {
                btnSettings.onClick.RemoveAllListeners();
                btnSettings.onClick.AddListener(HandleSettingsClicked);
            }

            if (btnQuit != null)
            {
                btnQuit.onClick.RemoveAllListeners();
                btnQuit.onClick.AddListener(HandleQuitClicked);
            }

            if (toastPanel != null)
            {
                toastPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            sceneLoadedUnscaledTime = Time.unscaledTime;
            isInteractionAllowed = false;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            RefreshTexts();

            if (enableInteractionCoroutine != null)
            {
                StopCoroutine(enableInteractionCoroutine);
            }
            enableInteractionCoroutine = StartCoroutine(EnableInteractionAfterReleaseRoutine());
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            if (enableInteractionCoroutine != null)
            {
                StopCoroutine(enableInteractionCoroutine);
                enableInteractionCoroutine = null;
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            RefreshTexts();

            if (SaveDataManager2D.ConsumePendingResetNotice())
            {
                ShowToast(LocalizationManager2D.Get("reset.done"), 3.2f);
            }
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastPanel != null)
                {
                    toastPanel.SetActive(false);
                }
            }
        }

        private void EnsureCanvasGroup()
        {
            if (menuCanvasGroup == null)
            {
                if (btnPlay != null && btnPlay.transform.parent != null)
                {
                    menuCanvasGroup = btnPlay.transform.parent.GetComponent<CanvasGroup>();
                    if (menuCanvasGroup == null)
                    {
                        menuCanvasGroup = btnPlay.transform.parent.gameObject.AddComponent<CanvasGroup>();
                    }
                }
            }
        }

        private IEnumerator EnableInteractionAfterReleaseRoutine()
        {
            EnsureCanvasGroup();
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = false;
                menuCanvasGroup.blocksRaycasts = false;
            }
            isInteractionAllowed = false;

            // 1. Wait minimum guard seconds
            yield return new WaitForSecondsRealtime(SceneEntryGuardSeconds);

            // 2. Wait until user has completely lifted all fingers/mouse press
            while (IsAnyPointerDown())
            {
                yield return null;
            }

            // 3. Small extra debounce buffer so pointer-up doesn't click
            yield return new WaitForSecondsRealtime(0.12f);

            isInteractionAllowed = true;
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = true;
                menuCanvasGroup.blocksRaycasts = true;
            }
            enableInteractionCoroutine = null;
        }

        private bool IsAnyPointerDown()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }
            return false;
        }

        private bool CanAcceptInput()
        {
            if (!isInteractionAllowed) return false;
            if ((Time.unscaledTime - sceneLoadedUnscaledTime) < SceneEntryGuardSeconds) return false;
            return true;
        }

        private void HandlePlayClicked()
        {
            if (!CanAcceptInput() || isPlayingIntro)
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;

            isPlayingIntro = true;
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = false;
                menuCanvasGroup.blocksRaycasts = false;
            }

            IntroCinematicPlayer2D.PlaySequence(introHeroClip, introRestaurantClip, LoadGameScene);
        }

        private void LoadGameScene()
        {
            if (OnlineSessionManager2D.Instance != null && OnlineSessionManager2D.Instance.IsActiveOnlineSession)
            {
                OnlineSessionManager2D.Instance.LeaveSession();
            }

            bool planet2Unlocked = PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1;
            int activePlanet = PlayerPrefs.GetInt(SaveDataManager2D.KeyCurrentPlanetIndex, 1);
            if (planet2Unlocked && activePlanet == 2)
            {
                SceneManager.LoadScene(GameManager2D.SweetPlanetSceneName);
                return;
            }

            if (!string.IsNullOrEmpty(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                SceneManager.LoadScene(GameManager2D.MainPlanetSceneName);
            }
        }

        private void HandleOnlinePlayClicked()
        {
            if (!CanAcceptInput() || isPlayingIntro)
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (onlineHubModal == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                Transform canvasRoot = parentCanvas != null ? parentCanvas.transform : transform;
                onlineHubModal = OnlineHubModalUI2D.EnsureOnCanvas(canvasRoot);
            }

            if (onlineHubModal != null)
            {
                onlineHubModal.Open();
            }
        }

        private void EnsureOnlineButtonAndLayout()
        {
            if (btnPlay == null || btnPlay.transform.parent == null) return;
            Transform menuContainer = btnPlay.transform.parent;

            if (btnOnlinePlay == null)
            {
                Transform existing = menuContainer.Find("Button_OnlinePlay");
                if (existing != null)
                {
                    btnOnlinePlay = existing.GetComponent<Button>();
                    txtOnlinePlay = existing.GetComponentInChildren<Text>(true);
                }
                else
                {
                    GameObject clone = Instantiate(btnPlay.gameObject, menuContainer);
                    clone.name = "Button_OnlinePlay";
                    clone.transform.SetSiblingIndex(btnPlay.transform.GetSiblingIndex() + 1);
                    btnOnlinePlay = clone.GetComponent<Button>();
                    txtOnlinePlay = clone.GetComponentInChildren<Text>(true);
                    if (clone.TryGetComponent<Image>(out var img))
                    {
                        img.color = new Color(0.24f, 0.62f, 0.96f, 1f);
                    }
                    if (txtOnlinePlay != null)
                    {
                        txtOnlinePlay.color = Color.white;
                    }
                }
            }

            // Space the 4 main menu buttons cleanly (Quit button removed)
            if (btnQuit != null)
            {
                btnQuit.gameObject.SetActive(false);
            }
            SetMenuButtonBox(btnPlay, 150f, 94f);
            SetMenuButtonBox(btnOnlinePlay, 42f, 88f);
            SetMenuButtonBox(btnHowToPlay, -62f, 84f);
            SetMenuButtonBox(btnSettings, -162f, 80f);
        }

        private static void SetMenuButtonBox(Button btn, float yPos, float height)
        {
            if (btn == null) return;
            if (btn.TryGetComponent<RectTransform>(out var rt))
            {
                rt.anchoredPosition = new Vector2(0f, yPos);
                rt.sizeDelta = new Vector2(500f, height);
            }
        }

        private void HandleHowToPlayClicked()
        {
            if (!CanAcceptInput())
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(howToPlaySceneName))
            {
                SceneManager.LoadScene(howToPlaySceneName);
            }
            else
            {
                SceneManager.LoadScene("HowToPlayScene");
            }
        }

        private void HandleSettingsClicked()
        {
            if (!CanAcceptInput())
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (settingsModal != null)
            {
                settingsModal.Open();
            }
        }

        private void HandleQuitClicked()
        {
            if (!CanAcceptInput())
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ShowToast(string message, float duration = 2.8f)
        {
            if (toastPanel != null)
            {
                if (toastText != null)
                {
                    toastText.text = message;
                }
                toastPanel.SetActive(true);
                toastTimer = duration;
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshTexts();
        }

        public void RefreshTexts()
        {
            if (txtPlay != null)
            {
                txtPlay.text = LocalizationManager2D.Get("menu.play");
            }

            if (txtOnlinePlay != null)
            {
                txtOnlinePlay.text = LocalizationManager2D.Get("menu.online_btn");
            }

            if (txtHowToPlay != null)
            {
                txtHowToPlay.text = LocalizationManager2D.Get("menu.how_to_play");
            }

            if (txtSettings != null)
            {
                txtSettings.text = LocalizationManager2D.Get("menu.settings");
            }

            if (txtQuit != null)
            {
                txtQuit.text = LocalizationManager2D.Get("menu.exit");
            }

            if (txtSubtitle != null)
            {
                txtSubtitle.text = LocalizationManager2D.Get("menu.subtitle");
            }

            if (txtVersion != null)
            {
                txtVersion.text = LocalizationManager2D.Format("menu.version", "6.0");
            }
        }

        private void ApplyCompanyLogoIfAssigned()
        {
            if (companyLogoSprite == null) return;
            Transform logoTr = transform.Find("SafeAreaContainer/Header_Container/Image_Logo");
            if (logoTr != null && logoTr.TryGetComponent<Image>(out var logoImg))
            {
                logoImg.sprite = companyLogoSprite;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (introHeroClip == null)
            {
                introHeroClip = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/hero_flyby.mp4");
            }

            if (introRestaurantClip == null)
            {
                introRestaurantClip = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/restoran_animasyon.mp4");
            }

            if (companyLogoSprite == null)
            {
                companyLogoSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/logo.png");
            }
        }
#endif
    }
}

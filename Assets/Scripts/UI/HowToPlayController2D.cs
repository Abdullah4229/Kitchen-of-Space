using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Controller for the dedicated HowToPlayScene / Restaurant Guide.
    /// Displays localized gameplay screenshots (English, Turkish, Brazilian Portuguese) alongside
    /// step-by-step explanations of all HUD buttons, recipe book, table monitor bars, stations,
    /// dining tables, robot waiter counter, and settings — with zero ad mentions.
    /// </summary>
    [DisallowMultipleComponent]
    public class HowToPlayController2D : MonoBehaviour
    {
        [Header("Scene Transition Targets")]
        [SerializeField] private string gameSceneName = "SampleScene";
        [SerializeField] private string mainMenuSceneName = "MainMenuScene";

        [Header("Intro Cinematics (Portrait Sequence)")]
        [SerializeField] private VideoClip introHeroClip;
        [SerializeField] private VideoClip introRestaurantClip;
        private bool isPlayingIntro;

        [Header("Header Elements")]
        [SerializeField] private Button btnBackMenu;
        [SerializeField] private Text txtBackMenu;
        [SerializeField] private Text txtHeaderTitle;
        [SerializeField] private Button btnSkip;
        [SerializeField] private Text txtSkip;

        [Header("Card Presentation Elements")]
        [SerializeField] private Text txtSlideBadge;
        [SerializeField] private Text txtSlideTitle;
        [SerializeField] private Image imgSlideScreenshot;
        [SerializeField] private Text txtSlideBody;
        [SerializeField] private Text txtDots;

        [Header("Localized Guide Screenshots (EN / TR / PT-BR)")]
        [SerializeField] private Sprite sprKitchenEN;
        [SerializeField] private Sprite sprServiceEN;
        [SerializeField] private Sprite sprSettingEN;

        [SerializeField] private Sprite sprKitchenTR;
        [SerializeField] private Sprite sprServiceTR;
        [SerializeField] private Sprite sprSettingTR;

        [SerializeField] private Sprite sprKitchenPT;
        [SerializeField] private Sprite sprServicePT;
        [SerializeField] private Sprite sprSettingPT;

        [Header("Navigation Buttons")]
        [SerializeField] private Button btnPrev;
        [SerializeField] private Text txtPrev;
        [SerializeField] private Button btnNext;
        [SerializeField] private Text txtNext;

        private const int TotalSlides = 4;
        private int currentSlideIndex = 0;

        private void Awake()
        {
            if (btnBackMenu != null)
            {
                btnBackMenu.onClick.RemoveAllListeners();
                btnBackMenu.onClick.AddListener(HandleBackToMenu);
            }

            if (btnSkip != null)
            {
                btnSkip.onClick.RemoveAllListeners();
                btnSkip.onClick.AddListener(HandleStartGame);
            }

            if (btnPrev != null)
            {
                btnPrev.onClick.RemoveAllListeners();
                btnPrev.onClick.AddListener(HandlePrevSlide);
            }

            if (btnNext != null)
            {
                btnNext.onClick.RemoveAllListeners();
                btnNext.onClick.AddListener(HandleNextSlide);
            }
        }

        private void OnEnable()
        {
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            UpdateSlideDisplay();
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            currentSlideIndex = 0;
            UpdateSlideDisplay();
        }

        private void HandleLanguageChanged(GameLanguage newLang)
        {
            UpdateSlideDisplay();
        }

        private void HandlePrevSlide()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (currentSlideIndex > 0)
            {
                currentSlideIndex--;
                UpdateSlideDisplay();
            }
        }

        private void HandleNextSlide()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (currentSlideIndex < TotalSlides - 1)
            {
                currentSlideIndex++;
                UpdateSlideDisplay();
            }
            else
            {
                HandleStartGame();
            }
        }

        private void HandleBackToMenu()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        private void HandleStartGame()
        {
            if (isPlayingIntro) return;

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;
            isPlayingIntro = true;
            IntroCinematicPlayer2D.PlaySequence(introHeroClip, introRestaurantClip, LoadGameScene);
        }

        private void LoadGameScene()
        {
            if (!string.IsNullOrEmpty(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                SceneManager.LoadScene(1);
            }
        }

        private Sprite GetLocalizedSlideSprite(int slideIdx, GameLanguage lang)
        {
            // Slide 0 & Slide 1: Kitchen screenshot
            // Slide 2: Service Room screenshot
            // Slide 3: Settings screenshot
            if (slideIdx <= 1)
            {
                switch (lang)
                {
                    case GameLanguage.Turkish: return sprKitchenTR != null ? sprKitchenTR : sprKitchenEN;
                    case GameLanguage.Portuguese: return sprKitchenPT != null ? sprKitchenPT : sprKitchenEN;
                    default: return sprKitchenEN;
                }
            }
            if (slideIdx == 2)
            {
                switch (lang)
                {
                    case GameLanguage.Turkish: return sprServiceTR != null ? sprServiceTR : sprServiceEN;
                    case GameLanguage.Portuguese: return sprServicePT != null ? sprServicePT : sprServiceEN;
                    default: return sprServiceEN;
                }
            }
            switch (lang)
            {
                case GameLanguage.Turkish: return sprSettingTR != null ? sprSettingTR : sprSettingEN;
                case GameLanguage.Portuguese: return sprSettingPT != null ? sprSettingPT : sprSettingEN;
                default: return sprSettingEN;
            }
        }

        private void UpdateSlideDisplay()
        {
            GameLanguage lang = LocalizationManager2D.CurrentLanguage;

            if (txtBackMenu != null)
            {
                txtBackMenu.text = LocalizationManager2D.Get("guide.back_menu");
            }

            if (txtHeaderTitle != null)
            {
                txtHeaderTitle.text = LocalizationManager2D.Get("guide.title");
            }

            if (txtSkip != null)
            {
                txtSkip.text = LocalizationManager2D.Get("guide.skip");
            }

            if (txtSlideBadge != null)
            {
                txtSlideBadge.text = LocalizationManager2D.Format("guide.step_fmt", currentSlideIndex + 1, TotalSlides);
            }

            if (imgSlideScreenshot != null)
            {
                Sprite targetSprite = GetLocalizedSlideSprite(currentSlideIndex, lang);
                if (targetSprite != null)
                {
                    imgSlideScreenshot.sprite = targetSprite;
                    imgSlideScreenshot.preserveAspect = true;
                    imgSlideScreenshot.gameObject.SetActive(true);
                }
            }

            // Dot indicators
            if (txtDots != null)
            {
                string[] dots = new string[TotalSlides];
                for (int i = 0; i < TotalSlides; i++)
                {
                    dots[i] = (i == currentSlideIndex) ? "●" : "○";
                }
                txtDots.text = string.Join("   ", dots);
            }

            // Slide content keys
            string titleKey = $"guide.s{currentSlideIndex + 1}_title";
            string bodyKey = $"guide.s{currentSlideIndex + 1}_body";

            if (txtSlideTitle != null)
            {
                txtSlideTitle.text = LocalizationManager2D.Get(titleKey);
            }

            if (txtSlideBody != null)
            {
                txtSlideBody.text = LocalizationManager2D.Get(bodyKey);
            }

            // Prev button: interactive only when not on first slide
            if (btnPrev != null)
            {
                btnPrev.gameObject.SetActive(currentSlideIndex > 0);
            }
            if (txtPrev != null)
            {
                txtPrev.text = LocalizationManager2D.Get("guide.prev");
            }

            // Next button: on last slide, says "LET'S COOK! [->]"
            if (txtNext != null)
            {
                if (currentSlideIndex == TotalSlides - 1)
                {
                    txtNext.text = LocalizationManager2D.Get("guide.finish");
                }
                else
                {
                    txtNext.text = LocalizationManager2D.Get("guide.next");
                }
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
        }
#endif
    }
}

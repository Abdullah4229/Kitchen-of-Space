using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using TMPro;
using SpaceKitchen.Entities;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;
using SpaceKitchen.UI;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Placed at the 4th Table's former location in the Dining Room (Section 2.2 & 2.3).
    /// - Clearly displays the live checklist and progress toward unlocking the 2nd Planet (Sweet Planet):
    ///   1) All 3 Customer Tables unlocked
    ///   2) Robot Waiter hired
    ///   3) All 3 Dishes (Hamburger, Menemen, Stew) unlocked
    ///   4) 700 Gold unlock cost
    /// - When tapped and all requirements are met, spends 700 Gold, unlocks the 2nd Planet,
    ///   and plays the full-screen portrait Planet Transition Video via IntroCinematicPlayer2D!
    /// - Once unlocked, tapping the portal switches between Planet 1 (Main Dishes) and Planet 2 (Sweet Planet) with the transition video.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public class PlanetPortalStation2D : MonoBehaviour
    {
        public static PlanetPortalStation2D Instance { get; private set; }

        public const int UnlockCost = GameManager2D.Planet2UnlockCost; // 700 Gold

        [Header("Planet Transition Videos (Directional)")]
        [Tooltip("Fullscreen portrait video played when traveling from Planet 1 (SampleScene) -> Planet 2 (SweetPlanetScene).")]
        [SerializeField] private VideoClip planet1To2Video;
        [Tooltip("Fullscreen portrait video played when traveling from Planet 2 (SweetPlanetScene) -> Planet 1 (SampleScene).")]
        [SerializeField] private VideoClip planet2To1Video;
        [Tooltip("Optional fallback clips if directional clips are not yet assigned.")]
        [SerializeField] private VideoClip planetTransitionClipA;
        [SerializeField] private VideoClip planetTransitionClipB;

        private SpriteRenderer portalRingRenderer;
        private SpriteRenderer portalCoreRenderer;
        private GameObject signRoot;
        private SpriteRenderer signBgRenderer;
        private TextMeshPro signTitleText;
        private TextMeshPro signReqText;
        private BoxCollider2D tapCollider;

        private bool isPlanet2Unlocked;
        private int currentPlanetIndex = 1; // 1 = Planet 1, 2 = Planet 2 (Sweet Planet)
        private bool isTransitioning;

        public bool IsPlanet2Unlocked => isPlanet2Unlocked;
        public int CurrentPlanetIndex => currentPlanetIndex;

        public static event Action<int> OnPlanetChanged; // (newPlanetIndex)
        public static event Action OnPlanet2Unlocked;

        public static PlanetPortalStation2D EnsureInScene()
        {
            if (Instance != null) return Instance;

            Instance = FindAnyObjectByType<PlanetPortalStation2D>();
            if (Instance != null) return Instance;

            // Place right where Table 4 used to be in the Service Room (x = 26.1, y = -3.45)
            Vector3 portalWorldPos = new Vector3(26.1f, -3.45f, 0f);
            GameObject table4 = GameObject.Find("Customer_Table_04");
            Transform parent = table4 != null ? table4.transform.parent : null;
            if (table4 != null)
            {
                portalWorldPos = table4.transform.position + new Vector3(0f, 0.55f, 0f);
                table4.SetActive(false);
            }

            GameObject alien4 = GameObject.Find("Customer_Alien_04");
            if (alien4 != null)
            {
                alien4.SetActive(false);
            }

            var go = new GameObject("PlanetPortal_Station");
            if (parent != null)
            {
                go.transform.SetParent(parent, true);
            }
            go.transform.position = portalWorldPos;
            go.transform.localScale = Vector3.one;

            Instance = go.AddComponent<PlanetPortalStation2D>();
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
            isPlanet2Unlocked = PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1;
            bool inSweetScene = GameManager2D.IsSweetPlanetActive;
            if (inSweetScene)
            {
                isPlanet2Unlocked = true;
                currentPlanetIndex = 2;
                PlayerPrefs.SetInt(SaveDataManager2D.KeyCurrentPlanetIndex, 2);
            }
            else
            {
                currentPlanetIndex = 1;
                PlayerPrefs.SetInt(SaveDataManager2D.KeyCurrentPlanetIndex, 1);
            }

            AutoLoadCustomTransitionVideosIfPresent();
            BuildPortalVisuals();
        }

        private void AutoLoadCustomTransitionVideosIfPresent()
        {
            // Look in Resources/Transitions if dropped there at runtime, or Assets/Sprites/Giris in Editor
            if (planet1To2Video == null)
            {
                planet1To2Video = Resources.Load<VideoClip>("Transitions/planet_1_to_2");
            }
            if (planet2To1Video == null)
            {
                planet2To1Video = Resources.Load<VideoClip>("Transitions/planet_2_to_1");
            }
#if UNITY_EDITOR
            if (planet1To2Video == null)
            {
                planet1To2Video = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/planet_1_to_2.mp4");
            }
            if (planet2To1Video == null)
            {
                planet2To1Video = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/planet_2_to_1.mp4");
            }
#endif
        }

        private void Start()
        {
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.OnCreditsChanged += HandleCreditsChanged;
                GameManager2D.Instance.OnDishUnlocked += HandleDishUnlocked;
            }
            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged += HandleWaiterHiredChanged;
            }
            Customer2D.OnAnyTableUnlocked += HandleTableUnlocked;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;

            RefreshPortalSign();
        }

        private void OnDestroy()
        {
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.OnCreditsChanged -= HandleCreditsChanged;
                GameManager2D.Instance.OnDishUnlocked -= HandleDishUnlocked;
            }
            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged -= HandleWaiterHiredChanged;
            }
            Customer2D.OnAnyTableUnlocked -= HandleTableUnlocked;
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (portalRingRenderer != null)
            {
                portalRingRenderer.transform.Rotate(0f, 0f, -38f * Time.deltaTime);
            }

            if (portalCoreRenderer != null)
            {
                float pulse = 0.86f + Mathf.Sin(Time.time * 4.2f) * 0.08f;
                portalCoreRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (signRoot != null)
            {
                bool readyToBuy = !isPlanet2Unlocked && AreAllPrerequisitesMet() && HasEnoughCredits();
                if (readyToBuy || isPlanet2Unlocked)
                {
                    float sPulse = 1f + Mathf.Sin(Time.time * 6.5f) * 0.045f;
                    signRoot.transform.localScale = new Vector3(sPulse, sPulse, 1f);
                }
                else
                {
                    signRoot.transform.localScale = Vector3.one;
                }
            }
        }

        public static int GetUnlockedTablesCount()
        {
            int count = 1; // Table 1 is always unlocked
            for (int i = 2; i <= 3; i++)
            {
                if (PlayerPrefs.GetInt(SaveDataManager2D.KeyTableUnlockedPrefix + i, 0) == 1)
                {
                    count++;
                }
            }
            return count;
        }

        public static bool IsWaiterHiredState()
        {
            if (PlayerPrefs.GetInt(SaveDataManager2D.KeyWaiterHired, 0) == 1)
            {
                return true;
            }
            return !GameManager2D.IsSweetPlanetActive && WaiterController2D.Instance != null && WaiterController2D.Instance.IsHired;
        }

        public static int GetUnlockedDishesCount()
        {
            if (GameManager2D.Instance != null)
            {
                return GameManager2D.Instance.GetUnlockedDishesForPlanet(false).Count;
            }

            int count = 1; // Burger
            if (PlayerPrefs.GetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)IngredientType.SpaceMenemen, 0) == 1) count++;
            if (PlayerPrefs.GetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)IngredientType.CosmicStew, 0) == 1) count++;
            return count;
        }

        public static int GetCompletedPrerequisitesCount()
        {
            int done = 0;
            if (GetUnlockedTablesCount() >= 3) done++;
            if (IsWaiterHiredState()) done++;
            if (GetUnlockedDishesCount() >= 3) done++;
            return done;
        }

        public static bool AreAllPrerequisitesMet()
        {
            return GetUnlockedTablesCount() >= 3 &&
                   IsWaiterHiredState() &&
                   GetUnlockedDishesCount() >= 3;
        }

        private static bool HasEnoughCredits()
        {
            int cr = GameManager2D.Instance != null ? GameManager2D.Instance.TotalCredits : 0;
            return cr >= UnlockCost;
        }

        public void HandlePortalTapped()
        {
            if (isTransitioning) return;

            if (!isPlanet2Unlocked)
            {
                TryUnlockPlanet2();
            }
            else
            {
                TravelToOtherPlanet();
            }
        }

        private void TryUnlockPlanet2()
        {
            int tables = GetUnlockedTablesCount();
            bool waiter = IsWaiterHiredState();
            int dishes = GetUnlockedDishesCount();

            if (tables < 3 || !waiter || dishes < 3)
            {
                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayPotReject();
                }

                string missingMsg = LocalizationManager2D.Format("planet.need_reqs", tables, waiter ? "✓" : "✗", dishes);
                FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 1.15f, 0f),
                    missingMsg,
                    new Color(1f, 0.78f, 0.28f, 1f),
                    3.2f,
                    true
                );

                var hud = FindAnyObjectByType<GameHUD2D>();
                if (hud != null)
                {
                    hud.ShowAlertBanner(
                        missingMsg,
                        new Color(0.24f, 0.18f, 0.38f, 0.98f),
                        new Color(1f, 0.90f, 0.45f, 1f),
                        3.5f
                    );
                }
                return;
            }

            if (GameManager2D.Instance == null || !GameManager2D.Instance.TrySpendCredits(UnlockCost))
            {
                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayPotReject();
                }

                FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 1.1f, 0f),
                    LocalizationManager2D.Format("fx.need_cr", UnlockCost),
                    new Color(1f, 0.42f, 0.42f, 1f),
                    2.5f,
                    true
                );
                return;
            }

            isPlanet2Unlocked = true;
            PlayerPrefs.SetInt(SaveDataManager2D.KeyPlanet2Unlocked, 1);
            PlayerPrefs.Save();

            if (ChefExperienceManager2D.Instance != null)
            {
                ChefExperienceManager2D.Instance.AwardXp(120, transform.position + new Vector3(0f, 1.5f, 0f), true);
            }

            if (QuestManager2D.Instance != null)
            {
                QuestManager2D.Instance.SyncUnlockProgress();
            }

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.ScheduleCloudSave("planet2_unlocked");
            }

            RefreshPortalSign();
            OnPlanet2Unlocked?.Invoke();

            // Immediately play the fullscreen portrait planet transition video and arrive at Planet 2!
            TravelToOtherPlanet();
        }

        private void TravelToOtherPlanet()
        {
            if (isTransitioning) return;
            isTransitioning = true;

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            bool goingToSweetPlanet = !GameManager2D.IsSweetPlanetActive;
            int targetPlanet = goingToSweetPlanet ? 2 : 1;
            string targetSceneName = goingToSweetPlanet
                ? GameManager2D.SweetPlanetSceneName
                : GameManager2D.MainPlanetSceneName;

            PlayerPrefs.SetInt(SaveDataManager2D.KeyCurrentPlanetIndex, targetPlanet);
            PlayerPrefs.Save();

            VideoClip primaryClip = goingToSweetPlanet ? planet1To2Video : planet2To1Video;
            VideoClip firstClip = primaryClip != null ? primaryClip : planetTransitionClipA;
            VideoClip secondClip = primaryClip != null ? null : planetTransitionClipB;

            IntroCinematicPlayer2D.PlaySequence(firstClip, secondClip, () =>
            {
                isTransitioning = false;
                Time.timeScale = 1f;
                OnPlanetChanged?.Invoke(targetPlanet);
                SceneManager.LoadScene(targetSceneName);
            });
        }

        private void ApplyPlanetAtmosphereTint(int planetIdx)
        {
            if (portalCoreRenderer != null)
            {
                portalCoreRenderer.color = planetIdx == 2
                    ? new Color(1.0f, 0.48f, 0.85f, 0.92f)
                    : new Color(0.32f, 0.88f, 1.0f, 0.92f);
            }
            if (portalRingRenderer != null)
            {
                portalRingRenderer.color = planetIdx == 2
                    ? new Color(1.0f, 0.78f, 0.35f, 0.96f)
                    : new Color(0.75f, 0.45f, 1.0f, 0.96f);
            }
        }

        private void HandleCreditsChanged(int totalCredits, int delta) => RefreshPortalSign();
        private void HandleDishUnlocked(IngredientType dish) => RefreshPortalSign();
        private void HandleWaiterHiredChanged(bool hired) => RefreshPortalSign();
        private void HandleTableUnlocked(int tableIndex) => RefreshPortalSign();
        private void HandleLanguageChanged(GameLanguage lang) => RefreshPortalSign();

        public void RefreshPortalSign()
        {
            if (signTitleText == null || signReqText == null) return;

            int tables = GetUnlockedTablesCount();
            bool waiter = IsWaiterHiredState();
            int dishes = GetUnlockedDishesCount();
            bool allReqs = AreAllPrerequisitesMet();
            bool canAfford = HasEnoughCredits();

            if (!isPlanet2Unlocked)
            {
                signTitleText.text = allReqs && canAfford
                    ? LocalizationManager2D.Format("planet.portal_buy", UnlockCost)
                    : LocalizationManager2D.Format("planet.portal_locked", UnlockCost);

                signTitleText.color = allReqs && canAfford
                    ? new Color(0.55f, 1.0f, 0.72f, 1f)
                    : new Color(1.0f, 0.86f, 0.36f, 1f);

                signReqText.text = LocalizationManager2D.Format(
                    "planet.portal_reqs_short",
                    tables,
                    waiter ? "✓" : "✗",
                    dishes
                );
                signReqText.color = allReqs
                    ? new Color(0.68f, 1.0f, 0.82f, 1f)
                    : new Color(0.88f, 0.86f, 0.96f, 0.95f);

                if (signBgRenderer != null)
                {
                    signBgRenderer.color = (allReqs && canAfford)
                        ? new Color(0.14f, 0.48f, 0.30f, 0.96f)
                        : new Color(0.18f, 0.13f, 0.32f, 0.95f);
                }
            }
            else
            {
                signTitleText.text = currentPlanetIndex == 1
                    ? LocalizationManager2D.Get("planet.travel_to_2")
                    : LocalizationManager2D.Get("planet.travel_to_1");
                signTitleText.color = new Color(0.62f, 1.0f, 0.85f, 1f);

                signReqText.text = currentPlanetIndex == 1
                    ? LocalizationManager2D.Get("planet.current_1")
                    : LocalizationManager2D.Get("planet.current_2");
                signReqText.color = new Color(1.0f, 0.90f, 0.55f, 1f);

                if (signBgRenderer != null)
                {
                    signBgRenderer.color = currentPlanetIndex == 1
                        ? new Color(0.36f, 0.16f, 0.48f, 0.96f)
                        : new Color(0.14f, 0.36f, 0.52f, 0.96f);
                }
            }

            ApplyPlanetAtmosphereTint(currentPlanetIndex);
        }

        private void BuildPortalVisuals()
        {
            tapCollider = GetComponent<BoxCollider2D>();
            if (tapCollider == null)
            {
                tapCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            tapCollider.isTrigger = true;
            tapCollider.size = new Vector2(2.6f, 2.8f);
            tapCollider.offset = new Vector2(0f, -0.15f);

            // Outer glowing warp ring
            var ringGo = new GameObject("PortalRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            ringGo.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
            portalRingRenderer = ringGo.AddComponent<SpriteRenderer>();
            portalRingRenderer.sprite = CreatePortalRingSprite();
            portalRingRenderer.color = new Color(0.75f, 0.45f, 1.0f, 0.96f);
            portalRingRenderer.sortingOrder = 14;

            // Inner glowing planet core
            var coreGo = new GameObject("PortalCore");
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            coreGo.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            portalCoreRenderer = coreGo.AddComponent<SpriteRenderer>();
            portalCoreRenderer.sprite = CreatePortalCoreSprite();
            portalCoreRenderer.color = new Color(0.32f, 0.88f, 1.0f, 0.92f);
            portalCoreRenderer.sortingOrder = 15;

            // Info & checklist sign below the portal
            signRoot = new GameObject("PortalSign");
            signRoot.transform.SetParent(transform, false);
            signRoot.transform.localPosition = new Vector3(0f, -0.95f, 0f);

            var bgGo = new GameObject("SignBg");
            bgGo.transform.SetParent(signRoot.transform, false);
            bgGo.transform.localScale = new Vector3(1.85f, 1.18f, 1f);
            signBgRenderer = bgGo.AddComponent<SpriteRenderer>();
            signBgRenderer.sprite = CreateSignPillSprite();
            signBgRenderer.color = new Color(0.18f, 0.13f, 0.32f, 0.95f);
            signBgRenderer.sortingOrder = 25;

            var titleGo = new GameObject("TitleText");
            titleGo.transform.SetParent(signRoot.transform, false);
            titleGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            signTitleText = titleGo.AddComponent<TextMeshPro>();
            signTitleText.fontSize = 1.62f;
            signTitleText.fontStyle = FontStyles.Bold;
            signTitleText.alignment = TextAlignmentOptions.Center;
            signTitleText.sortingOrder = 26;
            signTitleText.rectTransform.sizeDelta = new Vector2(3.2f, 0.7f);

            var reqGo = new GameObject("ReqText");
            reqGo.transform.SetParent(signRoot.transform, false);
            reqGo.transform.localPosition = new Vector3(0f, -0.24f, 0f);
            signReqText = reqGo.AddComponent<TextMeshPro>();
            signReqText.fontSize = 1.32f;
            signReqText.fontStyle = FontStyles.Bold;
            signReqText.alignment = TextAlignmentOptions.Center;
            signReqText.sortingOrder = 26;
            signReqText.rectTransform.sizeDelta = new Vector2(3.3f, 0.65f);
        }

        private static Sprite s_ringSprite;
        private static Sprite CreatePortalRingSprite()
        {
            if (s_ringSprite != null) return s_ringSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.46f;
            float innerR = size * 0.30f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float d = Vector2.Distance(p, center);
                    float angle = Mathf.Atan2(y - center.y, x - center.x);
                    float notch = 0.5f + 0.5f * Mathf.Sin(angle * 8f);
                    float ringAlpha = Mathf.Clamp01(outerR - d) * Mathf.Clamp01(d - innerR);
                    float glow = Mathf.Lerp(0.65f, 1f, notch);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ringAlpha * glow));
                }
            }
            tex.Apply();
            s_ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 40f);
            return s_ringSprite;
        }

        private static Sprite s_coreSprite;
        private static Sprite CreatePortalCoreSprite()
        {
            if (s_coreSprite != null) return s_coreSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.38f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    float t = Mathf.Clamp01(1f - (d / maxR));
                    float alpha = t * t;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            s_coreSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 40f);
            return s_coreSprite;
        }

        private static Sprite s_pillSprite;
        private static Sprite CreateSignPillSprite()
        {
            if (s_pillSprite != null) return s_pillSprite;
            int w = 80, h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = h * 0.42f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, r, w - r);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, h * 0.5f));
                    float a = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            s_pillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return s_pillSprite;
        }
    }
}

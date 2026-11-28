using System;
using UnityEngine;
using UnityEngine.UI;
using SpaceKitchen.Entities;
using SpaceKitchen.Managers;
using SpaceKitchen.Localization;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Mobile HUD controller for Space Kitchen:
    /// - Credits counter with shiny Gold Coin icon (Package 3.3)
    /// - Enlarged top HUD buttons (Package 3.1)
    /// - 4-Table Live Kitchen Customer Patience & Mood Monitor Bars (Package 3.2)
    /// - Robot Waiter Hire (300 CR), Breakdown Emergency Alert, Natural Side Offer Box (150 CR / Free Ad Repair / 40 Capacity Ad Buff) (Package 2)
    /// - 2x Earnings Ad Buff Button & Glowing Gold Active Banner with Countdown (Package 5)
    /// </summary>
    [DisallowMultipleComponent]
    public class GameHUD2D : MonoBehaviour
    {
        [Header("HUD Badges")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Image goldCoinIconImage;
        [SerializeField] private Sprite goldCoinSprite;
        [SerializeField] private Text dayTimerText;

        [Header("Waiter Hire & Order Reporting")]
        [SerializeField] private Button hireWaiterButton;
        [SerializeField] private Image hireWaiterButtonBg;
        [SerializeField] private Text hireWaiterButtonText;
        [SerializeField] private GameObject customerStatusBadge;
        [SerializeField] private Image customerStatusBg;
        [SerializeField] private Text customerStatusText;
        [SerializeField] private GameObject alertBannerPanel;
        [SerializeField] private Image alertBannerBg;
        [SerializeField] private Text alertBannerText;

        [Header("Day Summary Modal")]
        [SerializeField] private GameObject daySummaryPanel;
        [SerializeField] private Text summaryTitleText;
        [SerializeField] private Text summaryDetailsText;
        [SerializeField] private Button nextDayButton;

        [Header("Settings & Main Menu")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsModalUI2D inGameSettingsModal;

        [Header("Animation")]
        [SerializeField] private float popScaleMultiplier = 1.25f;
        [SerializeField] private float popRecoverySpeed = 7f;

        private bool isCreditsPopping;
        private float alertBannerTimer;
        private bool hasFuriousCustomer;
        private Customer2D[] cachedCustomers;

        // Package 3.2: 4-Table Kitchen Live Customer Patience Monitor
        private struct KitchenTableBarUI
        {
            public GameObject root;
            public Image bgImage;
            public RectTransform fillRect;
            public Image fillImage;
            public Text labelText;
        }
        private GameObject kitchenMonitorPanel;
        private readonly KitchenTableBarUI[] kitchenTableBars = new KitchenTableBarUI[4];

        // Package 2: Natural Side Offer Box for Waiter Repair & 40-Order Capacity Buff
        private GameObject waiterOfferPanel;
        private RectTransform waiterOfferRect;
        private Text waiterOfferTitleText;
        private Text waiterOfferBodyText;
        private Button btnRepairCredits;
        private Text btnRepairCreditsText;
        private Button btnRepairAd;
        private Text btnRepairAdText;
        private Button btnUpgradeCapAd;
        private Text btnUpgradeCapAdText;
        private float waiterOfferSlideProgress;

        // Package 5: 2x Earnings Side Offer Box, Question Modal (Pauses Game) & Glowing Gold Badge
        private Button btnDoubleEarningsAd;
        private RectTransform btnDoubleEarningsRect;
        private Image btnDoubleEarningsBg;
        private Text btnDoubleEarningsText;
        private float doubleOfferSlideProgress;
        private GameObject modalDoubleEarningsQuestion;
        private Text modal2xTitleText;
        private Text modal2xBodyText;
        private Button btnModal2xWatch;
        private Text btnModal2xWatchText;
        private Button btnModal2xClose;
        private Text btnModal2xCloseText;
        private GameObject bannerDoubleEarningsPanel;
        private Image bannerDoubleEarningsFill;
        private Text bannerDoubleEarningsText;

        // Quests & Achievements UI
        private struct QuestCardUI
        {
            public Image bgImage;
            public Button cardButton;
            public Text titleText;
            public Text starsText;
            public Text descText;
            public RectTransform progressFillRect;
            public Image progressFillImage;
            public Text progressText;
            public Image rewardBadgeBg;
            public Button rewardBadgeButton;
            public Text rewardBadgeText;
        }

        private Button btnQuests;
        private Image btnQuestsBg;
        private Outline btnQuestsOutline;
        private Text btnQuestsText;
        private float questsBtnPopTimer;
        private GameObject modalQuests;
        private Text modalQuestsTitleText;
        private Text modalQuestsSubtitleText;
        private Button btnCloseQuests;
        private Text btnCloseQuestsText;
        private Button btnOpenLeaderboard;
        private Image btnOpenLeaderboardBg;
        private Text btnOpenLeaderboardText;
        private Button btnGpgsConnect;
        private Image btnGpgsConnectBg;
        private Text btnGpgsConnectText;
        private Button btnGpgsAchievements;
        private Text btnGpgsAchievementsText;
        private Button btnApproveRankUp;
        private Image btnApproveRankUpBg;
        private Text btnApproveRankUpText;
        private Image topRankBadgeImage;
        private Image modalRankBadgeImage;
        private RectTransform modalXpBarFillRect;
        private Image modalXpBarFillImage;
        private Text modalXpBarText;
        private string gpgsModalStatusOverride;
        private OnlineMatchHUD2D onlineMatchHud;
        private readonly QuestCardUI[] questCards = new QuestCardUI[QuestManager2D.TotalTierCount];

        public const string PlayStoreUrl = "https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace";

        private bool IsWaiterHired => WaiterController2D.Instance != null && WaiterController2D.Instance.IsHired;

        private void Awake()
        {
            if (nextDayButton != null)
            {
                nextDayButton.onClick.RemoveAllListeners();
                nextDayButton.onClick.AddListener(HandleNextDayClicked);
            }

            if (hireWaiterButton != null)
            {
                hireWaiterButton.onClick.RemoveAllListeners();
                hireWaiterButton.onClick.AddListener(HandleHireWaiterClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(HandleSettingsButtonClicked);
            }

            if (daySummaryPanel != null)
            {
                daySummaryPanel.SetActive(false);
            }

            if (alertBannerPanel != null)
            {
                alertBannerPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            Customer2D.OnAnyCustomerArrived += HandleCustomerArrived;
            Customer2D.OnAnyCustomerOrderTaken += HandleCustomerOrderTaken;
            Customer2D.OnAnyCustomerFurious += HandleCustomerFurious;
            Customer2D.OnAnyCustomerLeftAngry += HandleCustomerLeftAngry;
            Customer2D.OnAnyCustomerStateChanged += RefreshCustomerStatusBadge;
            Customer2D.OnAnyTableUnlocked += HandleAnyTableUnlocked;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            GooglePlayGamesManager2D.EnsureInstance().OnStateChanged += HandleGpgsStateChanged;
        }

        private void OnDisable()
        {
            Customer2D.OnAnyCustomerArrived -= HandleCustomerArrived;
            Customer2D.OnAnyCustomerOrderTaken -= HandleCustomerOrderTaken;
            Customer2D.OnAnyCustomerFurious -= HandleCustomerFurious;
            Customer2D.OnAnyCustomerLeftAngry -= HandleCustomerLeftAngry;
            Customer2D.OnAnyCustomerStateChanged -= RefreshCustomerStatusBadge;
            Customer2D.OnAnyTableUnlocked -= HandleAnyTableUnlocked;
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.OnStateChanged -= HandleGpgsStateChanged;
            }
        }

        private void Start()
        {
            cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            Array.Sort(cachedCustomers, (a, b) => a.TableIndex.CompareTo(b.TableIndex));

            QuestManager2D.EnsureInstance();
            ChefExperienceManager2D.EnsureInstance();
            Stations.PlanetPortalStation2D.EnsureInScene();
            SweetPlanetAtmosphere2D.EnsureIfSweetPlanet();

            EnsureGoldCoinIcon();
            EnsureKitchenCustomerMonitorBars();
            EnsureWaiterSideOfferPanel();
            EnsureDoubleEarningsUI();
            EnsureQuestsUI();
            onlineMatchHud = OnlineMatchHUD2D.EnsureOnHud(creditsText != null && creditsText.transform.parent != null ? creditsText.transform.parent.parent : transform);

            if (ChefExperienceManager2D.Instance != null)
            {
                ChefExperienceManager2D.Instance.OnXpChanged += HandleChefXpChanged;
            }

            if (QuestManager2D.Instance != null)
            {
                QuestManager2D.Instance.OnQuestTierCompleted += HandleQuestTierCompleted;
                QuestManager2D.Instance.OnQuestReadyToClaim += HandleQuestReadyToClaim;
                QuestManager2D.Instance.OnQuestsUpdated += HandleQuestsUpdated;
            }

            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged += HandleWaiterHiredStateChanged;
                WaiterController2D.Instance.OnWaiterBrokeDown += HandleWaiterBrokeDown;
                WaiterController2D.Instance.OnWaiterRepaired += HandleWaiterRepaired;
                WaiterController2D.Instance.OnWaiterDeliveriesChanged += HandleWaiterDeliveriesChanged;
            }

            if (ServiceOrderManager2D.Instance != null)
            {
                ServiceOrderManager2D.Instance.OnCountsChanged += HandleServiceCountsChanged;
            }

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.OnRoomChanged += HandleRoomChanged;
            }

            if (GameManager2D.Instance != null)
            {
                bool showTimer = GameManager2D.Instance.IsChallengeMode;
                if (dayTimerText != null && dayTimerText.transform.parent != null)
                {
                    dayTimerText.transform.parent.gameObject.SetActive(showTimer);
                }

                GameManager2D.Instance.OnCreditsChanged += HandleCreditsChanged;
                GameManager2D.Instance.OnDayTimerChanged += HandleDayTimerChanged;
                GameManager2D.Instance.OnDayCompleted += HandleDayCompleted;
                GameManager2D.Instance.OnDayStarted += HandleDayStarted;
                GameManager2D.Instance.OnDoubleEarningsChanged += HandleDoubleEarningsChanged;
                GameManager2D.Instance.OnDoubleEarningsSideOfferChanged += HandleDoubleEarningsSideOfferChanged;

                HandleCreditsChanged(GameManager2D.Instance.TotalCredits, 0);
                HandleDoubleEarningsChanged(GameManager2D.Instance.IsDoubleEarningsActive, GameManager2D.Instance.DoubleEarningsRemaining);
                HandleDoubleEarningsSideOfferChanged(GameManager2D.Instance.IsDoubleEarningsSideOfferVisible);
                if (showTimer)
                {
                    HandleDayTimerChanged(GameManager2D.Instance.CurrentDay, GameManager2D.Instance.DayTimeRemaining);
                }
            }
            else
            {
                if (dayTimerText != null && dayTimerText.transform.parent != null)
                {
                    dayTimerText.transform.parent.gameObject.SetActive(false);
                }
            }

            RefreshWaiterAndOrderUI();
            UpdateKitchenCustomerMonitorBars();

            // If waiter was already broken when loading save, show offer panel (unless dismissed in this session)
            if (WaiterController2D.Instance != null && WaiterController2D.Instance.IsBroken)
            {
                bool dismissedInSession = GameManager2D.Instance != null && GameManager2D.Instance.HasDismissedWaiterAdOfferInSession;
                if (!dismissedInSession)
                {
                    ShowWaiterOfferPanel(true);
                }
            }
        }

        private void OnDestroy()
        {
            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged -= HandleWaiterHiredStateChanged;
                WaiterController2D.Instance.OnWaiterBrokeDown -= HandleWaiterBrokeDown;
                WaiterController2D.Instance.OnWaiterRepaired -= HandleWaiterRepaired;
                WaiterController2D.Instance.OnWaiterDeliveriesChanged -= HandleWaiterDeliveriesChanged;
            }

            if (ServiceOrderManager2D.Instance != null)
            {
                ServiceOrderManager2D.Instance.OnCountsChanged -= HandleServiceCountsChanged;
            }

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.OnRoomChanged -= HandleRoomChanged;
            }

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.OnCreditsChanged -= HandleCreditsChanged;
                GameManager2D.Instance.OnDayTimerChanged -= HandleDayTimerChanged;
                GameManager2D.Instance.OnDayCompleted -= HandleDayCompleted;
                GameManager2D.Instance.OnDayStarted -= HandleDayStarted;
                GameManager2D.Instance.OnDoubleEarningsChanged -= HandleDoubleEarningsChanged;
                GameManager2D.Instance.OnDoubleEarningsSideOfferChanged -= HandleDoubleEarningsSideOfferChanged;
            }

            if (QuestManager2D.Instance != null)
            {
                QuestManager2D.Instance.OnQuestTierCompleted -= HandleQuestTierCompleted;
                QuestManager2D.Instance.OnQuestReadyToClaim -= HandleQuestReadyToClaim;
                QuestManager2D.Instance.OnQuestsUpdated -= HandleQuestsUpdated;
            }

            if (ChefExperienceManager2D.Instance != null)
            {
                ChefExperienceManager2D.Instance.OnXpChanged -= HandleChefXpChanged;
            }
        }

        public bool IsAnyHudModalOpen =>
            (modalQuests != null && modalQuests.activeInHierarchy) ||
            (modalDoubleEarningsQuestion != null && modalDoubleEarningsQuestion.activeInHierarchy) ||
            (onlineMatchHud != null && onlineMatchHud.IsDuelModalOpen);

        private void Update()
        {
            // Strictly enforce background pause whenever Quests or 2x Question modal is open
            // so customers, timers, and greenhouse never continue running behind open modals!
            if (IsAnyHudModalOpen)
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

            if (isCreditsPopping && creditsText != null)
            {
                creditsText.transform.localScale = Vector3.Lerp(
                    creditsText.transform.localScale,
                    Vector3.one,
                    Time.deltaTime * popRecoverySpeed
                );

                if (Vector3.Distance(creditsText.transform.localScale, Vector3.one) < 0.01f)
                {
                    creditsText.transform.localScale = Vector3.one;
                    isCreditsPopping = false;
                }
            }

            bool waiterBroken = WaiterController2D.Instance != null && WaiterController2D.Instance.IsBroken;
            if (waiterBroken)
            {
                if (alertBannerPanel != null)
                {
                    if (!alertBannerPanel.activeSelf)
                    {
                        alertBannerPanel.SetActive(true);
                    }
                    if (alertBannerBg != null)
                    {
                        alertBannerBg.color = new Color(0.92f, 0.18f, 0.18f, 0.98f);
                    }
                    if (alertBannerText != null)
                    {
                        alertBannerText.text = LocalizationManager2D.Get("hud.waiter_broken_alert");
                        alertBannerText.color = Color.white;
                    }
                    float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.025f;
                    alertBannerPanel.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
            else if (alertBannerTimer > 0f)
            {
                alertBannerTimer -= Time.deltaTime;
                if (alertBannerPanel != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 12f) * 0.03f;
                    alertBannerPanel.transform.localScale = new Vector3(pulse, pulse, 1f);
                }

                if (alertBannerTimer <= 0f && alertBannerPanel != null)
                {
                    alertBannerPanel.transform.localScale = Vector3.one;
                    alertBannerPanel.SetActive(false);
                }
            }

            // Live 60 FPS update for the 4 Kitchen Customer Patience Bars
            UpdateKitchenCustomerMonitorBars();

            // Smooth slide-in animation for the natural Waiter Tech Support Offer Box
            if (waiterOfferPanel != null && waiterOfferPanel.activeSelf && waiterOfferRect != null)
            {
                waiterOfferSlideProgress = Mathf.MoveTowards(waiterOfferSlideProgress, 1f, Time.unscaledDeltaTime * 4.2f);
                float smooth = 1f - Mathf.Pow(1f - waiterOfferSlideProgress, 3f);
                waiterOfferRect.anchoredPosition = Vector2.Lerp(new Vector2(460f, -40f), new Vector2(-18f, -40f), smooth);
            }

            // Smooth slide-in + gentle pulse for the scheduled "2x Kazanmak İster misin?" Side Offer Box
            if (btnDoubleEarningsAd != null && btnDoubleEarningsAd.gameObject.activeSelf && btnDoubleEarningsRect != null)
            {
                doubleOfferSlideProgress = Mathf.MoveTowards(doubleOfferSlideProgress, 1f, Time.unscaledDeltaTime * 4.0f);
                float smooth = 1f - Mathf.Pow(1f - doubleOfferSlideProgress, 3f);
                btnDoubleEarningsRect.anchoredPosition = Vector2.Lerp(new Vector2(-420f, 0f), new Vector2(18f, 0f), smooth);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5.5f) * 0.035f;
                btnDoubleEarningsRect.localScale = new Vector3(pulse, pulse, 1f);
            }

            // Pulse and shine the Gold Badge (Badge_Credits) when 2x Earnings is active!
            if (GameManager2D.Instance != null && GameManager2D.Instance.IsDoubleEarningsActive && creditsText != null)
            {
                Transform badgeTr = creditsText.transform.parent;
                if (badgeTr != null)
                {
                    float glow = (Mathf.Sin(Time.time * 8f) + 1f) * 0.5f;
                    var badgeImg = badgeTr.GetComponent<Image>();
                    if (badgeImg != null)
                    {
                        badgeImg.color = Color.Lerp(new Color(0.88f, 0.58f, 0.08f, 0.98f), new Color(1f, 0.86f, 0.22f, 0.98f), glow);
                    }
                    if (goldCoinIconImage != null)
                    {
                        float iconPulse = 1f + Mathf.Sin(Time.time * 10f) * 0.12f;
                        goldCoinIconImage.transform.localScale = new Vector3(iconPulse, iconPulse, 1f);
                    }
                }
            }

            // Glow & pulse the top Quests button ONLY when an actual quest reward is claimable
            // OR when a Chef Rank-Up is ready for manual approval!
            if (btnQuests != null)
            {
                bool hasClaimableQuest = QuestManager2D.Instance != null && QuestManager2D.Instance.HasAnyClaimableQuest();
                bool hasRankUpApproval = ChefExperienceManager2D.Instance != null && ChefExperienceManager2D.Instance.IsRankUpReadyToApprove;
                bool hasClaimable = hasClaimableQuest || hasRankUpApproval;
                if (hasClaimable)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 7.5f) * 0.06f;
                    btnQuests.transform.localScale = new Vector3(pulse, pulse, 1f);
                    float glow = (Mathf.Sin(Time.unscaledTime * 9.0f) + 1f) * 0.5f;
                    if (btnQuestsBg != null)
                    {
                        btnQuestsBg.color = Color.Lerp(
                            new Color(0.76f, 0.50f, 0.08f, 0.98f),
                            new Color(0.98f, 0.78f, 0.16f, 0.99f),
                            glow
                        );
                    }
                    if (btnQuestsOutline != null)
                    {
                        btnQuestsOutline.effectColor = Color.Lerp(
                            new Color(1.0f, 0.88f, 0.30f, 0.95f),
                            new Color(1.0f, 1.0f, 0.85f, 1.0f),
                            glow
                        );
                    }
                    if (btnQuestsText != null)
                    {
                        btnQuestsText.color = new Color(0.16f, 0.09f, 0.01f, 1f);
                    }
                }
                else if (questsBtnPopTimer > 0f)
                {
                    questsBtnPopTimer = Mathf.Max(0f, questsBtnPopTimer - Time.unscaledDeltaTime);
                    float t = questsBtnPopTimer / 1.6f;
                    float scale = 1f + Mathf.Sin(Time.unscaledTime * 14f) * 0.08f * t;
                    btnQuests.transform.localScale = new Vector3(scale, scale, 1f);
                    if (btnQuestsBg != null)
                    {
                        float flash = (Mathf.Sin(Time.unscaledTime * 16f) + 1f) * 0.5f;
                        btnQuestsBg.color = Color.Lerp(
                            new Color(0.16f, 0.14f, 0.28f, 0.95f),
                            new Color(0.62f, 0.46f, 0.12f, 0.98f),
                            flash * t
                        );
                    }
                }
                else
                {
                    btnQuests.transform.localScale = Vector3.one;
                    if (btnQuestsBg != null)
                    {
                        btnQuestsBg.color = new Color(0.16f, 0.14f, 0.28f, 0.95f);
                    }
                    if (btnQuestsOutline != null)
                    {
                        btnQuestsOutline.effectColor = new Color(1.0f, 0.82f, 0.26f, 0.92f);
                    }
                    if (btnQuestsText != null)
                    {
                        btnQuestsText.color = new Color(1.0f, 0.92f, 0.62f, 1f);
                    }
                }
            }
        }

        // =====================================================================
        // PACKAGE 3.3: SHINY GOLD COIN ICON ON CREDITS BADGE
        // =====================================================================
        private void EnsureGoldCoinIcon()
        {
            if (creditsText == null) return;
            Transform badgeTr = creditsText.transform.parent;
            if (badgeTr == null) return;

            Transform existingIcon = badgeTr.Find("Icon_GoldCoin");
            if (existingIcon != null)
            {
                goldCoinIconImage = existingIcon.GetComponent<Image>();
            }
            else
            {
                GameObject iconGo = new GameObject("Icon_GoldCoin");
                iconGo.transform.SetParent(badgeTr, false);
                var rect = iconGo.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(8f, 0f);
                rect.sizeDelta = new Vector2(42f, 42f);

                goldCoinIconImage = iconGo.AddComponent<Image>();
                goldCoinIconImage.raycastTarget = false;
            }

            if (goldCoinIconImage != null)
            {
                var r = goldCoinIconImage.GetComponent<RectTransform>();
                if (r != null)
                {
                    r.anchoredPosition = new Vector2(8f, 0f);
                    r.sizeDelta = new Vector2(42f, 42f);
                }
                goldCoinIconImage.sprite = goldCoinSprite != null ? goldCoinSprite : CreateProceduralGoldCoinSprite();
                goldCoinIconImage.color = Color.white;
            }

            // Left-align creditsText immediately next to the Gold Coin icon and leave room on the right for 2X badge!
            creditsText.alignment = TextAnchor.MiddleLeft;
            var txtRect = creditsText.GetComponent<RectTransform>();
            if (txtRect != null)
            {
                bool is2x = GameManager2D.Instance != null && GameManager2D.Instance.IsDoubleEarningsActive;
                txtRect.anchorMin = new Vector2(0f, 0f);
                txtRect.anchorMax = new Vector2(1f, 1f);
                txtRect.offsetMin = new Vector2(54f, 2f);
                txtRect.offsetMax = new Vector2(is2x ? -76f : -8f, -2f);
            }
        }

        private static Sprite CreateProceduralGoldCoinSprite()
        {
            return FloatingText2D.GetOrCreateStarGoldCoinSprite();
        }

        private Transform GetHudContainer()
        {
            Transform sac = transform.Find("SafeAreaContainer");
            return sac != null ? sac : transform;
        }

        // =====================================================================
        // PACKAGE 3.2: 4-TABLE LIVE CUSTOMER PATIENCE BARS IN KITCHEN
        // =====================================================================
        private void EnsureKitchenCustomerMonitorBars()
        {
            Transform container = GetHudContainer();
            Transform existing = container.Find("Panel_KitchenCustomerMonitor");
            if (existing != null)
            {
                kitchenMonitorPanel = existing.gameObject;
                var panelRect = kitchenMonitorPanel.GetComponent<RectTransform>();
                if (panelRect != null)
                {
                    panelRect.anchorMin = new Vector2(0.015f, 0.796f);
                    panelRect.anchorMax = new Vector2(0.985f, 0.828f);
                    panelRect.offsetMin = Vector2.zero;
                    panelRect.offsetMax = Vector2.zero;
                }
            }
            else
            {
                kitchenMonitorPanel = new GameObject("Panel_KitchenCustomerMonitor");
                kitchenMonitorPanel.transform.SetParent(container, false);
                var panelRect = kitchenMonitorPanel.AddComponent<RectTransform>();
                // Positioned right along the Kitchen_TopDivider bulkhead beam below the Recipe Notebook
                panelRect.anchorMin = new Vector2(0.015f, 0.796f);
                panelRect.anchorMax = new Vector2(0.985f, 0.828f);
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;

                var panelBg = kitchenMonitorPanel.AddComponent<Image>();
                panelBg.color = new Color(0.10f, 0.12f, 0.18f, 0.90f);
                panelBg.raycastTarget = false;
            }

            Font uiFont = creditsText != null ? creditsText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Hide legacy TableBar_4 if present in scene (Section 2.2: 3 customer tables in Dining Room)
            Transform legacyBar4 = kitchenMonitorPanel.transform.Find("TableBar_4");
            if (legacyBar4 != null)
            {
                legacyBar4.gameObject.SetActive(false);
            }

            for (int i = 0; i < 3; i++)
            {
                string barName = "TableBar_" + (i + 1);
                Transform barTr = kitchenMonitorPanel.transform.Find(barName);
                GameObject barGo;
                if (barTr != null)
                {
                    barGo = barTr.gameObject;
                }
                else
                {
                    barGo = new GameObject(barName);
                    barGo.transform.SetParent(kitchenMonitorPanel.transform, false);
                }

                var rect = barGo.GetComponent<RectTransform>();
                if (rect == null) rect = barGo.AddComponent<RectTransform>();
                float colWidth = 0.322f;
                float gap = 0.011f;
                float startX = 0.006f + i * (colWidth + gap);
                rect.anchorMin = new Vector2(startX, 0.12f);
                rect.anchorMax = new Vector2(startX + colWidth, 0.88f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var bgImg = barGo.GetComponent<Image>();
                if (bgImg == null) bgImg = barGo.AddComponent<Image>();
                bgImg.color = new Color(0.20f, 0.22f, 0.30f, 0.95f);
                bgImg.raycastTarget = false;

                Transform fillTr = barGo.transform.Find("Fill");
                GameObject fillGo = fillTr != null ? fillTr.gameObject : new GameObject("Fill");
                if (fillTr == null) fillGo.transform.SetParent(barGo.transform, false);
                var fillRect = fillGo.GetComponent<RectTransform>();
                if (fillRect == null) fillRect = fillGo.AddComponent<RectTransform>();
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.offsetMin = new Vector2(2f, 2f);
                fillRect.offsetMax = new Vector2(-2f, -2f);

                var fillImg = fillGo.GetComponent<Image>();
                if (fillImg == null) fillImg = fillGo.AddComponent<Image>();
                fillImg.color = new Color(0.25f, 0.88f, 0.48f, 0.92f);
                fillImg.raycastTarget = false;

                Transform lblTr = barGo.transform.Find("Label");
                GameObject lblGo = lblTr != null ? lblTr.gameObject : new GameObject("Label");
                if (lblTr == null) lblGo.transform.SetParent(barGo.transform, false);
                var lblRect = lblGo.GetComponent<RectTransform>();
                if (lblRect == null) lblRect = lblGo.AddComponent<RectTransform>();
                lblRect.anchorMin = Vector2.zero;
                lblRect.anchorMax = Vector2.one;
                lblRect.offsetMin = new Vector2(3f, 0f);
                lblRect.offsetMax = new Vector2(-3f, 0f);

                var lblTxt = lblGo.GetComponent<Text>();
                if (lblTxt == null) lblTxt = lblGo.AddComponent<Text>();
                if (uiFont != null) lblTxt.font = uiFont;
                lblTxt.fontSize = 23;
                lblTxt.fontStyle = FontStyle.Bold;
                lblTxt.alignment = TextAnchor.MiddleCenter;
                lblTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                lblTxt.verticalOverflow = VerticalWrapMode.Overflow;
                lblTxt.color = Color.white;
                lblTxt.raycastTarget = false;

                kitchenTableBars[i] = new KitchenTableBarUI
                {
                    root = barGo,
                    bgImage = bgImg,
                    fillRect = fillRect,
                    fillImage = fillImg,
                    labelText = lblTxt
                };
            }
        }

        private void UpdateKitchenCustomerMonitorBars()
        {
            if (kitchenMonitorPanel == null) return;

            bool inKitchen = RoomNavigationManager2D.Instance == null ||
                             RoomNavigationManager2D.Instance.CurrentRoom == RoomView.Kitchen;
            if (kitchenMonitorPanel.activeSelf != inKitchen)
            {
                kitchenMonitorPanel.SetActive(inKitchen);
            }
            if (!inKitchen) return;

            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
                Array.Sort(cachedCustomers, (a, b) => a.TableIndex.CompareTo(b.TableIndex));
            }

            for (int i = 0; i < 3; i++)
            {
                var bar = kitchenTableBars[i];
                if (bar.root == null) continue;

                int tableNum = i + 1;
                Customer2D c = null;
                for (int k = 0; k < cachedCustomers.Length; k++)
                {
                    if (cachedCustomers[k] != null && cachedCustomers[k].TableIndex == tableNum)
                    {
                        c = cachedCustomers[k];
                        break;
                    }
                }

                if (c == null || !c.IsTableUnlocked)
                {
                    bar.fillRect.anchorMax = new Vector2(0f, 1f);
                    bar.bgImage.color = new Color(0.16f, 0.16f, 0.22f, 0.78f);
                    bar.labelText.text = LocalizationManager2D.Format("hud.kbar_locked", tableNum);
                    bar.labelText.color = new Color(0.65f, 0.65f, 0.75f, 0.75f);
                    bar.root.transform.localScale = Vector3.one;
                    continue;
                }

                switch (c.State)
                {
                    case CustomerState.WaitingToOrder:
                    case CustomerState.ThinkingOrder:
                    {
                        float ratio = c.PatienceRatio;
                        bar.fillRect.anchorMax = new Vector2(ratio, 1f);
                        bar.fillImage.color = new Color(0.24f, 0.70f, 0.98f, 0.95f); // Bright Sky Blue -> Waiting to have order taken!
                        bar.bgImage.color = new Color(0.14f, 0.24f, 0.38f, 0.95f);
                        bar.labelText.text = LocalizationManager2D.Format("hud.kbar_order", tableNum);
                        bar.labelText.color = new Color(0.95f, 0.98f, 1f, 1f);
                        float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.03f;
                        bar.root.transform.localScale = new Vector3(pulse, pulse, 1f);
                        break;
                    }

                    case CustomerState.WaitingForFood:
                    {
                        float ratio = c.PatienceRatio;
                        bar.fillRect.anchorMax = new Vector2(ratio, 1f);
                        string dishShort = LocalizationManager2D.GetDishShortName(c.DesiredDish);

                        if (c.Mood == CustomerMood.Furious || ratio < c.CurrentYellowRatioThreshold)
                        {
                            float flash = (Mathf.Sin(Time.time * 14f) + 1f) * 0.5f;
                            bar.fillImage.color = Color.Lerp(new Color(0.92f, 0.16f, 0.16f, 0.98f), new Color(1f, 0.38f, 0.22f, 0.98f), flash);
                            bar.bgImage.color = new Color(0.38f, 0.12f, 0.12f, 0.96f);
                            bar.labelText.text = LocalizationManager2D.Format("hud.kbar_angry", tableNum, dishShort);
                            bar.labelText.color = new Color(1f, 0.95f, 0.92f, 1f);
                            float shake = 1f + Mathf.Sin(Time.time * 16f) * 0.05f;
                            bar.root.transform.localScale = new Vector3(shake, shake, 1f);
                        }
                        else if (c.Mood == CustomerMood.Impatient || ratio < c.CurrentGreenRatioThreshold)
                        {
                            bar.fillImage.color = new Color(0.96f, 0.72f, 0.18f, 0.95f); // Warm Amber (15s)
                            bar.bgImage.color = new Color(0.28f, 0.22f, 0.14f, 0.95f);
                            bar.labelText.text = LocalizationManager2D.Format("hud.kbar_wait", tableNum, dishShort);
                            bar.labelText.color = Color.white;
                            bar.root.transform.localScale = Vector3.one;
                        }
                        else
                        {
                            bar.fillImage.color = new Color(0.22f, 0.82f, 0.42f, 0.94f); // Fresh Green (18s)
                            bar.bgImage.color = new Color(0.16f, 0.26f, 0.20f, 0.95f);
                            bar.labelText.text = LocalizationManager2D.Format("hud.kbar_wait", tableNum, dishShort);
                            bar.labelText.color = Color.white;
                            bar.root.transform.localScale = Vector3.one;
                        }
                        break;
                    }

                    case CustomerState.Eating:
                    {
                        bar.fillRect.anchorMax = new Vector2(1f, 1f);
                        bar.fillImage.color = new Color(0.38f, 0.88f, 0.65f, 0.85f);
                        bar.bgImage.color = new Color(0.18f, 0.28f, 0.24f, 0.92f);
                        bar.labelText.text = LocalizationManager2D.Format("hud.kbar_eating", tableNum);
                        bar.labelText.color = new Color(0.92f, 1f, 0.95f, 1f);
                        bar.root.transform.localScale = Vector3.one;
                        break;
                    }

                    default:
                    {
                        bar.fillRect.anchorMax = new Vector2(0f, 1f);
                        bar.bgImage.color = new Color(0.20f, 0.22f, 0.28f, 0.85f);
                        bar.labelText.text = LocalizationManager2D.Format("hud.kbar_empty", tableNum);
                        bar.labelText.color = new Color(0.78f, 0.80f, 0.88f, 0.85f);
                        bar.root.transform.localScale = Vector3.one;
                        break;
                    }
                }
            }
        }

        // =====================================================================
        // PACKAGE 2: NATURAL TECH SUPPORT SIDE OFFER BOX (AD REPAIR & CLOSE)
        // =====================================================================
        private void EnsureWaiterSideOfferPanel()
        {
            Transform container = GetHudContainer();
            Font uiFont = creditsText != null ? creditsText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Transform existing = container.Find("Panel_WaiterTechOffer");
            if (existing != null)
            {
                waiterOfferPanel = existing.gameObject;
                waiterOfferRect = waiterOfferPanel.GetComponent<RectTransform>();
                if (waiterOfferRect != null) waiterOfferRect.sizeDelta = new Vector2(520f, 300f);

                var tTr = existing.Find("Title");
                if (tTr != null) waiterOfferTitleText = tTr.GetComponent<Text>();
                var bTr = existing.Find("Body");
                if (bTr != null) waiterOfferBodyText = bTr.GetComponent<Text>();

                var adTr = existing.Find("Btn_RepairAd");
                if (adTr != null)
                {
                    btnRepairAd = adTr.GetComponent<Button>();
                    btnRepairAdText = adTr.GetComponentInChildren<Text>();
                    var rt = adTr.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.06f, 0.28f);
                        rt.anchorMax = new Vector2(0.94f, 0.50f);
                    }
                    btnRepairAd.onClick.RemoveAllListeners();
                    btnRepairAd.onClick.AddListener(HandleRepairWithAdClicked);
                }

                // Hide the old 40-capacity button inside this side box
                var capTr = existing.Find("Btn_UpgradeCapAd");
                if (capTr != null) capTr.gameObject.SetActive(false);

                // Repurpose Btn_RepairCredits as the "CLOSE / KAPAT" button!
                var closeTr = existing.Find("Btn_RepairCredits");
                if (closeTr != null)
                {
                    btnRepairCredits = closeTr.GetComponent<Button>();
                    btnRepairCreditsText = closeTr.GetComponentInChildren<Text>();
                    var img = closeTr.GetComponent<Image>();
                    if (img != null) img.color = new Color(0.75f, 0.28f, 0.28f, 0.96f);
                    if (btnRepairCreditsText != null) btnRepairCreditsText.color = Color.white;
                    var rt = closeTr.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.20f, 0.06f);
                        rt.anchorMax = new Vector2(0.80f, 0.23f);
                    }
                    btnRepairCredits.onClick.RemoveAllListeners();
                    btnRepairCredits.onClick.AddListener(HandleCloseWaiterOfferClicked);
                }

                RefreshWaiterOfferTexts();
                return;
            }

            waiterOfferPanel = new GameObject("Panel_WaiterTechOffer");
            waiterOfferPanel.transform.SetParent(container, false);
            waiterOfferRect = waiterOfferPanel.AddComponent<RectTransform>();
            waiterOfferRect.anchorMin = new Vector2(1f, 0.5f);
            waiterOfferRect.anchorMax = new Vector2(1f, 0.5f);
            waiterOfferRect.pivot = new Vector2(1f, 0.5f);
            waiterOfferRect.anchoredPosition = new Vector2(-18f, -40f);
            waiterOfferRect.sizeDelta = new Vector2(520f, 300f);

            var bg = waiterOfferPanel.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.18f, 0.26f, 0.97f);

            var outline = waiterOfferPanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.88f, 0.98f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            // Title
            waiterOfferTitleText = CreateOfferText(waiterOfferPanel.transform, "Title", uiFont, 26, FontStyle.Bold,
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f), new Color(0.55f, 0.96f, 1f, 1f));

            // Body
            waiterOfferBodyText = CreateOfferText(waiterOfferPanel.transform, "Body", uiFont, 20, FontStyle.Normal,
                new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.77f), new Color(0.92f, 0.94f, 0.98f, 0.95f));

            // Option 1: Watch Ad & Repair Waiter
            btnRepairAd = CreateOfferButton(waiterOfferPanel.transform, "Btn_RepairAd", uiFont,
                new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.50f),
                new Color(0.20f, 0.72f, 0.44f, 0.98f), Color.white, out btnRepairAdText);
            btnRepairAd.onClick.AddListener(HandleRepairWithAdClicked);

            // Option 2: Close (Kapat) -> Keeps top broken alert visible; player can tap the waiter in Service Room to repair with gold!
            btnRepairCredits = CreateOfferButton(waiterOfferPanel.transform, "Btn_RepairCredits", uiFont,
                new Vector2(0.20f, 0.06f), new Vector2(0.80f, 0.23f),
                new Color(0.75f, 0.28f, 0.28f, 0.96f), Color.white, out btnRepairCreditsText);
            btnRepairCredits.onClick.AddListener(HandleCloseWaiterOfferClicked);

            RefreshWaiterOfferTexts();
            waiterOfferPanel.SetActive(false);
        }

        private static Text CreateOfferText(Transform parent, string name, Font font, int fontSize, FontStyle style, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var txt = go.AddComponent<Text>();
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateOfferButton(Transform parent, string name, Font font, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, Color textColor, out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            label = CreateOfferText(go.transform, "Text", font, 21, FontStyle.Bold, Vector2.zero, Vector2.one, textColor);
            return btn;
        }

        private void RefreshWaiterOfferTexts()
        {
            if (waiterOfferPanel == null) return;

            if (waiterOfferTitleText != null) waiterOfferTitleText.text = LocalizationManager2D.Get("offer.waiter_title");
            if (waiterOfferBodyText != null) waiterOfferBodyText.text = LocalizationManager2D.Get("offer.waiter_body");
            if (btnRepairAdText != null) btnRepairAdText.text = LocalizationManager2D.Get("offer.repair_ad");
            if (btnRepairCreditsText != null) btnRepairCreditsText.text = LocalizationManager2D.Get("offer.2x_modal_close");
        }

        private void ShowWaiterOfferPanel(bool show)
        {
            EnsureWaiterSideOfferPanel();
            if (waiterOfferPanel == null) return;

            if (show)
            {
                if (GameManager2D.Instance != null && GameManager2D.Instance.HasDismissedWaiterAdOfferInSession)
                {
                    waiterOfferPanel.SetActive(false);
                    return;
                }

                RefreshWaiterOfferTexts();
                waiterOfferSlideProgress = 0f;
                if (waiterOfferRect != null)
                {
                    waiterOfferRect.anchoredPosition = new Vector2(460f, -40f);
                }
                waiterOfferPanel.SetActive(true);

                // Share the same 5-minute ad offer category: hide any 2x offer and reset 2x timer to 5 minutes!
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.NotifyWaiterAdOfferShown();
                }

                if (AdMobAndFirebaseManager2D.Instance != null)
                {
                    AdMobAndFirebaseManager2D.Instance.RequestJitPreloadRewardedAd("waiter_offer_shown");
                    AdMobAndFirebaseManager2D.Instance.LogAdOfferShown(AdMobAndFirebaseManager2D.PlacementWaiterRepair);
                }
            }
            else
            {
                waiterOfferPanel.SetActive(false);
            }
        }

        private void HandleWaiterBrokeDown()
        {
            // Red emergency alert in the Kitchen
            ShowAlertBanner(
                LocalizationManager2D.Get("hud.waiter_broken_alert"),
                new Color(0.92f, 0.18f, 0.18f, 0.98f),
                Color.white,
                6.5f
            );

            // Slide in the natural Tech Support side offer panel ONLY if not dismissed in this session
            bool dismissedInSession = GameManager2D.Instance != null && GameManager2D.Instance.HasDismissedWaiterAdOfferInSession;
            if (!dismissedInSession)
            {
                ShowWaiterOfferPanel(true);
            }
            RefreshWaiterAndOrderUI();
        }

        private void HandleWaiterRepaired()
        {
            ShowWaiterOfferPanel(false);
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.NotifyWaiterAdOfferClosed(dismissedByPlayer: false);
            }
            alertBannerTimer = 0f;
            if (alertBannerPanel != null)
            {
                alertBannerPanel.transform.localScale = Vector3.one;
                alertBannerPanel.SetActive(false);
            }
            RefreshWaiterAndOrderUI();
        }

        private void HandleCloseWaiterOfferClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogAdOfferClosed(AdMobAndFirebaseManager2D.PlacementWaiterRepair);
            }

            // Hide the side offer box for the rest of this app session (no PlayerPrefs!) and start the 5-min timer for 2x offers
            ShowWaiterOfferPanel(false);
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.NotifyWaiterAdOfferClosed(dismissedByPlayer: true);
            }
        }

        private void HandleWaiterDeliveriesChanged(int remaining, int max)
        {
            RefreshWaiterAndOrderUI();
        }

        private void HandleRepairWithCreditsClicked()
        {
            if (WaiterController2D.Instance == null) return;
            int cost = WaiterController2D.Instance.RepairCost;
            if (!WaiterController2D.Instance.TryRepairWithCredits())
            {
                ShowAlertBanner(
                    LocalizationManager2D.Format("fx.need_cr", cost),
                    new Color(0.92f, 0.25f, 0.25f, 0.96f),
                    Color.white,
                    2.2f
                );
            }
        }

        private void HandleRepairWithAdClicked()
        {
            if (WaiterController2D.Instance == null) return;
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.ShowRewardedAd(
                    AdMobAndFirebaseManager2D.PlacementWaiterRepair,
                    onRewardEarned: () =>
                    {
                        if (WaiterController2D.Instance != null)
                        {
                            WaiterController2D.Instance.RepairWithAd();
                        }
                    });
            }
            else
            {
                WaiterController2D.Instance.RepairWithAd();
            }
        }

        private void HandleUpgradeCapacityAdClicked()
        {
            if (WaiterController2D.Instance == null) return;
            WaiterController2D.Instance.UpgradeCapacityWithAd();
        }

        // =====================================================================
        // PACKAGE 5: SCHEDULED 2X SIDE OFFER BOX, QUESTION MODAL & GOLD BADGE
        // =====================================================================
        private void EnsureDoubleEarningsUI()
        {
            Transform container = GetHudContainer();
            Font uiFont = creditsText != null ? creditsText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Hide any legacy Banner_DoubleEarnings that used to cover the upper kitchen
            Transform existingBanner = container.Find("Banner_DoubleEarnings");
            if (existingBanner != null)
            {
                existingBanner.gameObject.SetActive(false);
            }

            // 1. Side Offer Box ("🔥 2x Kazanmak İster misin?") that slides in from the left on the difficulty schedule
            Transform existingBtn = container.Find("Button_DoubleEarningsAd");
            if (existingBtn != null)
            {
                btnDoubleEarningsAd = existingBtn.GetComponent<Button>();
                btnDoubleEarningsRect = existingBtn.GetComponent<RectTransform>();
                btnDoubleEarningsBg = existingBtn.GetComponent<Image>();
                btnDoubleEarningsText = existingBtn.GetComponentInChildren<Text>();
            }
            else
            {
                GameObject btnGo = new GameObject("Button_DoubleEarningsAd");
                btnGo.transform.SetParent(container, false);
                btnDoubleEarningsRect = btnGo.AddComponent<RectTransform>();
                btnDoubleEarningsBg = btnGo.AddComponent<Image>();
                btnDoubleEarningsBg.color = new Color(0.95f, 0.68f, 0.14f, 0.98f);

                var outline = btnGo.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.94f, 0.45f, 0.95f);
                outline.effectDistance = new Vector2(3f, -3f);

                btnDoubleEarningsAd = btnGo.AddComponent<Button>();
                btnDoubleEarningsAd.targetGraphic = btnDoubleEarningsBg;

                btnDoubleEarningsText = CreateOfferText(btnGo.transform, "Text", uiFont, 21, FontStyle.Bold,
                    new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), new Color(0.18f, 0.10f, 0.02f, 1f));
            }

            if (btnDoubleEarningsRect != null)
            {
                // Positioned slightly above vertical center on the left so the player notices it immediately
                btnDoubleEarningsRect.anchorMin = new Vector2(0f, 0.58f);
                btnDoubleEarningsRect.anchorMax = new Vector2(0f, 0.58f);
                btnDoubleEarningsRect.pivot = new Vector2(0f, 0.5f);
                btnDoubleEarningsRect.sizeDelta = new Vector2(360f, 76f);
                btnDoubleEarningsRect.anchoredPosition = new Vector2(-420f, 0f);
            }

            if (btnDoubleEarningsAd != null)
            {
                btnDoubleEarningsAd.onClick.RemoveAllListeners();
                btnDoubleEarningsAd.onClick.AddListener(HandleDoubleEarningsSideOfferClicked);
            }

            // 2. Centered Question Modal (pauses game like Settings when player taps the side offer!)
            EnsureDoubleEarningsQuestionModal(container, uiFont);

            // 3. "2X" glowing tag right on Badge_Credits (instead of a banner covering the kitchen!)
            if (creditsText != null && creditsText.transform.parent != null)
            {
                Transform badgeTr = creditsText.transform.parent;
                Transform tagTr = badgeTr.Find("Badge_2xTag");
                if (tagTr != null)
                {
                    bannerDoubleEarningsPanel = tagTr.gameObject;
                    bannerDoubleEarningsText = tagTr.GetComponentInChildren<Text>();
                    if (tagTr is RectTransform existingTagRt)
                    {
                        existingTagRt.anchoredPosition = new Vector2(-6f, 0f);
                        existingTagRt.sizeDelta = new Vector2(66f, 42f);
                    }
                }
                else
                {
                    bannerDoubleEarningsPanel = new GameObject("Badge_2xTag");
                    bannerDoubleEarningsPanel.transform.SetParent(badgeTr, false);
                    var rect = bannerDoubleEarningsPanel.AddComponent<RectTransform>();
                    rect.anchorMin = new Vector2(1f, 0.5f);
                    rect.anchorMax = new Vector2(1f, 0.5f);
                    rect.pivot = new Vector2(1f, 0.5f);
                    rect.anchoredPosition = new Vector2(-6f, 0f);
                    rect.sizeDelta = new Vector2(66f, 42f);

                    var bg = bannerDoubleEarningsPanel.AddComponent<Image>();
                    bg.color = new Color(0.98f, 0.36f, 0.12f, 0.98f);
                    bg.raycastTarget = false;

                    bannerDoubleEarningsText = CreateOfferText(bannerDoubleEarningsPanel.transform, "Text", uiFont, 20, FontStyle.Bold,
                        Vector2.zero, Vector2.one, new Color(1f, 0.96f, 0.72f, 1f));
                    bannerDoubleEarningsText.text = "2X";
                }
            }

            RefreshDoubleEarningsUI(
                GameManager2D.Instance != null && GameManager2D.Instance.IsDoubleEarningsActive,
                GameManager2D.Instance != null ? GameManager2D.Instance.DoubleEarningsRemaining : 0f
            );
            HandleDoubleEarningsSideOfferChanged(GameManager2D.Instance != null && GameManager2D.Instance.IsDoubleEarningsSideOfferVisible);
        }

        private void EnsureDoubleEarningsQuestionModal(Transform container, Font uiFont)
        {
            Transform existingModal = container.Find("Modal_DoubleEarningsQuestion");
            if (existingModal != null)
            {
                modalDoubleEarningsQuestion = existingModal.gameObject;
                Transform card = existingModal.Find("Offer_Card");
                if (card != null)
                {
                    var tTr = card.Find("Title");
                    if (tTr != null) modal2xTitleText = tTr.GetComponent<Text>();
                    var bTr = card.Find("Body");
                    if (bTr != null) modal2xBodyText = bTr.GetComponent<Text>();
                    var wTr = card.Find("Btn_Watch2xAd");
                    if (wTr != null)
                    {
                        btnModal2xWatch = wTr.GetComponent<Button>();
                        btnModal2xWatchText = wTr.GetComponentInChildren<Text>();
                    }
                    var cTr = card.Find("Btn_Close2xModal");
                    if (cTr != null)
                    {
                        btnModal2xClose = cTr.GetComponent<Button>();
                        btnModal2xCloseText = cTr.GetComponentInChildren<Text>();
                    }
                }
            }
            else
            {
                // Full-screen dim overlay that blocks clicks behind the modal
                modalDoubleEarningsQuestion = new GameObject("Modal_DoubleEarningsQuestion");
                modalDoubleEarningsQuestion.transform.SetParent(container, false);
                var overlayRect = modalDoubleEarningsQuestion.AddComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                var overlayImg = modalDoubleEarningsQuestion.AddComponent<Image>();
                overlayImg.color = new Color(0.06f, 0.05f, 0.10f, 0.78f);

                // Centered Card
                GameObject cardGo = new GameObject("Offer_Card");
                cardGo.transform.SetParent(modalDoubleEarningsQuestion.transform, false);
                var cardRect = cardGo.AddComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(680f, 440f);

                var cardImg = cardGo.AddComponent<Image>();
                cardImg.color = new Color(0.16f, 0.14f, 0.24f, 0.98f);

                var cardOutline = cardGo.AddComponent<Outline>();
                cardOutline.effectColor = new Color(1.0f, 0.84f, 0.28f, 0.95f);
                cardOutline.effectDistance = new Vector2(4f, -4f);

                modal2xTitleText = CreateOfferText(cardGo.transform, "Title", uiFont, 28, FontStyle.Bold,
                    new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), new Color(1.0f, 0.88f, 0.32f, 1f));

                modal2xBodyText = CreateOfferText(cardGo.transform, "Body", uiFont, 22, FontStyle.Normal,
                    new Vector2(0.07f, 0.46f), new Vector2(0.93f, 0.76f), new Color(0.95f, 0.95f, 0.98f, 1f));

                btnModal2xWatch = CreateOfferButton(cardGo.transform, "Btn_Watch2xAd", uiFont,
                    new Vector2(0.07f, 0.24f), new Vector2(0.93f, 0.42f),
                    new Color(0.20f, 0.74f, 0.42f, 0.98f), Color.white, out btnModal2xWatchText);

                btnModal2xClose = CreateOfferButton(cardGo.transform, "Btn_Close2xModal", uiFont,
                    new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f),
                    new Color(0.78f, 0.30f, 0.30f, 0.96f), Color.white, out btnModal2xCloseText);
            }

            if (btnModal2xWatch != null)
            {
                btnModal2xWatch.onClick.RemoveAllListeners();
                btnModal2xWatch.onClick.AddListener(HandleConfirmWatch2xAdClicked);
            }
            if (btnModal2xClose != null)
            {
                btnModal2xClose.onClick.RemoveAllListeners();
                btnModal2xClose.onClick.AddListener(HandleDecline2xModalClicked);
            }

            RefreshDoubleEarningsModalTexts();
            modalDoubleEarningsQuestion.SetActive(false);
        }

        private void RefreshDoubleEarningsModalTexts()
        {
            int durSec = GameManager2D.Instance != null ? Mathf.RoundToInt(GameManager2D.Instance.DoubleEarningsDuration) : 90;
            if (btnDoubleEarningsText != null)
            {
                btnDoubleEarningsText.text = LocalizationManager2D.Get("offer.2x_side_btn");
            }
            if (modal2xTitleText != null)
            {
                modal2xTitleText.text = LocalizationManager2D.Get("offer.2x_modal_title");
            }
            if (modal2xBodyText != null)
            {
                modal2xBodyText.text = LocalizationManager2D.Format("offer.2x_modal_body", durSec);
            }
            if (btnModal2xWatchText != null)
            {
                btnModal2xWatchText.text = LocalizationManager2D.Format("offer.2x_modal_watch", durSec);
            }
            if (btnModal2xCloseText != null)
            {
                btnModal2xCloseText.text = LocalizationManager2D.Get("offer.2x_modal_close");
            }
        }

        private void HandleDoubleEarningsSideOfferChanged(bool showOffer)
        {
            if (btnDoubleEarningsAd == null) return;

            if (showOffer)
            {
                RefreshDoubleEarningsModalTexts();
                doubleOfferSlideProgress = 0f;
                if (btnDoubleEarningsRect != null)
                {
                    btnDoubleEarningsRect.anchoredPosition = new Vector2(-420f, 0f);
                }
                btnDoubleEarningsAd.gameObject.SetActive(true);
                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayCustomerArrive();
                }

                if (AdMobAndFirebaseManager2D.Instance != null)
                {
                    AdMobAndFirebaseManager2D.Instance.LogAdOfferShown(AdMobAndFirebaseManager2D.PlacementDoubleEarnings);
                }
            }
            else
            {
                btnDoubleEarningsAd.gameObject.SetActive(false);
            }
        }

        private void HandleDoubleEarningsSideOfferClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogAdSideBoxClicked(AdMobAndFirebaseManager2D.PlacementDoubleEarnings);
                AdMobAndFirebaseManager2D.Instance.RequestJitPreloadRewardedAd("2x_modal_opened");
            }

            if (btnDoubleEarningsAd != null)
            {
                btnDoubleEarningsAd.gameObject.SetActive(false);
            }

            RefreshDoubleEarningsModalTexts();
            if (modalDoubleEarningsQuestion != null)
            {
                modalDoubleEarningsQuestion.transform.SetAsLastSibling();
                modalDoubleEarningsQuestion.SetActive(true);
            }

            // Pause the game while the 2x question modal is open (just like Settings!)
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(true);
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        private void HandleConfirmWatch2xAdClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (modalDoubleEarningsQuestion != null)
            {
                modalDoubleEarningsQuestion.SetActive(false);
            }

            void GrantDoubleEarningsReward()
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.SetPaused(false);
                    GameManager2D.Instance.ActivateDoubleEarningsBuff();
                }
                else
                {
                    Time.timeScale = 1f;
                }

                FloatingText2D.Spawn(
                    new Vector3(0f, 1.5f, 0f),
                    LocalizationManager2D.Get("fx.2x_activated"),
                    new Color(1.0f, 0.88f, 0.22f, 1f),
                    3.4f,
                    true
                );
            }

            void HandleAdNotCompleted()
            {
                if (GameManager2D.Instance != null)
                {
                    GameManager2D.Instance.SetPaused(false);
                    GameManager2D.Instance.DismissDoubleEarningsSideOffer();
                }
                else
                {
                    Time.timeScale = 1f;
                }
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.ShowRewardedAd(
                    AdMobAndFirebaseManager2D.PlacementDoubleEarnings,
                    onRewardEarned: GrantDoubleEarningsReward,
                    onAdClosedOrFailed: HandleAdNotCompleted);
            }
            else
            {
                GrantDoubleEarningsReward();
            }
        }

        private void HandleDecline2xModalClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogAdOfferClosed(AdMobAndFirebaseManager2D.PlacementDoubleEarnings);
            }

            if (modalDoubleEarningsQuestion != null)
            {
                modalDoubleEarningsQuestion.SetActive(false);
            }

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(false);
                GameManager2D.Instance.DismissDoubleEarningsSideOffer();
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void HandleDoubleEarningsChanged(bool isActive, float remainingSeconds)
        {
            RefreshDoubleEarningsUI(isActive, remainingSeconds);
        }

        private void RefreshDoubleEarningsUI(bool isActive, float remainingSeconds)
        {
            RefreshDoubleEarningsModalTexts();

            if (bannerDoubleEarningsPanel != null)
            {
                bannerDoubleEarningsPanel.SetActive(isActive);
                if (isActive && bannerDoubleEarningsText != null)
                {
                    bannerDoubleEarningsText.text = "2X";
                }
            }

            if (creditsText != null && creditsText.transform.parent != null)
            {
                creditsText.alignment = TextAnchor.MiddleLeft;
                var txtRect = creditsText.rectTransform;
                if (txtRect != null)
                {
                    txtRect.anchorMin = Vector2.zero;
                    txtRect.anchorMax = Vector2.one;
                    txtRect.offsetMin = new Vector2(54f, 2f);
                    txtRect.offsetMax = new Vector2(isActive ? -76f : -8f, -2f);
                }

                Transform badgeTr = creditsText.transform.parent;
                var badgeImg = badgeTr.GetComponent<Image>();
                var outline = badgeTr.GetComponent<Outline>();
                if (isActive)
                {
                    if (outline == null) outline = badgeTr.gameObject.AddComponent<Outline>();
                    outline.enabled = true;
                    outline.effectColor = new Color(1f, 0.94f, 0.38f, 1f);
                    outline.effectDistance = new Vector2(3f, -3f);
                    creditsText.color = new Color(0.18f, 0.10f, 0.02f, 1f);
                }
                else
                {
                    if (outline != null) outline.enabled = false;
                    if (badgeImg != null) badgeImg.color = new Color(1f, 0.88f, 0.58f, 0.94f);
                    if (goldCoinIconImage != null) goldCoinIconImage.transform.localScale = Vector3.one;
                    creditsText.color = new Color(0.22f, 0.18f, 0.24f, 1f);
                }
            }
        }

        // =====================================================================
        // WAITER HIRE, CAPACITY UPGRADE & CUSTOMER NOTIFICATIONS
        // =====================================================================
        private void HandleAnyTableUnlocked(int tableIndex)
        {
            UpdateKitchenCustomerMonitorBars();
        }

        private void HandleWaiterHiredStateChanged(bool hired)
        {
            RefreshWaiterAndOrderUI();
            if (hired)
            {
                int waiting = CountWaitingCustomers();
                ShowAlertBanner(
                    LocalizationManager2D.Format("hud.waiter_hired_banner", waiting),
                    new Color(0.56f, 0.78f, 0.66f, 0.96f),
                    new Color(0.12f, 0.22f, 0.16f, 1f),
                    3.2f
                );
            }
        }

        private void HandleServiceCountsChanged(int ready, int served)
        {
            if (!IsWaiterHired)
            {
                RefreshWaiterAndOrderUI();
            }
        }

        private void HandleHireWaiterClicked()
        {
            if (WaiterController2D.Instance == null) return;
            if (WaiterController2D.Instance.IsHired) return;

            int cost = WaiterController2D.Instance.HireCost;
            if (!WaiterController2D.Instance.TryHireWaiter())
            {
                ShowAlertBanner(
                    LocalizationManager2D.Format("hud.need_cr_waiter", cost),
                    new Color(0.94f, 0.65f, 0.65f, 0.96f),
                    new Color(0.30f, 0.12f, 0.12f, 1f),
                    2.0f
                );
            }
        }

        private void HandleRoomChanged(RoomView room)
        {
            RefreshWaiterAndOrderUI();
            UpdateKitchenCustomerMonitorBars();
        }

        public void RefreshWaiterAndOrderUI()
        {
            bool hired = IsWaiterHired;
            bool showInServiceRoom = RoomNavigationManager2D.Instance != null &&
                                     RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea;

            if (hireWaiterButton != null)
            {
                // Once the waiter is hired, hide the bottom hire/upgrade button completely!
                // The waiter only offers an ad when it breaks down, or is repaired by tapping the waiter in the Service Room.
                bool showButton = showInServiceRoom && !hired;
                hireWaiterButton.gameObject.SetActive(showButton);

                if (showButton)
                {
                    int cost = WaiterController2D.Instance != null ? WaiterController2D.Instance.HireCost : 300;
                    int credits = GameManager2D.Instance != null ? GameManager2D.Instance.TotalCredits : 0;
                    bool canAfford = credits >= cost;

                    if (hireWaiterButtonText != null)
                    {
                        hireWaiterButtonText.text = canAfford
                            ? LocalizationManager2D.Format("hud.hire_waiter_buy", cost)
                            : LocalizationManager2D.Format("hud.hire_waiter", cost);
                        hireWaiterButtonText.color = canAfford
                            ? new Color(0.12f, 0.24f, 0.16f, 1f)
                            : new Color(0.90f, 0.88f, 0.95f, 0.95f);
                    }

                    if (hireWaiterButtonBg != null)
                    {
                        hireWaiterButtonBg.color = canAfford
                            ? new Color(0.56f, 0.78f, 0.66f, 0.95f)
                            : new Color(0.26f, 0.24f, 0.34f, 0.92f);
                    }
                }
            }

            if (customerStatusBadge != null)
            {
                customerStatusBadge.SetActive(false);
            }

            if (hired)
            {
                RefreshCustomerStatusBadge();
            }
        }

        public void RefreshCustomerStatusBadge()
        {
            if (customerStatusBadge != null)
            {
                customerStatusBadge.SetActive(false);
            }

            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
                Array.Sort(cachedCustomers, (a, b) => a.TableIndex.CompareTo(b.TableIndex));
            }

            int waitingCount = 0;
            int furiousCount = 0;

            for (int i = 0; i < cachedCustomers.Length; i++)
            {
                var c = cachedCustomers[i];
                if (c != null && c.gameObject.activeInHierarchy && c.IsWaitingForFood)
                {
                    waitingCount++;
                    if (c.Mood == CustomerMood.Furious) furiousCount++;
                }
            }

            hasFuriousCustomer = furiousCount > 0;
            UpdateKitchenCustomerMonitorBars();
        }

        private void HandleCustomerArrived(Customer2D customer)
        {
            RefreshCustomerStatusBadge();
            if (!IsWaiterHired)
            {
                ShowAlertBanner(
                    LocalizationManager2D.Get("hud.new_customer"),
                    new Color(0.60f, 0.78f, 0.88f, 0.96f),
                    new Color(0.12f, 0.20f, 0.28f, 1f),
                    2.4f
                );
            }
        }

        private void HandleCustomerOrderTaken(Customer2D customer)
        {
            RefreshCustomerStatusBadge();
            if (customer == null) return;

            string dishName = LocalizationManager2D.GetDishFullName(customer.DesiredDish);

            string msg = IsWaiterHired
                ? LocalizationManager2D.Format("hud.waiter_table_ordered", customer.TableIndex, dishName)
                : LocalizationManager2D.Format("hud.order_taken", dishName);

            ShowAlertBanner(
                msg,
                new Color(0.58f, 0.86f, 0.68f, 0.96f),
                new Color(0.10f, 0.24f, 0.14f, 1f),
                2.6f
            );
        }

        private void HandleCustomerFurious(Customer2D customer)
        {
            RefreshCustomerStatusBadge();
            if (!IsWaiterHired) return;

            int waiting = CountWaitingCustomers();
            ShowAlertBanner(
                LocalizationManager2D.Format("hud.waiter_hurry", waiting),
                new Color(0.96f, 0.76f, 0.56f, 0.96f),
                new Color(0.28f, 0.16f, 0.08f, 1f),
                2.6f
            );
        }

        private void HandleCustomerLeftAngry(Customer2D customer, int penaltyCredits)
        {
            RefreshCustomerStatusBadge();
            ShowAlertBanner(
                LocalizationManager2D.Format("hud.customer_left_banner", penaltyCredits),
                new Color(0.95f, 0.60f, 0.60f, 0.96f),
                new Color(0.32f, 0.10f, 0.10f, 1f),
                3.2f
            );
        }

        private int CountWaitingCustomers()
        {
            if (cachedCustomers == null) return 0;
            int count = 0;
            for (int i = 0; i < cachedCustomers.Length; i++)
            {
                if (cachedCustomers[i] != null && cachedCustomers[i].IsWaitingForFood)
                {
                    count++;
                }
            }
            return count;
        }

        public void ShowAlertBanner(string message, Color bgColor, Color textColor, float duration = 2.6f)
        {
            if (alertBannerPanel == null || alertBannerText == null) return;

            alertBannerText.text = message;
            alertBannerText.color = textColor;

            if (alertBannerBg != null)
            {
                alertBannerBg.color = bgColor;
            }

            alertBannerPanel.transform.localScale = Vector3.one;
            alertBannerPanel.SetActive(true);
            alertBannerTimer = duration;
        }

        private void HandleCreditsChanged(int totalCredits, int delta)
        {
            if (creditsText != null)
            {
                creditsText.text = totalCredits.ToString();
                if (delta != 0)
                {
                    creditsText.transform.localScale = Vector3.one * (delta > 0 ? popScaleMultiplier : 1.15f);
                    isCreditsPopping = true;
                }
                else
                {
                    creditsText.transform.localScale = Vector3.one;
                }
            }

            RefreshWaiterAndOrderUI();
        }

        private void HandleDayTimerChanged(int day, float secondsRemaining)
        {
            if (GameManager2D.Instance != null && !GameManager2D.Instance.IsChallengeMode)
            {
                if (dayTimerText != null && dayTimerText.transform.parent != null)
                {
                    dayTimerText.transform.parent.gameObject.SetActive(false);
                }
                return;
            }

            if (dayTimerText != null)
            {
                if (dayTimerText.transform.parent != null && !dayTimerText.transform.parent.gameObject.activeSelf)
                {
                    dayTimerText.transform.parent.gameObject.SetActive(true);
                }
                int totalSecs = Mathf.CeilToInt(secondsRemaining);
                int mins = totalSecs / 60;
                int secs = totalSecs % 60;
                dayTimerText.text = LocalizationManager2D.Format("hud.day_timer", day, mins, secs);

                dayTimerText.color = (secondsRemaining <= 15f)
                    ? new Color(0.85f, 0.25f, 0.25f, 1f)
                    : new Color(0.20f, 0.18f, 0.22f, 1f);
            }
        }

        private void HandleDayCompleted(int day, int orders, int baseCredits, int tips, int totalCredits)
        {
            if (alertBannerPanel != null)
            {
                alertBannerPanel.SetActive(false);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(HandleSettingsButtonClicked);
            }

            if (daySummaryPanel != null)
            {
                daySummaryPanel.SetActive(true);
            }

            if (summaryTitleText != null)
            {
                summaryTitleText.text = LocalizationManager2D.Format("hud.day_complete", day);
            }

            if (summaryDetailsText != null)
            {
                int supplyCost = GameManager2D.Instance != null ? GameManager2D.Instance.DaySupplyCost : 0;
                int lostCustomers = GameManager2D.Instance != null ? GameManager2D.Instance.DayCustomersLost : 0;
                int penaltyCost = GameManager2D.Instance != null ? GameManager2D.Instance.DayPenaltyCost : 0;
                int shiftTotal = baseCredits + tips - supplyCost - penaltyCost;

                summaryDetailsText.text = LocalizationManager2D.Format(
                    "hud.day_details",
                    orders,
                    lostCustomers,
                    baseCredits,
                    tips,
                    supplyCost,
                    penaltyCost,
                    (shiftTotal >= 0 ? "+" : "") + shiftTotal,
                    totalCredits
                );
            }
        }

        private void HandleDayStarted(int newDay)
        {
            if (daySummaryPanel != null)
            {
                daySummaryPanel.SetActive(false);
            }
            RefreshWaiterAndOrderUI();
        }

        private void HandleSettingsButtonClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            if (inGameSettingsModal != null)
            {
                inGameSettingsModal.Toggle();
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            if (GameManager2D.Instance != null)
            {
                HandleCreditsChanged(GameManager2D.Instance.TotalCredits, 0);
                RefreshDoubleEarningsUI(GameManager2D.Instance.IsDoubleEarningsActive, GameManager2D.Instance.DoubleEarningsRemaining);
            }
            RefreshWaiterOfferTexts();
            RefreshWaiterAndOrderUI();
            RefreshCustomerStatusBadge();
            UpdateKitchenCustomerMonitorBars();
            RefreshQuestsUI();
        }

        // =====================================================================
        // QUESTS & ACHIEVEMENTS TOP BUTTON, NOTIFICATION BANNER & MODAL
        // =====================================================================
        private void EnsureQuestsUI()
        {
            Transform container = GetHudContainer();
            Font uiFont = creditsText != null ? creditsText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Transform existingBtn = container.Find("Button_Quests");
            if (existingBtn != null)
            {
                btnQuests = existingBtn.GetComponent<Button>();
                btnQuestsBg = existingBtn.GetComponent<Image>();
                btnQuestsOutline = existingBtn.GetComponent<Outline>();
                btnQuestsText = existingBtn.GetComponentInChildren<Text>();
            }
            else
            {
                GameObject btnGo = new GameObject("Button_Quests");
                btnGo.transform.SetParent(container, false);

                btnQuestsBg = btnGo.AddComponent<Image>();
                btnQuestsBg.color = new Color(0.16f, 0.14f, 0.28f, 0.95f);

                btnQuestsOutline = btnGo.AddComponent<Outline>();
                btnQuestsOutline.effectColor = new Color(1.0f, 0.82f, 0.26f, 0.92f);
                btnQuestsOutline.effectDistance = new Vector2(2.5f, -2.5f);

                btnQuests = btnGo.AddComponent<Button>();
                btnQuests.targetGraphic = btnQuestsBg;

                btnQuestsText = CreateOfferText(
                    btnGo.transform,
                    "Text",
                    uiFont,
                    20,
                    FontStyle.Bold,
                    new Vector2(0.04f, 0.06f),
                    new Vector2(0.96f, 0.94f),
                    new Color(1.0f, 0.92f, 0.62f, 1f)
                );
                EnableBestFit(btnQuestsText, 13, 20);
            }

            ApplyTopBarPortraitLayout(container);

            if (btnQuests != null)
            {
                btnQuests.onClick.RemoveAllListeners();
                btnQuests.onClick.AddListener(HandleQuestsButtonClicked);
            }

            EnsureQuestsModal(container, uiFont);
            RefreshQuestsUI();
        }

        private void ApplyTopBarPortraitLayout(Transform container)
        {
            // Keep all 4 top-bar HUD elements strictly disjoint in portrait mode (1080px reference width)
            if (creditsText != null)
            {
                EnableBestFit(creditsText, 13, 27);
                if (creditsText.transform.parent is RectTransform creditsBadgeRect)
                {
                    SetTopBarSlot(creditsBadgeRect, 0.015f, 0.285f);
                }
            }

            if (btnQuests != null)
            {
                SetTopBarSlot(btnQuests.GetComponent<RectTransform>(), 0.298f, 0.568f);
                EnsureTopQuestsRankBadge();
                EnableBestFit(btnQuestsText, 11, 19);
            }

            if (settingsButton != null)
            {
                SetTopBarSlot(settingsButton.GetComponent<RectTransform>(), 0.580f, 0.665f);
            }

            if (container != null)
            {
                Transform roomNavTr = container.Find("Button_RoomNav");
                if (roomNavTr != null)
                {
                    SetTopBarSlot(roomNavTr.GetComponent<RectTransform>(), 0.678f, 0.985f);
                    EnableBestFit(roomNavTr.GetComponentInChildren<Text>(true), 12, 22);
                }
            }

            // Raise the Hire Waiter button in the Service Room well above the bottom AdMob Banner safe zone!
            if (hireWaiterButton != null && hireWaiterButton.TryGetComponent<RectTransform>(out var hireRt))
            {
                hireRt.anchorMin = new Vector2(0.5f, 0f);
                hireRt.anchorMax = new Vector2(0.5f, 0f);
                hireRt.pivot = new Vector2(0.5f, 0f);
                hireRt.anchoredPosition = new Vector2(0f, 255f);
            }
        }

        private void EnsureTopQuestsRankBadge()
        {
            if (btnQuests == null) return;
            Transform existing = btnQuests.transform.Find("Icon_TopRankBadge");
            if (existing != null)
            {
                topRankBadgeImage = existing.GetComponent<Image>();
            }
            else
            {
                var badgeGo = new GameObject("Icon_TopRankBadge");
                badgeGo.transform.SetParent(btnQuests.transform, false);
                var rt = badgeGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(7f, 0f);
                rt.sizeDelta = new Vector2(40f, 40f);

                topRankBadgeImage = badgeGo.AddComponent<Image>();
                topRankBadgeImage.preserveAspect = true;
                topRankBadgeImage.raycastTarget = false;
            }

            if (btnQuestsText != null && btnQuestsText.rectTransform != null)
            {
                btnQuestsText.rectTransform.anchorMin = Vector2.zero;
                btnQuestsText.rectTransform.anchorMax = Vector2.one;
                btnQuestsText.rectTransform.offsetMin = new Vector2(50f, 4f);
                btnQuestsText.rectTransform.offsetMax = new Vector2(-6f, -4f);
            }
        }

        private static void SetTopBarSlot(RectTransform rt, float xMin, float xMax)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(xMin, 1f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -80f);
            rt.offsetMax = new Vector2(0f, -12f);
        }

        private void EnsureQuestsModal(Transform container, Font uiFont)
        {
            Transform existingModal = container.Find("Modal_Quests");
            if (existingModal != null)
            {
                modalQuests = existingModal.gameObject;
                Transform existingCard = existingModal.Find("Quests_Card");
                if (existingCard != null)
                {
                    if (existingCard is RectTransform existingCardRect)
                    {
                        ConfigureQuestsCardRect(existingCardRect);
                    }

                    modalQuestsTitleText = existingCard.Find("Title")?.GetComponent<Text>();
                    modalQuestsSubtitleText = existingCard.Find("Subtitle")?.GetComponent<Text>();
                    Transform closeTr = existingCard.Find("Btn_CloseQuests");
                    if (closeTr != null)
                    {
                        btnCloseQuests = closeTr.GetComponent<Button>();
                        btnCloseQuestsText = closeTr.GetComponentInChildren<Text>();
                        if (closeTr is RectTransform closeRt)
                        {
                            closeRt.anchorMin = new Vector2(0.595f, 0.025f);
                            closeRt.anchorMax = new Vector2(0.965f, 0.095f);
                            closeRt.offsetMin = Vector2.zero;
                            closeRt.offsetMax = Vector2.zero;
                        }
                    }

                    Transform openLbTr = existingCard.Find("Btn_OpenLeaderboard");
                    if (openLbTr != null)
                    {
                        btnOpenLeaderboard = openLbTr.GetComponent<Button>();
                        btnOpenLeaderboardBg = openLbTr.GetComponent<Image>();
                        btnOpenLeaderboardText = openLbTr.GetComponentInChildren<Text>();
                        if (openLbTr is RectTransform lbRt)
                        {
                            lbRt.anchorMin = new Vector2(0.035f, 0.025f);
                            lbRt.anchorMax = new Vector2(0.575f, 0.095f);
                            lbRt.offsetMin = Vector2.zero;
                            lbRt.offsetMax = Vector2.zero;
                        }
                    }
                    else
                    {
                        btnOpenLeaderboard = CreateOfferButton(
                            existingCard,
                            "Btn_OpenLeaderboard",
                            uiFont,
                            new Vector2(0.035f, 0.025f),
                            new Vector2(0.575f, 0.095f),
                            new Color(0.16f, 0.44f, 0.32f, 0.98f),
                            Color.white,
                            out btnOpenLeaderboardText
                        );
                        btnOpenLeaderboardBg = btnOpenLeaderboard != null ? btnOpenLeaderboard.GetComponent<Image>() : null;
                        EnableBestFit(btnOpenLeaderboardText, 12, 21);
                    }

                    Transform gpgsConnectTr = existingCard.Find("Btn_GpgsConnect");
                    if (gpgsConnectTr != null)
                    {
                        btnGpgsConnect = gpgsConnectTr.GetComponent<Button>();
                        btnGpgsConnectBg = gpgsConnectTr.GetComponent<Image>();
                        btnGpgsConnectText = gpgsConnectTr.GetComponentInChildren<Text>();
                        if (gpgsConnectTr is RectTransform gcRt)
                        {
                            gcRt.anchorMin = new Vector2(0.035f, 0.108f);
                            gcRt.anchorMax = new Vector2(0.49f, 0.178f);
                            gcRt.offsetMin = Vector2.zero;
                            gcRt.offsetMax = Vector2.zero;
                        }
                    }

                    Transform gpgsAchTr = existingCard.Find("Btn_GpgsAchievements");
                    if (gpgsAchTr != null)
                    {
                        btnGpgsAchievements = gpgsAchTr.GetComponent<Button>();
                        btnGpgsAchievementsText = gpgsAchTr.GetComponentInChildren<Text>();
                        if (gpgsAchTr is RectTransform gaRt)
                        {
                            gaRt.anchorMin = new Vector2(0.51f, 0.108f);
                            gaRt.anchorMax = new Vector2(0.965f, 0.178f);
                            gaRt.offsetMin = Vector2.zero;
                            gaRt.offsetMax = Vector2.zero;
                        }
                    }

                    Transform rankBtnTr = existingCard.Find("Btn_ApproveRankUp");
                    if (rankBtnTr != null)
                    {
                        btnApproveRankUp = rankBtnTr.GetComponent<Button>();
                        btnApproveRankUpBg = rankBtnTr.GetComponent<Image>();
                        btnApproveRankUpText = rankBtnTr.GetComponentInChildren<Text>();
                        if (rankBtnTr is RectTransform rkRt)
                        {
                            rkRt.anchorMin = new Vector2(0.635f, 0.785f);
                            rkRt.anchorMax = new Vector2(0.965f, 0.865f);
                            rkRt.offsetMin = Vector2.zero;
                            rkRt.offsetMax = Vector2.zero;
                        }
                    }
                    else
                    {
                        btnApproveRankUp = CreateOfferButton(
                            existingCard,
                            "Btn_ApproveRankUp",
                            uiFont,
                            new Vector2(0.635f, 0.785f),
                            new Vector2(0.965f, 0.865f),
                            new Color(0.20f, 0.56f, 0.86f, 0.98f),
                            Color.white,
                            out btnApproveRankUpText
                        );
                        btnApproveRankUpBg = btnApproveRankUp != null ? btnApproveRankUp.GetComponent<Image>() : null;
                        EnableBestFit(btnApproveRankUpText, 11, 19);
                    }

                    EnsureModalRankEmblemAndXpBar(existingCard, uiFont);

                    if (modalQuestsTitleText != null && modalQuestsTitleText.rectTransform != null)
                    {
                        modalQuestsTitleText.rectTransform.anchorMin = new Vector2(0.04f, 0.922f);
                        modalQuestsTitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.976f);
                        modalQuestsTitleText.rectTransform.offsetMin = Vector2.zero;
                        modalQuestsTitleText.rectTransform.offsetMax = Vector2.zero;
                    }
                    if (modalQuestsSubtitleText != null && modalQuestsSubtitleText.rectTransform != null)
                    {
                        modalQuestsSubtitleText.rectTransform.anchorMin = new Vector2(0.04f, 0.875f);
                        modalQuestsSubtitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.918f);
                        modalQuestsSubtitleText.rectTransform.offsetMin = Vector2.zero;
                        modalQuestsSubtitleText.rectTransform.offsetMax = Vector2.zero;
                    }

                    // Hide legacy 4-track cards if present in scene
                    for (int oldIdx = 0; oldIdx < 6; oldIdx++)
                    {
                        Transform oldCard = existingCard.Find("Card_Quest_" + oldIdx);
                        if (oldCard != null) oldCard.gameObject.SetActive(false);
                    }

                    // Bind or create all 12 individual quest cards so ALL quests are visible simultaneously
                    for (int i = 0; i < QuestManager2D.TotalTierCount; i++)
                    {
                        Transform cardTr = existingCard.Find("Card_AllQuest_" + i);
                        if (cardTr != null)
                        {
                            LayoutQuestCardRect(cardTr.GetComponent<RectTransform>(), i);
                            questCards[i] = BindQuestCard(cardTr);
                        }
                        else
                        {
                            questCards[i] = CreateQuestCard(existingCard, i, uiFont);
                        }
                    }
                }
            }
            else
            {
                modalQuests = new GameObject("Modal_Quests");
                modalQuests.transform.SetParent(container, false);
                var overlayRect = modalQuests.AddComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                var overlayImg = modalQuests.AddComponent<Image>();
                overlayImg.color = new Color(0.05f, 0.05f, 0.10f, 0.80f);

                GameObject cardGo = new GameObject("Quests_Card");
                cardGo.transform.SetParent(modalQuests.transform, false);
                var cardRect = cardGo.AddComponent<RectTransform>();
                ConfigureQuestsCardRect(cardRect);

                var cardImg = cardGo.AddComponent<Image>();
                cardImg.color = new Color(0.12f, 0.13f, 0.22f, 0.98f);

                var cardOutline = cardGo.AddComponent<Outline>();
                cardOutline.effectColor = new Color(1.0f, 0.84f, 0.28f, 0.95f);
                cardOutline.effectDistance = new Vector2(4f, -4f);

                modalQuestsTitleText = CreateOfferText(
                    cardGo.transform,
                    "Title",
                    uiFont,
                    28,
                    FontStyle.Bold,
                    new Vector2(0.04f, 0.922f),
                    new Vector2(0.96f, 0.976f),
                    new Color(1.0f, 0.88f, 0.30f, 1f)
                );
                EnableBestFit(modalQuestsTitleText, 18, 28);

                modalQuestsSubtitleText = CreateOfferText(
                    cardGo.transform,
                    "Subtitle",
                    uiFont,
                    19,
                    FontStyle.Normal,
                    new Vector2(0.04f, 0.875f),
                    new Vector2(0.96f, 0.918f),
                    new Color(0.86f, 0.90f, 0.98f, 0.95f)
                );
                EnableBestFit(modalQuestsSubtitleText, 12, 19);

                EnsureModalRankEmblemAndXpBar(cardGo.transform, uiFont);

                btnApproveRankUp = CreateOfferButton(
                    cardGo.transform,
                    "Btn_ApproveRankUp",
                    uiFont,
                    new Vector2(0.635f, 0.785f),
                    new Vector2(0.965f, 0.865f),
                    new Color(0.20f, 0.56f, 0.86f, 0.98f),
                    Color.white,
                    out btnApproveRankUpText
                );
                btnApproveRankUpBg = btnApproveRankUp != null ? btnApproveRankUp.GetComponent<Image>() : null;
                EnableBestFit(btnApproveRankUpText, 11, 19);

                for (int i = 0; i < QuestManager2D.TotalTierCount; i++)
                {
                    questCards[i] = CreateQuestCard(cardGo.transform, i, uiFont);
                }

                btnGpgsConnect = CreateOfferButton(
                    cardGo.transform,
                    "Btn_GpgsConnect",
                    uiFont,
                    new Vector2(0.035f, 0.108f),
                    new Vector2(0.49f, 0.178f),
                    new Color(0.13f, 0.48f, 0.28f, 0.98f),
                    Color.white,
                    out btnGpgsConnectText
                );
                btnGpgsConnectBg = btnGpgsConnect != null ? btnGpgsConnect.GetComponent<Image>() : null;
                EnableBestFit(btnGpgsConnectText, 12, 20);

                btnGpgsAchievements = CreateOfferButton(
                    cardGo.transform,
                    "Btn_GpgsAchievements",
                    uiFont,
                    new Vector2(0.51f, 0.108f),
                    new Vector2(0.965f, 0.178f),
                    new Color(0.18f, 0.36f, 0.66f, 0.98f),
                    Color.white,
                    out btnGpgsAchievementsText
                );
                EnableBestFit(btnGpgsAchievementsText, 12, 20);

                btnOpenLeaderboard = CreateOfferButton(
                    cardGo.transform,
                    "Btn_OpenLeaderboard",
                    uiFont,
                    new Vector2(0.035f, 0.025f),
                    new Vector2(0.575f, 0.095f),
                    new Color(0.16f, 0.44f, 0.32f, 0.98f),
                    Color.white,
                    out btnOpenLeaderboardText
                );
                btnOpenLeaderboardBg = btnOpenLeaderboard != null ? btnOpenLeaderboard.GetComponent<Image>() : null;
                EnableBestFit(btnOpenLeaderboardText, 12, 21);

                btnCloseQuests = CreateOfferButton(
                    cardGo.transform,
                    "Btn_CloseQuests",
                    uiFont,
                    new Vector2(0.595f, 0.025f),
                    new Vector2(0.965f, 0.095f),
                    new Color(0.78f, 0.28f, 0.30f, 0.98f),
                    Color.white,
                    out btnCloseQuestsText
                );
                EnableBestFit(btnCloseQuestsText, 14, 23);
            }

            // Hide legacy fake Modal_Leaderboard if present in scene
            Transform oldFakeLb = container.Find("Modal_Leaderboard");
            if (oldFakeLb != null)
            {
                oldFakeLb.gameObject.SetActive(false);
            }

            if (btnGpgsConnect != null)
            {
                btnGpgsConnect.onClick.RemoveAllListeners();
                btnGpgsConnect.onClick.AddListener(HandleGpgsConnectClicked);
            }

            if (btnApproveRankUp != null)
            {
                btnApproveRankUp.onClick.RemoveAllListeners();
                btnApproveRankUp.onClick.AddListener(HandleApproveRankUpClicked);
            }

            if (btnGpgsAchievements != null)
            {
                btnGpgsAchievements.onClick.RemoveAllListeners();
                btnGpgsAchievements.onClick.AddListener(HandleRateUsClicked);
            }

            if (btnOpenLeaderboard != null)
            {
                btnOpenLeaderboard.onClick.RemoveAllListeners();
                btnOpenLeaderboard.onClick.AddListener(HandleOpenLeaderboardClicked);
            }

            if (btnCloseQuests != null)
            {
                btnCloseQuests.onClick.RemoveAllListeners();
                btnCloseQuests.onClick.AddListener(HandleCloseQuestsModalClicked);
            }

            modalQuests.SetActive(false);
        }

        private void EnsureModalRankEmblemAndXpBar(Transform cardParent, Font uiFont)
        {
            if (cardParent == null) return;

            Transform existingEmblem = cardParent.Find("Icon_ModalRankBadge");
            if (existingEmblem != null)
            {
                modalRankBadgeImage = existingEmblem.GetComponent<Image>();
                if (existingEmblem is RectTransform embRt)
                {
                    embRt.anchorMin = new Vector2(0.032f, 0.780f);
                    embRt.anchorMax = new Vector2(0.145f, 0.870f);
                    embRt.offsetMin = Vector2.zero;
                    embRt.offsetMax = Vector2.zero;
                }
            }
            else
            {
                var emblemGo = new GameObject("Icon_ModalRankBadge");
                emblemGo.transform.SetParent(cardParent, false);
                var embRt = emblemGo.AddComponent<RectTransform>();
                embRt.anchorMin = new Vector2(0.032f, 0.780f);
                embRt.anchorMax = new Vector2(0.145f, 0.870f);
                embRt.offsetMin = Vector2.zero;
                embRt.offsetMax = Vector2.zero;

                modalRankBadgeImage = emblemGo.AddComponent<Image>();
                modalRankBadgeImage.preserveAspect = true;
                modalRankBadgeImage.raycastTarget = false;
            }

            Transform existingXpBar = cardParent.Find("Modal_XpProgressBar");
            if (existingXpBar != null)
            {
                if (existingXpBar is RectTransform xpRt)
                {
                    xpRt.anchorMin = new Vector2(0.158f, 0.788f);
                    xpRt.anchorMax = new Vector2(0.620f, 0.862f);
                    xpRt.offsetMin = Vector2.zero;
                    xpRt.offsetMax = Vector2.zero;
                }
                modalXpBarFillRect = existingXpBar.Find("Fill")?.GetComponent<RectTransform>();
                modalXpBarFillImage = existingXpBar.Find("Fill")?.GetComponent<Image>();
                modalXpBarText = existingXpBar.Find("XpText")?.GetComponent<Text>();
            }
            else
            {
                var xpBgGo = new GameObject("Modal_XpProgressBar");
                xpBgGo.transform.SetParent(cardParent, false);
                var xpBgRt = xpBgGo.AddComponent<RectTransform>();
                xpBgRt.anchorMin = new Vector2(0.158f, 0.788f);
                xpBgRt.anchorMax = new Vector2(0.620f, 0.862f);
                xpBgRt.offsetMin = Vector2.zero;
                xpBgRt.offsetMax = Vector2.zero;

                var xpBgImg = xpBgGo.AddComponent<Image>();
                xpBgImg.color = new Color(0.07f, 0.08f, 0.15f, 0.98f);
                xpBgImg.raycastTarget = false;

                var xpOutline = xpBgGo.AddComponent<Outline>();
                xpOutline.effectColor = new Color(0.38f, 0.78f, 1.0f, 0.80f);
                xpOutline.effectDistance = new Vector2(2f, -2f);

                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(xpBgGo.transform, false);
                modalXpBarFillRect = fillGo.AddComponent<RectTransform>();
                modalXpBarFillRect.anchorMin = Vector2.zero;
                modalXpBarFillRect.anchorMax = new Vector2(0f, 1f);
                modalXpBarFillRect.offsetMin = new Vector2(3f, 3f);
                modalXpBarFillRect.offsetMax = new Vector2(-3f, -3f);

                modalXpBarFillImage = fillGo.AddComponent<Image>();
                modalXpBarFillImage.color = new Color(0.24f, 0.82f, 1.0f, 0.96f);
                modalXpBarFillImage.raycastTarget = false;

                modalXpBarText = CreateOfferText(
                    xpBgGo.transform,
                    "XpText",
                    uiFont,
                    18,
                    FontStyle.Bold,
                    Vector2.zero,
                    Vector2.one,
                    Color.white
                );
                EnableBestFit(modalXpBarText, 11, 18);
            }
        }

        private static void ConfigureQuestsCardRect(RectTransform cardRect)
        {
            if (cardRect == null) return;
            cardRect.anchorMin = new Vector2(0.025f, 0.04f);
            cardRect.anchorMax = new Vector2(0.975f, 0.96f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
        }

        private static void LayoutQuestCardRect(RectTransform rect, int index)
        {
            if (rect == null) return;
            int col = index % 2;
            int row = index / 2; // 0..5 (2 columns x 6 rows = ALL 12 quests visible simultaneously!)

            float xMin = col == 0 ? 0.030f : 0.506f;
            float xMax = col == 0 ? 0.494f : 0.970f;

            float yMax = 0.770f - row * 0.097f;
            float yMin = yMax - 0.089f;

            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static QuestCardUI CreateQuestCard(Transform parent, int index, Font uiFont)
        {
            GameObject go = new GameObject("Card_AllQuest_" + index);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            LayoutQuestCardRect(rect, index);

            var bgImg = go.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.20f, 0.32f, 0.96f);

            var cardBtn = go.AddComponent<Button>();
            cardBtn.targetGraphic = bgImg;
            int capturedIndex = index;
            cardBtn.onClick.AddListener(() => HandleClaimQuestCardClicked(capturedIndex));

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.52f, 0.78f, 0.65f);
            outline.effectDistance = new Vector2(2f, -2f);

            Text descTxt = CreateOfferText(
                go.transform,
                "Desc",
                uiFont,
                18,
                FontStyle.Bold,
                new Vector2(0.035f, 0.48f),
                new Vector2(0.965f, 0.94f),
                Color.white
            );
            descTxt.alignment = TextAnchor.MiddleLeft;
            EnableBestFit(descTxt, 11, 18);

            // Progress bar background
            GameObject barBg = new GameObject("ProgressBarBg");
            barBg.transform.SetParent(go.transform, false);
            var barBgRect = barBg.AddComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.035f, 0.08f);
            barBgRect.anchorMax = new Vector2(0.675f, 0.43f);
            barBgRect.offsetMin = Vector2.zero;
            barBgRect.offsetMax = Vector2.zero;
            var barBgImg = barBg.AddComponent<Image>();
            barBgImg.color = new Color(0.09f, 0.10f, 0.16f, 0.95f);
            barBgImg.raycastTarget = false;

            // Progress bar fill
            GameObject barFill = new GameObject("Fill");
            barFill.transform.SetParent(barBg.transform, false);
            var barFillRect = barFill.AddComponent<RectTransform>();
            barFillRect.anchorMin = Vector2.zero;
            barFillRect.anchorMax = new Vector2(0f, 1f);
            barFillRect.offsetMin = new Vector2(2f, 2f);
            barFillRect.offsetMax = new Vector2(-2f, -2f);
            var barFillImg = barFill.AddComponent<Image>();
            barFillImg.color = new Color(0.28f, 0.85f, 0.48f, 0.96f);
            barFillImg.raycastTarget = false;

            Text progTxt = CreateOfferText(
                barBg.transform,
                "ProgressText",
                uiFont,
                16,
                FontStyle.Bold,
                Vector2.zero,
                Vector2.one,
                Color.white
            );
            EnableBestFit(progTxt, 10, 16);

            // Reward badge pill on bottom-right (clickable when claimable)
            GameObject rewardGo = new GameObject("RewardBadge");
            rewardGo.transform.SetParent(go.transform, false);
            var rewardRect = rewardGo.AddComponent<RectTransform>();
            rewardRect.anchorMin = new Vector2(0.695f, 0.08f);
            rewardRect.anchorMax = new Vector2(0.965f, 0.44f);
            rewardRect.offsetMin = Vector2.zero;
            rewardRect.offsetMax = Vector2.zero;
            var rewardBg = rewardGo.AddComponent<Image>();
            rewardBg.color = new Color(0.96f, 0.72f, 0.16f, 0.98f);
            rewardBg.raycastTarget = true;
            var rewardBtn = rewardGo.AddComponent<Button>();
            rewardBtn.targetGraphic = rewardBg;
            rewardBtn.onClick.AddListener(() => HandleClaimQuestCardClicked(capturedIndex));

            Text rewardTxt = CreateOfferText(
                rewardGo.transform,
                "Text",
                uiFont,
                16,
                FontStyle.Bold,
                Vector2.zero,
                Vector2.one,
                new Color(0.18f, 0.11f, 0.02f, 1f)
            );
            EnableBestFit(rewardTxt, 10, 16);

            return new QuestCardUI
            {
                bgImage = bgImg,
                cardButton = cardBtn,
                titleText = null,
                starsText = null,
                descText = descTxt,
                progressFillRect = barFillRect,
                progressFillImage = barFillImg,
                progressText = progTxt,
                rewardBadgeBg = rewardBg,
                rewardBadgeButton = rewardBtn,
                rewardBadgeText = rewardTxt
            };
        }

        private static QuestCardUI BindQuestCard(Transform cardTr)
        {
            Transform barBg = cardTr.Find("ProgressBarBg");
            Transform rewardTr = cardTr.Find("RewardBadge");
            return new QuestCardUI
            {
                bgImage = cardTr.GetComponent<Image>(),
                cardButton = cardTr.GetComponent<Button>(),
                titleText = cardTr.Find("Title")?.GetComponent<Text>(),
                starsText = cardTr.Find("Stars")?.GetComponent<Text>(),
                descText = cardTr.Find("Desc")?.GetComponent<Text>(),
                progressFillRect = barBg?.Find("Fill")?.GetComponent<RectTransform>(),
                progressFillImage = barBg?.Find("Fill")?.GetComponent<Image>(),
                progressText = barBg?.Find("ProgressText")?.GetComponent<Text>(),
                rewardBadgeBg = rewardTr?.GetComponent<Image>(),
                rewardBadgeButton = rewardTr?.GetComponent<Button>(),
                rewardBadgeText = rewardTr?.Find("Text")?.GetComponent<Text>()
            };
        }

        private static void HandleClaimQuestCardClicked(int flatQuestIndex)
        {
            if (QuestManager2D.Instance == null) return;
            QuestManager2D.Instance.TryClaimQuestByFlatIndex(flatQuestIndex);
        }

        private void RefreshQuestsUI()
        {
            int completedTotal = QuestManager2D.Instance != null
                ? QuestManager2D.Instance.GetCompletedTiersTotal()
                : 0;

            int chefRank = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.CurrentRank : 1;
            int chefXp = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.TotalXp : 0;
            int speedPct = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.CurrentSpeedBonusPercent : 0;
            int remXp = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.GetXpRemainingToNextRank() : 100;
            string rankTitle = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.GetRankTitle(chefRank) : "Rank 1";
            int planetReqs = Stations.PlanetPortalStation2D.GetCompletedPrerequisitesCount();

            Sprite activeRankBadge = ChefRankBadgeSprites2D.GetBadgeSprite(chefRank);
            if (topRankBadgeImage != null)
            {
                topRankBadgeImage.sprite = activeRankBadge;
            }
            if (modalRankBadgeImage != null)
            {
                modalRankBadgeImage.sprite = activeRankBadge;
            }

            if (btnQuestsText != null)
            {
                btnQuestsText.text = $"{LocalizationManager2D.Get("hud.quests_btn")} ({completedTotal}/{QuestManager2D.TotalTierCount}) • R{chefRank}";
            }

            if (modalQuestsTitleText != null)
            {
                modalQuestsTitleText.text = LocalizationManager2D.Get("quest.modal_title");
            }

            if (modalQuestsSubtitleText != null)
            {
                if (!string.IsNullOrEmpty(gpgsModalStatusOverride))
                {
                    modalQuestsSubtitleText.text = gpgsModalStatusOverride;
                    modalQuestsSubtitleText.color = new Color(0.55f, 0.98f, 0.68f, 1f);
                }
                else
                {
                    modalQuestsSubtitleText.text = chefRank >= ChefExperienceManager2D.MaxRank
                        ? LocalizationManager2D.Format("rank.modal_summary_max", chefRank, rankTitle, chefXp, speedPct, planetReqs)
                        : LocalizationManager2D.Format("rank.modal_summary", chefRank, rankTitle, chefXp, speedPct, remXp, planetReqs);
                    modalQuestsSubtitleText.color = new Color(0.96f, 0.92f, 0.58f, 0.98f);
                }
            }

            bool gpgsBusy = GooglePlayGamesManager2D.Instance != null && GooglePlayGamesManager2D.Instance.IsBusy;
            bool gpgsConnected = GooglePlayGamesManager2D.Instance != null && GooglePlayGamesManager2D.Instance.IsAuthenticated;
            bool bonusClaimed = GooglePlayGamesManager2D.HasClaimedFirstConnectBonus();
            if (btnGpgsConnect != null)
            {
                btnGpgsConnect.interactable = !gpgsBusy;
            }
            if (btnGpgsAchievements != null)
            {
                btnGpgsAchievements.interactable = !gpgsBusy;
            }
            if (btnGpgsConnectText != null)
            {
                btnGpgsConnectText.text = gpgsBusy
                    ? LocalizationManager2D.Get("gpgs.connecting_btn")
                    : (gpgsConnected
                        ? LocalizationManager2D.Get("gpgs.connected_btn")
                        : (!bonusClaimed
                            ? LocalizationManager2D.Format("gpgs.connect_bonus_btn", GooglePlayGamesManager2D.FirstConnectBonusGold)
                            : LocalizationManager2D.Get("gpgs.connect_btn")));
            }
            if (btnGpgsConnectBg != null)
            {
                btnGpgsConnectBg.color = gpgsConnected
                    ? new Color(0.14f, 0.56f, 0.36f, 0.98f)
                    : (!bonusClaimed
                        ? new Color(0.76f, 0.50f, 0.08f, 0.98f)
                        : new Color(0.13f, 0.42f, 0.28f, 0.98f));
            }
            if (btnGpgsAchievementsText != null)
            {
                btnGpgsAchievementsText.text = LocalizationManager2D.Get("hud.rate_us_btn");
            }
            if (btnGpgsAchievements != null)
            {
                btnGpgsAchievements.interactable = true;
            }

            // Refresh Live XP Progress Bar & Manual Rank-Up Approval button state
            bool rankUpReady = ChefExperienceManager2D.Instance != null && ChefExperienceManager2D.Instance.IsRankUpReadyToApprove;
            bool isMaxRank = chefRank >= ChefExperienceManager2D.MaxRank;
            int nextTargetXp = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.GetNextRankTargetXp() : 120;
            int nextSpeedPct = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.NextSpeedBonusPercent : 5;
            float xpRatio = ChefExperienceManager2D.Instance != null ? ChefExperienceManager2D.Instance.GetRankProgressRatio() : 0f;

            if (modalXpBarFillRect != null)
            {
                modalXpBarFillRect.anchorMax = new Vector2(isMaxRank ? 1f : Mathf.Clamp01(xpRatio), 1f);
            }
            if (modalXpBarFillImage != null)
            {
                modalXpBarFillImage.color = isMaxRank
                    ? new Color(1.0f, 0.82f, 0.22f, 0.96f)
                    : (rankUpReady
                        ? new Color(0.24f, 0.94f, 0.52f, 0.98f)
                        : new Color(0.22f, 0.78f, 1.0f, 0.96f));
            }
            if (modalXpBarText != null)
            {
                modalXpBarText.text = isMaxRank
                    ? LocalizationManager2D.Get("rank.approve_btn_max")
                    : LocalizationManager2D.Format("rank.xp_bar_fmt", chefXp, nextTargetXp);
            }

            if (btnApproveRankUp != null)
            {
                btnApproveRankUp.interactable = rankUpReady;
                if (btnApproveRankUpBg != null)
                {
                    btnApproveRankUpBg.color = isMaxRank
                        ? new Color(0.16f, 0.46f, 0.34f, 0.96f)
                        : (rankUpReady
                            ? new Color(0.96f, 0.72f, 0.12f, 1.0f)
                            : new Color(0.18f, 0.24f, 0.38f, 0.95f));
                }
                if (btnApproveRankUpText != null)
                {
                    btnApproveRankUpText.text = isMaxRank
                        ? LocalizationManager2D.Get("rank.approve_btn_max")
                        : (rankUpReady
                            ? LocalizationManager2D.Format("rank.approve_btn_ready", chefRank + 1, nextSpeedPct)
                            : LocalizationManager2D.Format("rank.approve_btn_progress", chefRank + 1, nextSpeedPct));
                    btnApproveRankUpText.color = rankUpReady
                        ? new Color(0.15f, 0.08f, 0.01f, 1f)
                        : new Color(0.82f, 0.90f, 1.0f, 0.95f);
                }
            }

            if (btnCloseQuestsText != null)
            {
                btnCloseQuestsText.text = LocalizationManager2D.Get("offer.2x_modal_close");
            }

            if (btnOpenLeaderboard != null)
            {
                btnOpenLeaderboard.interactable = !gpgsBusy;
            }
            if (btnOpenLeaderboardText != null)
            {
                btnOpenLeaderboardText.text = LocalizationManager2D.Get("lb.open_btn");
                btnOpenLeaderboardText.color = Color.white;
            }
            if (btnOpenLeaderboardBg != null)
            {
                btnOpenLeaderboardBg.color = new Color(0.16f, 0.44f, 0.32f, 0.98f);
            }

            if (QuestManager2D.Instance == null) return;

            for (int i = 0; i < QuestManager2D.TotalTierCount; i++)
            {
                var snap = QuestManager2D.Instance.GetQuestItemSnapshot(i);
                var card = questCards[i];
                if (card.descText == null) continue;

                card.descText.text = snap.description;
                card.descText.color = snap.isClaimed
                    ? new Color(0.45f, 0.98f, 0.62f, 1f)
                    : (snap.isClaimable ? new Color(1.0f, 0.94f, 0.45f, 1f) : Color.white);

                if (card.cardButton != null)
                {
                    card.cardButton.interactable = snap.isClaimable;
                }
                if (card.rewardBadgeButton != null)
                {
                    card.rewardBadgeButton.interactable = snap.isClaimable;
                }

                if (card.bgImage != null)
                {
                    card.bgImage.color = snap.isClaimed
                        ? new Color(0.12f, 0.28f, 0.22f, 0.96f)
                        : (snap.isClaimable
                            ? new Color(0.40f, 0.30f, 0.08f, 0.99f)
                            : new Color(0.18f, 0.20f, 0.32f, 0.96f));
                }

                if (card.progressFillRect != null)
                {
                    card.progressFillRect.anchorMax = new Vector2(snap.ratio, 1f);
                }

                if (card.progressFillImage != null)
                {
                    card.progressFillImage.color = (snap.isClaimed || snap.isClaimable)
                        ? new Color(0.24f, 0.92f, 0.56f, 0.98f)
                        : new Color(0.28f, 0.78f, 0.96f, 0.96f);
                }

                if (card.progressText != null)
                {
                    card.progressText.text = $"{snap.currentProgress} / {snap.targetProgress}";
                }

                if (card.rewardBadgeBg != null)
                {
                    card.rewardBadgeBg.color = snap.isClaimed
                        ? new Color(0.22f, 0.76f, 0.44f, 0.98f)
                        : (snap.isClaimable
                            ? new Color(0.20f, 0.88f, 0.38f, 1.0f)
                            : new Color(0.96f, 0.72f, 0.16f, 0.98f));
                }

                if (card.rewardBadgeText != null)
                {
                    card.rewardBadgeText.text = snap.isClaimed
                        ? "✓"
                        : (snap.isClaimable
                            ? LocalizationManager2D.Format("quest.claim_fmt", snap.reward)
                            : LocalizationManager2D.Format("quest.reward_fmt", snap.reward));
                    card.rewardBadgeText.color = (snap.isClaimed || snap.isClaimable)
                        ? Color.white
                        : new Color(0.18f, 0.11f, 0.02f, 1f);
                }
            }
        }

        private static void EnableBestFit(Text txt, int minSize, int maxSize)
        {
            if (txt == null) return;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
        }

        private static string FormatQuestStars(int completedTiers)
        {
            switch (completedTiers)
            {
                case 0: return "☆☆☆";
                case 1: return "★☆☆";
                case 2: return "★★☆";
                default: return "★★★";
            }
        }

        private void HandleQuestReadyToClaim(int trackIndex, int readyTier, string questDesc, int reward)
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            ShowAlertBanner(
                LocalizationManager2D.Format("quest.banner_ready", questDesc, reward),
                new Color(0.98f, 0.80f, 0.16f, 0.98f),
                new Color(0.16f, 0.10f, 0.02f, 1f),
                3.4f
            );

            RefreshQuestsUI();
        }

        private void HandleQuestTierCompleted(int trackIndex, int completedTier, string questDesc, int reward)
        {
            questsBtnPopTimer = 1.6f;

            ShowAlertBanner(
                LocalizationManager2D.Format("quest.banner_complete", questDesc, reward),
                new Color(0.98f, 0.78f, 0.16f, 0.98f),
                new Color(0.16f, 0.10f, 0.02f, 1f),
                3.4f
            );

            RefreshQuestsUI();
        }

        private void HandleQuestsUpdated()
        {
            RefreshQuestsUI();
        }

        private void HandleChefXpChanged(int totalXp, int currentRank)
        {
            RefreshQuestsUI();
        }

        private void HandleGpgsStateChanged()
        {
            if (GameManager2D.Instance != null)
            {
                int savedCr = PlayerPrefs.GetInt(SaveDataManager2D.KeyCredits, 30);
                if (savedCr > GameManager2D.Instance.TotalCredits)
                {
                    GameManager2D.Instance.ReloadFromPrefs();
                }
                HandleCreditsChanged(GameManager2D.Instance.TotalCredits, 0);
            }
            RefreshQuestsUI();
        }

        private void HandleGpgsConnectClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            GooglePlayGamesManager2D.EnsureInstance().SignInOrSync((ok, msg) =>
            {
                gpgsModalStatusOverride = msg;
                if (GameManager2D.Instance != null)
                {
                    int savedCr = PlayerPrefs.GetInt(SaveDataManager2D.KeyCredits, 30);
                    if (savedCr > GameManager2D.Instance.TotalCredits)
                    {
                        GameManager2D.Instance.ReloadFromPrefs();
                    }
                    HandleCreditsChanged(GameManager2D.Instance.TotalCredits, 0);
                }
                if (ok && !string.IsNullOrEmpty(msg))
                {
                    ShowAlertBanner(
                        msg,
                        new Color(0.20f, 0.78f, 0.42f, 0.98f),
                        Color.white,
                        3.4f
                    );
                }
                RefreshQuestsUI();
            });
        }

        private void HandleApproveRankUpClicked()
        {
            if (ChefExperienceManager2D.Instance == null) return;
            if (ChefExperienceManager2D.Instance.TryApproveRankUp())
            {
                questsBtnPopTimer = 1.6f;
                RefreshQuestsUI();
            }
        }

        private void HandleRateUsClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            Application.OpenURL(PlayStoreUrl);
        }

        private void HandleQuestsButtonClicked()
        {
            if (modalDoubleEarningsQuestion != null && modalDoubleEarningsQuestion.activeSelf)
            {
                return;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            gpgsModalStatusOverride = null;
            EnsureQuestsUI();
            if (QuestManager2D.Instance != null)
            {
                QuestManager2D.Instance.SyncUnlockProgress();
            }
            RefreshQuestsUI();

            if (modalQuests != null)
            {
                modalQuests.transform.SetAsLastSibling();
                modalQuests.SetActive(true);
            }

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(true);
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        private void HandleCloseQuestsModalClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            gpgsModalStatusOverride = null;
            if (modalQuests != null)
            {
                modalQuests.SetActive(false);
            }

            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SetPaused(false);
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void HandleOpenLeaderboardClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            GooglePlayGamesManager2D.EnsureInstance().ShowRealLeaderboardUI((ok, msg) =>
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    gpgsModalStatusOverride = msg;
                    ShowAlertBanner(
                        msg,
                        ok ? new Color(0.20f, 0.78f, 0.42f, 0.98f) : new Color(0.88f, 0.32f, 0.26f, 0.98f),
                        Color.white,
                        3.6f
                    );
                }
                RefreshQuestsUI();
            });
        }

        private void HandleNextDayClicked()
        {
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.StartNextDay();
            }
        }
    }
}

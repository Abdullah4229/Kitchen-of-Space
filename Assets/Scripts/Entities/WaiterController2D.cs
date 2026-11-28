using System;
using UnityEngine;
using TMPro;
using SpaceKitchen.Managers;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Entities
{
    /// <summary>
    /// Hired Robot Waiter stationed in the Dining Room (ServiceArea).
    /// - Initial Hire Cost: 300 CR
    /// - Automatically takes orders from newly seated customers (WaitingToOrder)
    /// - Atomically claims ready dishes from ServiceOrderManager2D (preventing duplicate/race conditions with player)
    /// - Delivers up to 20 orders (upgradeable to 40 via Ad Buff) before breaking down
    /// - Displays a live remaining-orders counter above its head (⚡ 20/20)
    /// - Can be repaired for 150 CR or for FREE via the natural Tech Support Ad Offer
    /// </summary>
    [DisallowMultipleComponent]
    public class WaiterController2D : MonoBehaviour
    {
        public static WaiterController2D Instance { get; private set; }

        private static string ActiveKeyWaiterHired =>
            GameManager2D.IsSweetPlanetActive ? SaveDataManager2D.KeySweetWaiterHired : SaveDataManager2D.KeyWaiterHired;
        private static string ActiveKeyRemaining =>
            GameManager2D.IsSweetPlanetActive ? SaveDataManager2D.KeySweetWaiterRemaining : SaveDataManager2D.KeyWaiterRemainingDeliveries;
        private static string ActiveKeyMaxCap =>
            GameManager2D.IsSweetPlanetActive ? SaveDataManager2D.KeySweetWaiterMax : SaveDataManager2D.KeyWaiterMaxDeliveries;

        [Header("Hire & Repair Economy (Package 2)")]
        [SerializeField] private int hireCost = 300;
        [SerializeField] private int repairCost = 150;
        [SerializeField] private int baseMaxDeliveries = 20;
        [SerializeField] private int adBuffMaxDeliveries = 40;
        [SerializeField] private bool isHired = false;

        [Header("Visuals & Tray")]
        [SerializeField] private SpriteRenderer waiterRenderer;
        [SerializeField] private SquashAndStretch2D squashFeedback;
        [SerializeField] private Sprite defaultDishSprite;
        [SerializeField] private Sprite menemenDishSprite;
        [SerializeField] private Sprite burgerDishSprite;
        [SerializeField] private Sprite stewDishSprite;
        [SerializeField] private SpriteRenderer carriedDishRenderer;

        [Header("Patrol & Delivery Movement")]
        [SerializeField] private Vector3 counterHomePosition = new Vector3(20.0f, 1.35f, 0f);
        [SerializeField] private float moveSpeed = 4.6f;

        private Customer2D[] cachedCustomers;
        private Vector3 baseLocalScale = Vector3.one;
        private int currentPatrolCustomerIndex = -1;
        private Vector3 currentTargetPos;
        private float waitAtSpotTimer = 1.0f;

        // Order inquiry state (walking to a customer to ask for their order)
        private bool isTakingOrder;
        private Customer2D targetOrderCustomer;

        // Active dish delivery state (walking from counter to customer table with an atomically claimed dish)
        private bool isDeliveringDish;
        private Customer2D targetDeliveryCustomer;
        private IngredientType carryingDishType = IngredientType.None;
        private int deliveryPhase; // 0 = moving to counter pickup, 1 = carrying dish to customer table

        // Breakdown & capacity tracking
        private int maxDeliveries = 20;
        private int remainingDeliveries = 20;
        private float brokenSparkTimer;

        // World-space counter above waiter head
        private GameObject counterBadgeRoot;
        private SpriteRenderer counterBadgeBg;
        private TextMeshPro counterBadgeText;

        public bool IsHired => isHired;
        public bool IsBroken => isHired && remainingDeliveries <= 0;
        public bool IsCapacityUpgraded => maxDeliveries >= adBuffMaxDeliveries;
        public int HireCost => hireCost;
        public int RepairCost => repairCost;
        public int RemainingDeliveries => remainingDeliveries;
        public int MaxDeliveries => maxDeliveries;

        public event Action<bool> OnWaiterHiredStateChanged;
        public event Action<int, int> OnWaiterDeliveriesChanged; // (remaining, max)
        public event Action OnWaiterBrokeDown;
        public event Action OnWaiterRepaired;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            // Enforce Package 2 pricing & limits (300 CR on Planet 1, 350 CR on Sweet Planet)
            hireCost = GameManager2D.IsSweetPlanetActive ? 350 : 300;
            repairCost = 150;
            baseMaxDeliveries = 20;
            adBuffMaxDeliveries = 40;

            if (waiterRenderer == null)
            {
                waiterRenderer = GetComponent<SpriteRenderer>();
            }

            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            baseLocalScale = transform.localScale.sqrMagnitude > 0.01f
                ? transform.localScale
                : new Vector3(0.88f, 0.88f, 1f);

            EnsureCarriedDishRenderer();
            EnsureStatusCounterBadge();
            EnsureTapCollider();

            isHired = PlayerPrefs.GetInt(ActiveKeyWaiterHired, isHired ? 1 : 0) == 1;
            maxDeliveries = PlayerPrefs.GetInt(ActiveKeyMaxCap, baseMaxDeliveries);
            if (maxDeliveries < baseMaxDeliveries) maxDeliveries = baseMaxDeliveries;
            remainingDeliveries = PlayerPrefs.GetInt(ActiveKeyRemaining, maxDeliveries);
            remainingDeliveries = Mathf.Clamp(remainingDeliveries, 0, maxDeliveries);

            currentTargetPos = counterHomePosition;
        }

        private void Start()
        {
            cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            ApplyHiredVisualState();
            RefreshCounterBadge();
        }

        private void OnDestroy()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            ReleaseCurrentDeliveryReservation(returnDishToQueue: true);

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshCounterBadge();
        }

        private void EnsureTapCollider()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider2D>();
            }
            col.isTrigger = true;
            col.size = new Vector2(1.75f, 2.35f);
            col.offset = new Vector2(0f, 0.15f);
        }

        private void EnsureCarriedDishRenderer()
        {
            if (carriedDishRenderer == null)
            {
                Transform existing = transform.Find("CarriedDishVisual");
                if (existing != null)
                {
                    carriedDishRenderer = existing.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject go = new GameObject("CarriedDishVisual");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(-0.38f, 0.12f, 0f);
                    go.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                    carriedDishRenderer = go.AddComponent<SpriteRenderer>();
                    carriedDishRenderer.sortingOrder = waiterRenderer != null ? waiterRenderer.sortingOrder + 3 : 18;
                }
            }

            if (carriedDishRenderer != null)
            {
                if (defaultDishSprite != null)
                {
                    carriedDishRenderer.sprite = defaultDishSprite;
                }
                carriedDishRenderer.gameObject.SetActive(false);
            }
        }

        private void EnsureStatusCounterBadge()
        {
            Transform existing = transform.Find("WaiterCounterBadge");
            if (existing != null)
            {
                counterBadgeRoot = existing.gameObject;
                var bgTr = existing.Find("CounterBg");
                if (bgTr != null) counterBadgeBg = bgTr.GetComponent<SpriteRenderer>();
                var txtTr = existing.Find("CounterText");
                if (txtTr != null) counterBadgeText = txtTr.GetComponent<TextMeshPro>();
                return;
            }

            counterBadgeRoot = new GameObject("WaiterCounterBadge");
            counterBadgeRoot.transform.SetParent(transform, false);
            counterBadgeRoot.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            counterBadgeRoot.transform.localScale = Vector3.one;

            GameObject bgGo = new GameObject("CounterBg");
            bgGo.transform.SetParent(counterBadgeRoot.transform, false);
            bgGo.transform.localPosition = Vector3.zero;
            bgGo.transform.localScale = new Vector3(0.8f, 0.44f, 1f);
            counterBadgeBg = bgGo.AddComponent<SpriteRenderer>();
            if (waiterRenderer != null && waiterRenderer.sprite != null)
            {
                // Use a clean procedural pill texture
                counterBadgeBg.sprite = CreateSolidPillSprite();
            }
            else
            {
                counterBadgeBg.sprite = CreateSolidPillSprite();
            }
            counterBadgeBg.color = new Color(0.12f, 0.16f, 0.24f, 0.92f);
            counterBadgeBg.sortingOrder = waiterRenderer != null ? waiterRenderer.sortingOrder + 5 : 22;

            GameObject txtGo = new GameObject("CounterText");
            txtGo.transform.SetParent(counterBadgeRoot.transform, false);
            txtGo.transform.localPosition = Vector3.zero;
            counterBadgeText = txtGo.AddComponent<TextMeshPro>();
            counterBadgeText.fontSize = 2.4f;
            counterBadgeText.fontStyle = FontStyles.Bold;
            counterBadgeText.alignment = TextAlignmentOptions.Center;
            counterBadgeText.color = new Color(0.55f, 1f, 0.78f, 1f);
            counterBadgeText.sortingOrder = waiterRenderer != null ? waiterRenderer.sortingOrder + 6 : 23;
            counterBadgeText.rectTransform.sizeDelta = new Vector2(2.4f, 0.6f);
        }

        private static Sprite cachedPillSprite;
        private static Sprite CreateSolidPillSprite()
        {
            if (cachedPillSprite != null) return cachedPillSprite;
            int w = 64, h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = h * 0.45f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, r, w - r);
                    float cy = h * 0.5f;
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            cachedPillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return cachedPillSprite;
        }

        private void RefreshCounterBadge()
        {
            if (counterBadgeRoot == null)
            {
                EnsureStatusCounterBadge();
            }

            if (counterBadgeRoot == null) return;
            counterBadgeRoot.SetActive(isHired);
            if (!isHired) return;

            if (IsBroken)
            {
                if (counterBadgeText != null)
                {
                    counterBadgeText.fontSize = 1.60f;
                    counterBadgeText.rectTransform.sizeDelta = new Vector2(2.0f, 0.95f);
                    counterBadgeText.text = LocalizationManager2D.Format("waiter.counter_broken", repairCost);
                    counterBadgeText.color = new Color(1f, 0.92f, 0.88f, 1f);
                }
                if (counterBadgeBg != null)
                {
                    counterBadgeBg.color = new Color(0.78f, 0.16f, 0.16f, 0.96f);
                    counterBadgeBg.transform.localScale = new Vector3(0.8f, 0.72f, 1f);
                }
            }
            else
            {
                if (counterBadgeText != null)
                {
                    counterBadgeText.fontSize = 2.2f;
                    counterBadgeText.rectTransform.sizeDelta = new Vector2(2.0f, 0.6f);
                    counterBadgeText.text = LocalizationManager2D.Format("waiter.counter_ok", remainingDeliveries, maxDeliveries);
                    counterBadgeText.color = remainingDeliveries <= 5
                        ? new Color(1f, 0.85f, 0.35f, 1f)
                        : new Color(0.55f, 1f, 0.78f, 1f);
                }
                if (counterBadgeBg != null)
                {
                    counterBadgeBg.color = remainingDeliveries <= 5
                        ? new Color(0.32f, 0.22f, 0.10f, 0.94f)
                        : new Color(0.12f, 0.18f, 0.24f, 0.92f);
                    counterBadgeBg.transform.localScale = new Vector3(0.8f, 0.44f, 1f);
                }
            }
        }

        public bool TryHireWaiter()
        {
            if (isHired) return true;
            if (GameManager2D.Instance == null) return false;

            if (!GameManager2D.Instance.TrySpendCredits(hireCost))
            {
                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayPotReject();
                }
                return false;
            }

            isHired = true;
            remainingDeliveries = maxDeliveries;
            PlayerPrefs.SetInt(ActiveKeyWaiterHired, 1);
            PlayerPrefs.SetInt(ActiveKeyRemaining, remainingDeliveries);
            PlayerPrefs.SetInt(ActiveKeyMaxCap, maxDeliveries);
            PlayerPrefs.Save();

            ApplyHiredVisualState();
            RefreshCounterBadge();
            transform.position = counterHomePosition;

            if (squashFeedback != null)
            {
                squashFeedback.SetBaseScale(baseLocalScale);
                squashFeedback.TriggerSquash(1.1f);
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayDeliveryBurst(transform.position);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.35f, 0f),
                LocalizationManager2D.Format("fx.waiter_hired", hireCost),
                new Color(0.42f, 1f, 0.65f, 1f),
                3.2f
            );

            OnWaiterHiredStateChanged?.Invoke(true);
            OnWaiterDeliveriesChanged?.Invoke(remainingDeliveries, maxDeliveries);

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogEconomyMilestone("waiter_hired", "RobotWaiter", hireCost);
            }

            return true;
        }

        /// <summary>
        /// Repairs the broken Robot Waiter using in-game credits (150 CR).
        /// </summary>
        public bool TryRepairWithCredits()
        {
            if (!isHired) return false;
            if (GameManager2D.Instance == null) return false;

            if (!GameManager2D.Instance.TrySpendCredits(repairCost))
            {
                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayPotReject();
                }
                return false;
            }

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogEconomyMilestone("waiter_repaired_credits", "RobotWaiter", repairCost);
            }

            CompleteRepairInternal();
            return true;
        }

        /// <summary>
        /// Called when the player taps directly on the broken waiter in the Service Room to pay 150 Gold and repair it.
        /// </summary>
        public bool TryRepairWithCreditsFromTap()
        {
            if (!isHired || !IsBroken) return false;

            if (!TryRepairWithCredits())
            {
                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 1.45f, 0f),
                    LocalizationManager2D.Format("fx.need_cr", repairCost),
                    new Color(1f, 0.42f, 0.42f, 1f),
                    2.5f,
                    true
                );
                return false;
            }
            return true;
        }

        /// <summary>
        /// Repairs the broken Robot Waiter for FREE after watching an ad offer.
        /// </summary>
        public void RepairWithAd()
        {
            if (!isHired) return;
            CompleteRepairInternal();
        }

        /// <summary>
        /// Watches an Ad to upgrade the Robot Waiter's breakdown limit from 20 to 40 orders and fully recharges it!
        /// </summary>
        public void UpgradeCapacityWithAd()
        {
            maxDeliveries = adBuffMaxDeliveries;
            remainingDeliveries = maxDeliveries;

            PlayerPrefs.SetInt(ActiveKeyMaxCap, maxDeliveries);
            PlayerPrefs.SetInt(ActiveKeyRemaining, remainingDeliveries);
            PlayerPrefs.Save();

            if (waiterRenderer != null)
            {
                waiterRenderer.color = Color.white;
            }

            RefreshCounterBadge();

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.15f);
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayDeliveryBurst(transform.position);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.45f, 0f),
                LocalizationManager2D.Get("fx.waiter_upgraded"),
                new Color(0.45f, 0.98f, 1f, 1f),
                3.2f
            );

            OnWaiterDeliveriesChanged?.Invoke(remainingDeliveries, maxDeliveries);
            OnWaiterRepaired?.Invoke();
        }

        private void CompleteRepairInternal()
        {
            remainingDeliveries = maxDeliveries;
            PlayerPrefs.SetInt(ActiveKeyRemaining, remainingDeliveries);
            PlayerPrefs.Save();

            if (waiterRenderer != null)
            {
                waiterRenderer.color = Color.white;
            }
            transform.localRotation = Quaternion.identity;

            RefreshCounterBadge();

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.05f);
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayDeliveryBurst(transform.position);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.35f, 0f),
                LocalizationManager2D.Get("fx.waiter_repaired"),
                new Color(0.45f, 1f, 0.68f, 1f),
                3.0f
            );

            OnWaiterDeliveriesChanged?.Invoke(remainingDeliveries, maxDeliveries);
            OnWaiterRepaired?.Invoke();
        }

        private void TriggerBreakdown()
        {
            ReleaseCurrentDeliveryReservation(returnDishToQueue: true);
            isTakingOrder = false;
            targetOrderCustomer = null;

            if (waiterRenderer != null)
            {
                waiterRenderer.color = new Color(0.85f, 0.55f, 0.55f, 1f);
            }
            transform.localRotation = Quaternion.Euler(0f, 0f, -8f);

            RefreshCounterBadge();

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCustomerAngry();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayChopBurst(
                    transform.position + new Vector3(0f, 0.45f, 0f),
                    new Color(1f, 0.32f, 0.22f, 1f)
                );
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.4f, 0f),
                LocalizationManager2D.Format("waiter.counter_broken", repairCost),
                new Color(1f, 0.35f, 0.32f, 1f),
                3.5f
            );

            OnWaiterBrokeDown?.Invoke();
        }

        private void ApplyHiredVisualState()
        {
            if (waiterRenderer != null)
            {
                waiterRenderer.enabled = isHired;
                waiterRenderer.color = IsBroken
                    ? new Color(0.85f, 0.55f, 0.55f, 1f)
                    : Color.white;
            }

            if (carriedDishRenderer != null && !isHired)
            {
                carriedDishRenderer.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!isHired) return;

            if (GameManager2D.Instance != null && GameManager2D.Instance.State != GamePlayState.Playing)
            {
                return;
            }

            // When broken down after 20 (or 40) deliveries, stop in place and emit periodic warning sparks!
            if (IsBroken)
            {
                UpdateBrokenState();
                return;
            }

            // Priority 1: If actively delivering a dish, finish the delivery run
            if (isDeliveringDish)
            {
                UpdateDishDelivery();
                return;
            }

            // Priority 2: If walking to a newly seated customer to ask for their order
            if (isTakingOrder)
            {
                UpdateOrderTaking();
                return;
            }

            // Priority 3: Check if there is a ready dish in ServiceOrderManager2D AND a customer waiting for that exact dish
            if (TryStartDishDelivery())
            {
                return;
            }

            // Priority 4: Check if any newly seated customer is waiting to give their order (WaitingToOrder)
            if (TryStartOrderTaking())
            {
                return;
            }

            // Priority 5: Normal dining room patrol (without freezing customer patience!)
            UpdatePatrol();
        }

        private void UpdateBrokenState()
        {
            brokenSparkTimer += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.06f;
            if (counterBadgeRoot != null)
            {
                counterBadgeRoot.transform.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (brokenSparkTimer >= 2.2f)
            {
                brokenSparkTimer = 0f;
                if (VFXManager2D.Instance != null)
                {
                    VFXManager2D.Instance.PlayChopBurst(
                        transform.position + new Vector3(0f, 0.35f, 0f),
                        new Color(1f, 0.42f, 0.22f, 0.85f)
                    );
                }
            }
        }

        private bool TryStartOrderTaking()
        {
            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            }

            Customer2D bestCustomer = null;
            float lowestPatience = float.MaxValue;

            for (int i = 0; i < cachedCustomers.Length; i++)
            {
                var c = cachedCustomers[i];
                // As soon as a customer sits down (WaitingToOrder), the waiter immediately goes to take their order!
                if (c != null && c.gameObject.activeInHierarchy && c.IsWaitingToOrder)
                {
                    if (c.PatienceRatio < lowestPatience)
                    {
                        lowestPatience = c.PatienceRatio;
                        bestCustomer = c;
                    }
                }
            }

            if (bestCustomer == null) return false;

            isTakingOrder = true;
            targetOrderCustomer = bestCustomer;
            currentTargetPos = bestCustomer.transform.position + new Vector3(-0.92f, -0.35f, 0f);
            return true;
        }

        private void UpdateOrderTaking()
        {
            if (targetOrderCustomer == null || !targetOrderCustomer.gameObject.activeInHierarchy || !targetOrderCustomer.IsWaitingToOrder)
            {
                isTakingOrder = false;
                targetOrderCustomer = null;
                currentTargetPos = counterHomePosition;
                return;
            }

            currentTargetPos = targetOrderCustomer.transform.position + new Vector3(-0.92f, -0.35f, 0f);
            float dist = Vector2.Distance(transform.position, currentTargetPos);

            if (dist > 0.08f)
            {
                transform.position = Vector3.MoveTowards(transform.position, currentTargetPos, moveSpeed * 1.15f * Time.deltaTime);
                float bob = Mathf.Sin(Time.time * 14f) * 0.055f;
                transform.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y + bob, baseLocalScale.z);
                float tilt = (currentTargetPos.x - transform.position.x) > 0f ? -4.5f : 4.5f;
                transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else
            {
                transform.localRotation = Quaternion.identity;
                transform.localScale = baseLocalScale;

                if (squashFeedback != null)
                {
                    squashFeedback.TriggerSquash(0.75f);
                }

                targetOrderCustomer.TryTakeOrder(askedByWaiter: true);
                isTakingOrder = false;
                targetOrderCustomer = null;
                waitAtSpotTimer = 0.65f;
            }
        }

        private Sprite GetDishSpriteForType(IngredientType type)
        {
            if (UI.SweetPlanetSprites2D.IsSweetPlanetDish(type))
            {
                Sprite sweet = UI.SweetPlanetSprites2D.GetOrCreateSprite(type);
                if (sweet != null) return sweet;
            }

            switch (type)
            {
                case IngredientType.SpaceBurger:
                    return burgerDishSprite != null ? burgerDishSprite : defaultDishSprite;
                case IngredientType.CosmicStew:
                    return stewDishSprite != null ? stewDishSprite : defaultDishSprite;
                default:
                    return menemenDishSprite != null ? menemenDishSprite : defaultDishSprite;
            }
        }

        private bool TryStartDishDelivery()
        {
            if (IsBroken) return false;
            if (ServiceOrderManager2D.Instance == null || ServiceOrderManager2D.Instance.ReadyCount <= 0)
            {
                return false;
            }

            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            }

            // Find the most urgent customer whose desired dish is currently available in ReadyDishes
            Customer2D urgentCustomer = null;
            float lowestPatience = float.MaxValue;

            for (int i = 0; i < cachedCustomers.Length; i++)
            {
                var c = cachedCustomers[i];
                if (c != null &&
                    c.gameObject.activeInHierarchy &&
                    c.IsWaitingForFood &&
                    !c.IsReservedByWaiter &&
                    ServiceOrderManager2D.Instance.HasReadyDish(c.DesiredDish))
                {
                    if (c.PatienceRatio < lowestPatience)
                    {
                        lowestPatience = c.PatienceRatio;
                        urgentCustomer = c;
                    }
                }
            }

            if (urgentCustomer == null) return false;

            // Atomically claim the dish right now so the player cannot grab/duplicate the same dish!
            IngredientType dishToClaim = urgentCustomer.DesiredDish;
            if (!ServiceOrderManager2D.Instance.TryClaimDishForWaiter(dishToClaim))
            {
                return false;
            }

            isDeliveringDish = true;
            targetDeliveryCustomer = urgentCustomer;
            targetDeliveryCustomer.SetReservedByWaiter(true);
            carryingDishType = dishToClaim;
            deliveryPhase = 0;
            currentTargetPos = counterHomePosition;

            EnsureCarriedDishRenderer();
            if (carriedDishRenderer != null)
            {
                Sprite dishSpr = GetDishSpriteForType(carryingDishType);
                if (dishSpr != null)
                {
                    carriedDishRenderer.sprite = dishSpr;
                }
                carriedDishRenderer.gameObject.SetActive(true);
            }

            return true;
        }

        private void ReleaseCurrentDeliveryReservation(bool returnDishToQueue)
        {
            if (targetDeliveryCustomer != null)
            {
                targetDeliveryCustomer.SetReservedByWaiter(false);
                targetDeliveryCustomer = null;
            }

            if (returnDishToQueue && isDeliveringDish && carryingDishType != IngredientType.None)
            {
                if (ServiceOrderManager2D.Instance != null)
                {
                    ServiceOrderManager2D.Instance.ReturnClaimedDishFromWaiter(carryingDishType);
                }
            }

            isDeliveringDish = false;
            carryingDishType = IngredientType.None;
            if (carriedDishRenderer != null)
            {
                carriedDishRenderer.gameObject.SetActive(false);
            }
        }

        private void UpdateDishDelivery()
        {
            // Verify customer is still waiting for food
            if (targetDeliveryCustomer == null ||
                !targetDeliveryCustomer.gameObject.activeInHierarchy ||
                !targetDeliveryCustomer.IsWaitingForFood)
            {
                // Customer left angry before the waiter arrived: return the claimed dish back to the queue!
                ReleaseCurrentDeliveryReservation(returnDishToQueue: true);
                currentTargetPos = counterHomePosition;
                return;
            }

            if (deliveryPhase == 0)
            {
                // Phase 0: Walk to counter pickup spot
                float dist = Vector2.Distance(transform.position, counterHomePosition);
                if (dist > 0.12f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, counterHomePosition, (moveSpeed * 1.25f) * Time.deltaTime);
                    float bob = Mathf.Sin(Time.time * 15f) * 0.055f;
                    transform.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y + bob, baseLocalScale.z);
                    return;
                }

                // Reached counter: carry the dish to the customer table
                deliveryPhase = 1;
                currentTargetPos = targetDeliveryCustomer.transform.position + new Vector3(-0.92f, -0.35f, 0f);

                if (squashFeedback != null)
                {
                    squashFeedback.TriggerSquash(0.7f);
                }
            }

            if (deliveryPhase == 1)
            {
                currentTargetPos = targetDeliveryCustomer.transform.position + new Vector3(-0.92f, -0.35f, 0f);
                float dist = Vector2.Distance(transform.position, currentTargetPos);
                if (dist > 0.08f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, currentTargetPos, (moveSpeed * 1.25f) * Time.deltaTime);
                    float bob = Mathf.Sin(Time.time * 16f) * 0.06f;
                    transform.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y + bob, baseLocalScale.z);
                    float tilt = (currentTargetPos.x - transform.position.x) > 0f ? -4.5f : 4.5f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
                else
                {
                    // Reached customer table! Deliver the already-claimed dish!
                    CompleteDishDelivery();
                }
            }
        }

        private void CompleteDishDelivery()
        {
            transform.localRotation = Quaternion.identity;
            transform.localScale = baseLocalScale;

            if (carriedDishRenderer != null)
            {
                carriedDishRenderer.gameObject.SetActive(false);
            }

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.95f);
            }

            var servedCustomer = targetDeliveryCustomer;
            if (servedCustomer != null)
            {
                servedCustomer.SetReservedByWaiter(false);
            }

            isDeliveringDish = false;
            targetDeliveryCustomer = null;
            carryingDishType = IngredientType.None;
            waitAtSpotTimer = 1.0f;

            if (servedCustomer != null && servedCustomer.IsWaitingForFood)
            {
                servedCustomer.FulfillFromWaiter();

                // Decrement remaining deliveries (Package 2: breaks down after 20/40 deliveries)
                remainingDeliveries = Mathf.Max(0, remainingDeliveries - 1);
                PlayerPrefs.SetInt(ActiveKeyRemaining, remainingDeliveries);
                PlayerPrefs.Save();

                RefreshCounterBadge();
                OnWaiterDeliveriesChanged?.Invoke(remainingDeliveries, maxDeliveries);

                // Smart JIT Preload: when the waiter is down to its last 2 deliveries (and the player hasn't dismissed
                // the waiter ad offer in this session), preload the Rewarded Ad so it opens with 0s wait on breakdown!
                if (remainingDeliveries <= 2 &&
                    (GameManager2D.Instance == null || !GameManager2D.Instance.HasDismissedWaiterAdOfferInSession) &&
                    AdMobAndFirebaseManager2D.Instance != null)
                {
                    AdMobAndFirebaseManager2D.Instance.RequestJitPreloadRewardedAd("jit_waiter_2_orders_left");
                }

                if (remainingDeliveries <= 0)
                {
                    TriggerBreakdown();
                }
            }
        }

        private void UpdatePatrol()
        {
            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            }

            // Move smoothly toward current patrol target
            float dist = Vector2.Distance(transform.position, currentTargetPos);
            if (dist > 0.06f)
            {
                transform.position = Vector3.MoveTowards(transform.position, currentTargetPos, moveSpeed * Time.deltaTime);

                float bob = Mathf.Sin(Time.time * 12f) * 0.05f;
                transform.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y + bob, baseLocalScale.z);

                float tilt = (currentTargetPos.x - transform.position.x) > 0f ? -3.5f : 3.5f;
                transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else
            {
                transform.localRotation = Quaternion.identity;
                float idleBreath = Mathf.Sin(Time.time * 3.5f) * 0.025f;
                transform.localScale = baseLocalScale * (1f + idleBreath);

                waitAtSpotTimer -= Time.deltaTime;
                if (waitAtSpotTimer <= 0f)
                {
                    PickNextPatrolTarget();
                }
            }
        }

        private void PickNextPatrolTarget()
        {
            waitAtSpotTimer = UnityEngine.Random.Range(1.8f, 3.0f);

            if (cachedCustomers != null && cachedCustomers.Length > 0)
            {
                for (int attempt = 0; attempt < cachedCustomers.Length; attempt++)
                {
                    currentPatrolCustomerIndex = (currentPatrolCustomerIndex + 1) % cachedCustomers.Length;
                    var c = cachedCustomers[currentPatrolCustomerIndex];
                    if (c != null && c.gameObject.activeInHierarchy && c.IsWaitingForFood)
                    {
                        currentTargetPos = c.transform.position + new Vector3(-0.95f, -0.35f, 0f);
                        return;
                    }
                }
            }

            currentTargetPos = counterHomePosition;
        }
    }
}

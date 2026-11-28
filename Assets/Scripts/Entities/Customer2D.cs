using System;
using UnityEngine;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Entities
{
    public enum CustomerState
    {
        WaitingForFood = 0,
        Eating = 1,
        SatisfiedLeaving = 2,
        AngryLeaving = 3,
        EmptySeat = 4,
        Arriving = 5,
        WaitingToOrder = 6,
        ThinkingOrder = 7
    }

    public enum CustomerMood
    {
        Calm = 0,
        Impatient = 1,
        Furious = 2
    }

    /// <summary>
    /// Alien customer seated in the service area.
    /// Supports 3 distinct alien species, staggered arrival/departure table walk animations,
    /// generous preparation time, progressive impatience/anger, and penalty on angry walkout.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class Customer2D : MonoBehaviour
    {
        [Header("Order & Patience Settings (Phase 9)")]
        [SerializeField] private IngredientType desiredDish = IngredientType.SpaceMenemen;
        [SerializeField] private int creditReward = 20;
        [SerializeField] private int angryLeavePenalty = 15;
        [SerializeField] private float maxPatience = 45f;
        [SerializeField] private float initialArrivalDelay = 0.5f;
        [SerializeField] private float nextCustomerDelay = 6.5f;

        // 45s total patience: 18s Green (>= 27/45 = 0.60), 15s Yellow (>= 12/45 = 0.2667), 12s Red (< 12/45)
        public const float DefaultMaxPatience = 45f;
        public const float GreenRatioThreshold = 27f / 45f;  // 0.60f (45s -> 27s = 18 seconds of Green)
        public const float YellowRatioThreshold = 12f / 45f; // 0.2667f (27s -> 12s = 15 seconds of Yellow; 12s -> 0s = 12 seconds of Red)

        [Header("Alien Species Diversity (Phase 8)")]
        [SerializeField] private Sprite[] alienSpeciesSprites;
        [SerializeField] private int initialSpeciesIndex = 0;

        [Header("Multi-Dish Variety (Phase 11)")]
        [SerializeField] private Sprite menemenSprite;
        [SerializeField] private Sprite burgerSprite;
        [SerializeField] private Sprite stewSprite;

        [Header("Eating Animation (Phase 8)")]
        [SerializeField] private float eatingDuration = 2.5f;
        [SerializeField] private Sprite defaultDishSprite;
        [SerializeField] private SpriteRenderer eatingDishRenderer;

        [Header("Table Unlock Settings (Phase 12 & Package 4)")]
        [SerializeField] private int tableIndex = 1;
        [SerializeField] private int unlockCost = 0;
        [SerializeField] private bool isTableUnlocked = true;
        [SerializeField] private SpriteRenderer linkedTableRenderer;
        [SerializeField] private GameObject tableLockSignRoot;
        [SerializeField] private SpriteRenderer tableLockSignBg;
        [SerializeField] private TMPro.TextMeshPro tableLockSignText;

        [Header("Table Decoration Settings (Package 4.3)")]
        [SerializeField] private int decorCost = 250;
        [SerializeField] private int decorTipBonus = 8;
        [SerializeField] private float decorPatienceBonus = 10f;
        [SerializeField] private bool isDecorPurchased = false;
        [SerializeField] private Sprite decorCenterpieceSprite;
        [SerializeField] private SpriteRenderer tableDecorRenderer;
        [SerializeField] private GameObject tableDecorSignRoot;
        [SerializeField] private SpriteRenderer tableDecorSignBg;
        [SerializeField] private TMPro.TextMeshPro tableDecorSignText;

        [Header("Order Inquiry & Thinking (Phase 13)")]
        [SerializeField] private float thinkingDuration = 1.65f;
        [SerializeField] private TMPro.TextMeshPro bubbleStatusText;

        [Header("Visual Components")]
        [SerializeField] private SpriteRenderer customerRenderer;
        [SerializeField] private GameObject orderBubble;
        [SerializeField] private SpriteRenderer patienceFillBar;
        [SerializeField] private SquashAndStretch2D squashFeedback;

        public static event Action<Customer2D> OnAnyCustomerArrived;
        public static event Action<Customer2D> OnAnyCustomerOrderTaken;
        public static event Action<Customer2D> OnAnyCustomerFurious;
        public static event Action<Customer2D, int> OnAnyCustomerLeftAngry;
        public static event Action OnAnyCustomerStateChanged;
        public static event Action<Customer2D, bool, int> OnAnyCustomerFinished;
        public static event Action<int> OnAnyTableUnlocked;

        public event Action<Customer2D, bool, int> OnCustomerFinished; // (customer, wasSatisfied, reward)

        private CustomerState state = CustomerState.EmptySeat;
        private CustomerMood currentMood = CustomerMood.Calm;
        private float currentPatience;
        private int currentSpeciesIndex;
        private bool isFirstSpawn = true;
        private bool isReservedByWaiter;

        private Vector3 baseLocalPosition;
        private Vector3 baseLocalScale = Vector3.one;
        private Vector3 bubbleBaseScale = Vector3.one;
        private Vector3 patienceFillBaseScale = Vector3.one;
        private Collider2D customerCollider;

        private float stateTimer;
        private float waitingToOrderElapsed;
        private float eatingTimer;
        private float nextBiteTimer;
        private float angrySteamTimer;
        private bool orderTakenByWaiter;

        private static Sprite s_cachedMenemenSprite;
        private static Sprite s_cachedBurgerSprite;
        private static Sprite s_cachedStewSprite;

        private const float WalkDistanceY = 2.3f;
        private const float ArriveDuration = 0.65f;
        private const float LeaveDuration = 0.80f;

        /// <summary>
        /// Red bar duration: 7s while WaitingToOrder (27s total: 12s Green + 8s Yellow + 7s Red), 12s while WaitingForFood.
        /// </summary>
        public float CurrentRedSeconds => state == CustomerState.WaitingToOrder ? 7f : 12f;

        /// <summary>
        /// Yellow bar duration: 8s while WaitingToOrder (27s total), 15s while WaitingForFood.
        /// </summary>
        public float CurrentYellowSeconds => state == CustomerState.WaitingToOrder ? 8f : 15f;

        /// <summary>
        /// Green bar duration:
        /// - WaitingToOrder: 12s (12s Green + 8s Yellow + 7s Red = 27s total before customer leaves if order is not taken).
        /// - WaitingForFood: 18s base + 5s per extra unlocked table + 12s bonus when the Robot Waiter took the order
        ///   + 8s extra cooking buffer for multi-ingredient pot dishes (SpaceMenemen & CosmicStew)!
        /// </summary>
        public float CurrentGreenSeconds
        {
            get
            {
                if (state == CustomerState.WaitingToOrder)
                {
                    return 12f;
                }

                if (state == CustomerState.WaitingForFood)
                {
                    int extraTables = Mathf.Max(0, GetUnlockedTableCount() - 1);
                    float waiterBonus = orderTakenByWaiter ? 12f : 0f;
                    float potDishBonus = (desiredDish == IngredientType.SpaceMenemen ||
                                          desiredDish == IngredientType.CosmicStew ||
                                          desiredDish == IngredientType.GalacticSouffle ||
                                          desiredDish == IngredientType.StarSundae)
                        ? 8f
                        : 0f;
                    return 18f + extraTables * 5f + waiterBonus + potDishBonus;
                }
                return 18f;
            }
        }

        private float EffectiveMaxPatience => CurrentGreenSeconds + CurrentYellowSeconds + CurrentRedSeconds;

        public float CurrentGreenRatioThreshold => (CurrentYellowSeconds + CurrentRedSeconds) / EffectiveMaxPatience;
        public float CurrentYellowRatioThreshold => CurrentRedSeconds / EffectiveMaxPatience;

        private static string ActiveTableKeyPrefix =>
            Managers.GameManager2D.IsSweetPlanetActive
                ? Managers.SaveDataManager2D.KeySweetTableUnlockedPrefix
                : Managers.SaveDataManager2D.KeyTableUnlockedPrefix;

        private static int GetUnlockedTableCount()
        {
            string prefix = ActiveTableKeyPrefix;
            int count = 1; // Table 1 is always unlocked (Max 3 customer tables in Dining Room)
            for (int i = 2; i <= 3; i++)
            {
                if (PlayerPrefs.GetInt(prefix + i, 0) == 1)
                {
                    count++;
                }
            }
            return count;
        }

        public CustomerState State => state;
        public CustomerMood Mood => currentMood;
        public IngredientType DesiredDish => desiredDish;
        public Sprite DishSprite => defaultDishSprite;
        public float PatienceRatio => EffectiveMaxPatience > 0f ? Mathf.Clamp01(currentPatience / EffectiveMaxPatience) : 1f;
        public float WaitingToOrderElapsed => waitingToOrderElapsed;
        public bool IsWaitingToOrder => isTableUnlocked && state == CustomerState.WaitingToOrder;
        public bool IsThinkingOrder => isTableUnlocked && state == CustomerState.ThinkingOrder;
        public bool IsWaitingForFood => isTableUnlocked && state == CustomerState.WaitingForFood;
        public bool IsReservedByWaiter => isReservedByWaiter;
        public bool IsTableUnlocked => isTableUnlocked;
        public bool IsDecorPurchased => isDecorPurchased;
        public bool IsPsychologicallyVisible => isTableUnlocked || IsPreviousTableUnlocked();
        public int TableIndex => tableIndex;
        public int UnlockCost => unlockCost;
        public int DecorCost => decorCost;

        public void SetReservedByWaiter(bool reserved)
        {
            isReservedByWaiter = reserved;
        }

        private bool IsPreviousTableUnlocked()
        {
            if (tableIndex >= 4) return false;
            if (tableIndex <= 2) return true; // Table 1 is always unlocked, so Table 2's lock is visible from the start
            return PlayerPrefs.GetInt(ActiveTableKeyPrefix + (tableIndex - 1), 0) == 1;
        }

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
            baseLocalScale = transform.localScale.sqrMagnitude > 0.01f ? transform.localScale : Vector3.one;
            customerCollider = GetComponent<Collider2D>();

            if (customerRenderer == null)
            {
                customerRenderer = GetComponent<SpriteRenderer>();
            }

            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            if (orderBubble != null)
            {
                bubbleBaseScale = orderBubble.transform.localScale.sqrMagnitude > 0.001f
                    ? orderBubble.transform.localScale
                    : new Vector3(1.08f, 1.08f, 1f);
            }

            if (patienceFillBar != null)
            {
                patienceFillBaseScale = patienceFillBar.transform.localScale.sqrMagnitude > 0.001f
                    ? patienceFillBar.transform.localScale
                    : new Vector3(7f, 1f, 1f);
            }

            EnsureEatingDishRenderer();
            EnsureSharedDishSpriteFallbacks();
            currentSpeciesIndex = initialSpeciesIndex;
            maxPatience = DefaultMaxPatience;

            // Section 2.2: Table 4 is removed and replaced by the Interplanetary Portal!
            if (tableIndex >= 4)
            {
                isTableUnlocked = false;
                if (linkedTableRenderer != null) linkedTableRenderer.gameObject.SetActive(false);
                if (tableLockSignRoot != null) tableLockSignRoot.SetActive(false);
                if (orderBubble != null) orderBubble.SetActive(false);
                SetPatienceBarVisible(false);
                if (customerCollider != null) customerCollider.enabled = false;
                if (customerRenderer != null) customerRenderer.enabled = false;
                gameObject.SetActive(false);
                return;
            }

            // Enforce sequential table unlock costs: Planet 1 (0 / 200 / 400), Planet 2 Sweet Planet (0 / 250 / 450)
            bool sweetPlanet = Managers.GameManager2D.IsSweetPlanetActive;
            if (tableIndex <= 1) unlockCost = 0;
            else if (tableIndex == 2) unlockCost = sweetPlanet ? 250 : 200;
            else if (tableIndex == 3) unlockCost = sweetPlanet ? 450 : 400;

            if (unlockCost <= 0 || tableIndex <= 1)
            {
                isTableUnlocked = true;
                PlayerPrefs.SetInt(ActiveTableKeyPrefix + 1, 1);
            }
            else
            {
                isTableUnlocked = PlayerPrefs.GetInt(ActiveTableKeyPrefix + tableIndex, 0) == 1;
            }

            isDecorPurchased = false;
            HideLegacyTableDecorVisuals();
        }

        private void Start()
        {
            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnDayStarted += HandleDayStarted;
                Managers.GameManager2D.Instance.OnCreditsChanged += HandleCreditsChanged;
            }

            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged += HandleWaiterHiredChanged;
            }

            OnAnyTableUnlocked += HandleAnyTableUnlocked;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            ApplyTableLockVisuals();
            EnterEmptySeatState(Mathf.Max(0.2f, initialArrivalDelay));
        }

        private void OnDestroy()
        {
            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnDayStarted -= HandleDayStarted;
                Managers.GameManager2D.Instance.OnCreditsChanged -= HandleCreditsChanged;
            }

            if (WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged -= HandleWaiterHiredChanged;
            }

            OnAnyTableUnlocked -= HandleAnyTableUnlocked;
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleWaiterHiredChanged(bool hired)
        {
            if (hired && state == CustomerState.WaitingForFood && !orderTakenByWaiter)
            {
                orderTakenByWaiter = true;
                currentPatience += 12f;
                UpdatePatienceVisual(PatienceRatio);
            }
        }

        private void HandleAnyTableUnlocked(int unlockedIndex)
        {
            if (isTableUnlocked && state == CustomerState.WaitingForFood)
            {
                // Newly unlocked table adds +5s to the Green food-waiting band!
                currentPatience += 5f;
                UpdatePatienceVisual(PatienceRatio);
            }
            if (!isTableUnlocked)
            {
                ApplyTableLockVisuals();
                if (customerCollider != null && state == CustomerState.EmptySeat)
                {
                    customerCollider.enabled = !isTableUnlocked && IsPreviousTableUnlocked();
                }
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            int credits = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.TotalCredits : 0;
            if (!isTableUnlocked)
            {
                RefreshTableLockSign(credits);
            }
            else
            {
                RefreshTableDecorSign(credits);
                if (bubbleStatusText != null && bubbleStatusText.gameObject.activeSelf)
                {
                    if (state == CustomerState.WaitingToOrder)
                    {
                        bubbleStatusText.text = LocalizationManager2D.Get("bubble.order_tap");
                    }
                    else if (state == CustomerState.ThinkingOrder)
                    {
                        bubbleStatusText.text = LocalizationManager2D.Get("bubble.thinking");
                    }
                }
            }
        }

        private void HandleCreditsChanged(int totalCredits, int delta)
        {
            if (!isTableUnlocked)
            {
                RefreshTableLockSign(totalCredits);
            }
            else if (!isDecorPurchased)
            {
                RefreshTableDecorSign(totalCredits);
            }
        }

        public bool TryUnlockTable()
        {
            if (tableIndex >= 4) return false;
            if (isTableUnlocked) return false;
            if (!IsPreviousTableUnlocked()) return false;
            if (Managers.GameManager2D.Instance == null) return false;

            if (!Managers.GameManager2D.Instance.TrySpendCredits(unlockCost))
            {
                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotReject();
                }

                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, -0.35f, 0f),
                    LocalizationManager2D.Format("fx.need_cr", unlockCost),
                    new Color(1f, 0.42f, 0.42f, 1f),
                    2.2f
                );
                return false;
            }

            isTableUnlocked = true;
            PlayerPrefs.SetInt(ActiveTableKeyPrefix + tableIndex, 1);
            PlayerPrefs.Save();

            ApplyTableLockVisuals();
            OnAnyTableUnlocked?.Invoke(tableIndex);
            OnAnyCustomerStateChanged?.Invoke();

            if (Managers.AdMobAndFirebaseManager2D.Instance != null)
            {
                Managers.AdMobAndFirebaseManager2D.Instance.LogEconomyMilestone("table_unlock", "Table_" + tableIndex, unlockCost);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCookComplete();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayDeliveryBurst(transform.position + new Vector3(0f, -1.0f, 0f));
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, -0.25f, 0f),
                LocalizationManager2D.Format("fx.table_unlocked", tableIndex),
                new Color(0.35f, 0.98f, 0.58f, 1f),
                3.0f
            );

            EnterEmptySeatState(0.6f);
            return true;
        }

        public bool TryPurchaseTableDecor()
        {
            if (!isTableUnlocked || isDecorPurchased) return false;
            if (Managers.GameManager2D.Instance == null) return false;

            if (!Managers.GameManager2D.Instance.TrySpendCredits(decorCost))
            {
                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotReject();
                }

                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, -1.55f, 0f),
                    LocalizationManager2D.Format("fx.need_cr", decorCost),
                    new Color(1f, 0.42f, 0.42f, 1f),
                    2.2f
                );
                return false;
            }

            isDecorPurchased = true;
            PlayerPrefs.SetInt(Managers.SaveDataManager2D.KeyTableDecorPrefix + tableIndex, 1);
            PlayerPrefs.Save();

            ApplyTableLockVisuals();

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCookComplete();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayDeliveryBurst(transform.position + new Vector3(0f, -1.0f, 0f));
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, -0.75f, 0f),
                LocalizationManager2D.Get("fx.decor_bought"),
                new Color(1f, 0.88f, 0.32f, 1f),
                3.0f
            );

            return true;
        }

        private void HideLegacyTableDecorVisuals()
        {
            Transform existingDecor = transform.Find("TableDecorVisual");
            if (existingDecor != null) existingDecor.gameObject.SetActive(false);

            Transform existingSign = transform.Find("TableDecorBuySign");
            if (existingSign != null) existingSign.gameObject.SetActive(false);
        }

        private void ApplyTableLockVisuals()
        {
            bool previousUnlocked = IsPreviousTableUnlocked();
            int credits = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.TotalCredits : 0;

            if (linkedTableRenderer != null)
            {
                // Psychological Lock: hide the table completely if the previous table is not unlocked yet!
                linkedTableRenderer.enabled = isTableUnlocked || previousUnlocked;
                linkedTableRenderer.color = isTableUnlocked
                    ? Color.white
                    : new Color(0.55f, 0.50f, 0.66f, 0.65f);
            }

            if (tableLockSignRoot != null)
            {
                tableLockSignRoot.SetActive(!isTableUnlocked && previousUnlocked);
                EnsureCoinIconOnSign(tableLockSignRoot.transform, new Vector3(0.92f, -0.18f, 0f), 0.42f);
            }

            HideLegacyTableDecorVisuals();

            if (!isTableUnlocked && previousUnlocked)
            {
                RefreshTableLockSign(credits);
            }
        }

        private static void EnsureCoinIconOnSign(Transform signRoot, Vector3 localPos, float scale)
        {
            if (signRoot == null) return;
            Transform coinTr = signRoot.Find("CoinIcon");
            SpriteRenderer sr;
            if (coinTr != null)
            {
                sr = coinTr.GetComponent<SpriteRenderer>();
            }
            else
            {
                GameObject go = new GameObject("CoinIcon");
                go.transform.SetParent(signRoot, false);
                coinTr = go.transform;
                sr = go.AddComponent<SpriteRenderer>();
            }
            coinTr.localPosition = localPos;
            coinTr.localScale = new Vector3(scale, scale, 1f);
            sr.sprite = UI.FloatingText2D.GetOrCreateStarGoldCoinSprite();
            sr.sortingOrder = 28;
        }

        private void RefreshTableDecorSign(int currentCredits)
        {
        }

        private void RefreshTableLockSign(int currentCredits)
        {
            if (tableLockSignRoot == null) return;

            bool canAfford = currentCredits >= unlockCost;
            if (tableLockSignBg != null)
            {
                tableLockSignBg.color = canAfford
                    ? new Color(0.18f, 0.48f, 0.30f, 0.96f)
                    : new Color(0.18f, 0.14f, 0.26f, 0.94f);
            }

            if (tableLockSignText != null)
            {
                tableLockSignText.text = canAfford
                    ? LocalizationManager2D.Format("sign.table_buy", tableIndex, unlockCost)
                    : LocalizationManager2D.Format("sign.table_locked", tableIndex, unlockCost);
                tableLockSignText.color = canAfford
                    ? new Color(0.65f, 1.0f, 0.78f, 1f)
                    : new Color(0.95f, 0.88f, 0.72f, 0.95f);
            }
        }

        private void HandleDayStarted(int newDay)
        {
            isFirstSpawn = true;
            currentSpeciesIndex = initialSpeciesIndex;
            EnterEmptySeatState(Mathf.Max(0.2f, initialArrivalDelay));
        }

        private void EnsureEatingDishRenderer()
        {
            if (eatingDishRenderer == null)
            {
                Transform existing = transform.Find("EatingDishVisual");
                if (existing != null)
                {
                    eatingDishRenderer = existing.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject dishGo = new GameObject("EatingDishVisual");
                    dishGo.transform.SetParent(transform, false);
                    dishGo.transform.localPosition = new Vector3(0f, -0.82f, 0f);
                    eatingDishRenderer = dishGo.AddComponent<SpriteRenderer>();
                    eatingDishRenderer.sortingOrder = customerRenderer != null ? customerRenderer.sortingOrder + 4 : 15;
                }
            }

            if (eatingDishRenderer != null)
            {
                if (defaultDishSprite != null && eatingDishRenderer.sprite == null)
                {
                    eatingDishRenderer.sprite = defaultDishSprite;
                }
                eatingDishRenderer.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f ||
                (Managers.GameManager2D.Instance != null &&
                 Managers.GameManager2D.Instance.State != Managers.GamePlayState.Playing))
            {
                return;
            }

            switch (state)
            {
                case CustomerState.EmptySeat:
                    UpdateEmptySeat();
                    break;

                case CustomerState.Arriving:
                    UpdateArriving();
                    break;

                case CustomerState.WaitingToOrder:
                    UpdateWaitingToOrder();
                    break;

                case CustomerState.ThinkingOrder:
                    UpdateThinkingOrder();
                    break;

                case CustomerState.WaitingForFood:
                    UpdatePatienceAndMood();
                    break;

                case CustomerState.Eating:
                    UpdateEatingAnimation();
                    break;

                case CustomerState.SatisfiedLeaving:
                case CustomerState.AngryLeaving:
                    UpdateLeavingAnimation();
                    break;
            }
        }

        private void EnterEmptySeatState(float delayBeforeNextArrival)
        {
            state = CustomerState.EmptySeat;
            stateTimer = delayBeforeNextArrival;
            isReservedByWaiter = false;

            // Keep collider enabled when locked ONLY if the previous table is unlocked (Psychological Lock)
            if (customerCollider != null) customerCollider.enabled = !isTableUnlocked && IsPreviousTableUnlocked();
            if (customerRenderer != null) customerRenderer.enabled = false;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (eatingDishRenderer != null) eatingDishRenderer.gameObject.SetActive(false);
            SetPatienceBarVisible(false);

            OnAnyCustomerStateChanged?.Invoke();
        }

        private void UpdateEmptySeat()
        {
            if (!isTableUnlocked)
            {
                if (tableLockSignRoot != null)
                {
                    int credits = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.TotalCredits : 0;
                    if (credits >= unlockCost)
                    {
                        float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
                        tableLockSignRoot.transform.localScale = new Vector3(pulse, pulse, 1f);
                    }
                    else
                    {
                        tableLockSignRoot.transform.localScale = Vector3.one;
                    }
                }
                return;
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                BeginArrival();
            }
        }

        private void BeginArrival()
        {
            state = CustomerState.Arriving;
            stateTimer = 0f;
            currentMood = CustomerMood.Calm;
            currentPatience = maxPatience;
            angrySteamTimer = 0f;

            if (customerRenderer != null)
            {
                customerRenderer.enabled = true;
                customerRenderer.color = new Color(1f, 1f, 1f, 0.2f);

                if (alienSpeciesSprites != null && alienSpeciesSprites.Length > 0)
                {
                    if (!isFirstSpawn)
                    {
                        currentSpeciesIndex = (currentSpeciesIndex + 1) % alienSpeciesSprites.Length;
                    }
                    else
                    {
                        currentSpeciesIndex = Mathf.Clamp(initialSpeciesIndex, 0, alienSpeciesSprites.Length - 1);
                        isFirstSpawn = false;
                    }

                    Sprite chosen = alienSpeciesSprites[currentSpeciesIndex];
                    if (chosen != null)
                    {
                        customerRenderer.sprite = chosen;
                    }
                }
            }

            transform.localPosition = baseLocalPosition + new Vector3(0f, -WalkDistanceY, 0f);
            transform.localScale = baseLocalScale * 0.75f;
            transform.localRotation = Quaternion.identity;

            if (orderBubble != null) orderBubble.SetActive(false);
            if (eatingDishRenderer != null) eatingDishRenderer.gameObject.SetActive(false);
            SetPatienceBarVisible(false);
        }

        private void UpdateArriving()
        {
            stateTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stateTimer / ArriveDuration);
            float smoothT = t * t * (3f - 2f * t);

            Vector3 startPos = baseLocalPosition + new Vector3(0f, -WalkDistanceY, 0f);
            float walkBob = Mathf.Sin(t * Mathf.PI * 4f) * 0.12f;
            transform.localPosition = Vector3.Lerp(startPos, baseLocalPosition, smoothT) + new Vector3(0f, Mathf.Abs(walkBob), 0f);
            transform.localScale = Vector3.Lerp(baseLocalScale * 0.75f, baseLocalScale, smoothT);
            transform.localRotation = Quaternion.Euler(0f, 0f, walkBob * 35f);

            if (customerRenderer != null)
            {
                customerRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.2f, 1f, smoothT));
            }

            if (t >= 1f)
            {
                CompleteArrivalAndSit();
            }
        }

        private void EnsureSharedDishSpriteFallbacks()
        {
            if (menemenSprite != null && s_cachedMenemenSprite == null) s_cachedMenemenSprite = menemenSprite;
            if (burgerSprite != null && s_cachedBurgerSprite == null) s_cachedBurgerSprite = burgerSprite;
            if (stewSprite != null && s_cachedStewSprite == null) s_cachedStewSprite = stewSprite;

            if (menemenSprite == null || burgerSprite == null || stewSprite == null)
            {
                var allCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
                for (int i = 0; i < allCustomers.Length; i++)
                {
                    var other = allCustomers[i];
                    if (other == null) continue;
                    if (s_cachedMenemenSprite == null && other.menemenSprite != null) s_cachedMenemenSprite = other.menemenSprite;
                    if (s_cachedBurgerSprite == null && other.burgerSprite != null) s_cachedBurgerSprite = other.burgerSprite;
                    if (s_cachedStewSprite == null && other.stewSprite != null) s_cachedStewSprite = other.stewSprite;
                }

                if (menemenSprite == null) menemenSprite = s_cachedMenemenSprite;
                if (burgerSprite == null) burgerSprite = s_cachedBurgerSprite;
                if (stewSprite == null) stewSprite = s_cachedStewSprite;
            }
        }

        private Sprite GetSpriteForDish(IngredientType dish)
        {
            if (UI.SweetPlanetSprites2D.IsSweetPlanetDish(dish))
            {
                Sprite sweetSpr = UI.SweetPlanetSprites2D.GetOrCreateSprite(dish);
                if (sweetSpr != null) return sweetSpr;
            }

            EnsureSharedDishSpriteFallbacks();
            switch (dish)
            {
                case IngredientType.SpaceBurger:
                    return burgerSprite != null ? burgerSprite : (s_cachedBurgerSprite != null ? s_cachedBurgerSprite : defaultDishSprite);
                case IngredientType.SpaceMenemen:
                    return menemenSprite != null ? menemenSprite : (s_cachedMenemenSprite != null ? s_cachedMenemenSprite : defaultDishSprite);
                case IngredientType.CosmicStew:
                    return stewSprite != null ? stewSprite : (s_cachedStewSprite != null ? s_cachedStewSprite : defaultDishSprite);
                default:
                    return defaultDishSprite;
            }
        }

        private void CompleteArrivalAndSit()
        {
            state = CustomerState.WaitingToOrder;
            stateTimer = 0f;
            waitingToOrderElapsed = 0f;
            orderTakenByWaiter = false;
            currentMood = CustomerMood.Calm;
            currentPatience = EffectiveMaxPatience;
            isReservedByWaiter = false;

            // Pre-select the dish this alien will order ONLY from dishes unlocked by the player! (Package 4.2)
            IngredientType chosenDish = Managers.GameManager2D.IsSweetPlanetActive
                ? IngredientType.CosmicWaffle
                : IngredientType.SpaceBurger;

            if (Managers.GameManager2D.Instance != null)
            {
                var unlockedList = Managers.GameManager2D.Instance.GetUnlockedDishes();
                if (unlockedList != null && unlockedList.Count > 0)
                {
                    chosenDish = unlockedList[UnityEngine.Random.Range(0, unlockedList.Count)];
                }
            }

            // If in an Online 1v1 Duel with deterministic order seed, let OnlineSessionManager2D synchronize fair orders!
            if (Managers.OnlineSessionManager2D.Instance != null &&
                Managers.OnlineSessionManager2D.Instance.IsActiveOnlineSession &&
                Managers.OnlineSessionManager2D.Instance.CurrentMode == Managers.OnlineGameMode.Duel1v1)
            {
                chosenDish = Managers.OnlineSessionManager2D.Instance.GetNextDeterministicDuelDish(tableIndex, chosenDish);
            }

            desiredDish = chosenDish;
            switch (desiredDish)
            {
                case IngredientType.SpaceBurger:
                    creditReward = 20;
                    break;
                case IngredientType.SpaceMenemen:
                    creditReward = 35;
                    break;
                case IngredientType.CosmicStew:
                    creditReward = 50;
                    break;
                case IngredientType.CosmicWaffle:
                    creditReward = 25;
                    break;
                case IngredientType.GalacticSouffle:
                    creditReward = 42;
                    break;
                case IngredientType.StarSundae:
                    creditReward = 60;
                    break;
            }
            Sprite chosenDishSprite = GetSpriteForDish(desiredDish);
            if (chosenDishSprite != null)
            {
                defaultDishSprite = chosenDishSprite;
            }

            transform.localPosition = baseLocalPosition;
            transform.localScale = baseLocalScale;
            transform.localRotation = Quaternion.identity;

            if (customerCollider != null) customerCollider.enabled = true;
            if (customerRenderer != null) customerRenderer.color = Color.white;

            EnsureBubbleStatusText();
            if (orderBubble != null)
            {
                orderBubble.SetActive(true);
                orderBubble.transform.localScale = bubbleBaseScale;

                var iconTr = orderBubble.transform.Find("DishIcon");
                if (iconTr != null)
                {
                    iconTr.gameObject.SetActive(false);
                }
            }

            if (bubbleStatusText != null)
            {
                bubbleStatusText.gameObject.SetActive(true);
                bubbleStatusText.text = LocalizationManager2D.Get("bubble.order_tap");
                bubbleStatusText.color = new Color(0.22f, 0.14f, 0.30f, 1f);
            }

            SetPatienceBarVisible(true);
            UpdatePatienceVisual(1f);

            if (squashFeedback != null)
            {
                squashFeedback.SetBaseScale(baseLocalScale);
                squashFeedback.TriggerSquash(0.75f);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCustomerArrive();
            }

            OnAnyCustomerArrived?.Invoke(this);
            OnAnyCustomerStateChanged?.Invoke();
        }

        private void EnsureBubbleStatusText()
        {
            if (orderBubble == null) return;
            if (bubbleStatusText == null)
            {
                var existing = orderBubble.transform.Find("BubbleStatusText");
                if (existing != null)
                {
                    bubbleStatusText = existing.GetComponent<TMPro.TextMeshPro>();
                }
                else
                {
                    var go = new GameObject("BubbleStatusText");
                    go.transform.SetParent(orderBubble.transform, false);
                    bubbleStatusText = go.AddComponent<TMPro.TextMeshPro>();
                    bubbleStatusText.fontSize = 1.62f;
                    bubbleStatusText.fontStyle = TMPro.FontStyles.Bold;
                    bubbleStatusText.alignment = TMPro.TextAlignmentOptions.Center;
                    bubbleStatusText.color = new Color(0.22f, 0.14f, 0.30f, 1f);
                    bubbleStatusText.sortingOrder = 25;
                    bubbleStatusText.rectTransform.localPosition = Vector3.zero;
                    bubbleStatusText.rectTransform.localScale = Vector3.one;
                    bubbleStatusText.rectTransform.sizeDelta = new Vector2(1.8f, 1.1f);
                }
            }
            if (bubbleStatusText != null)
            {
                bubbleStatusText.fontSize = 1.62f;
            }
        }

        private void UpdateWaitingToOrder()
        {
            waitingToOrderElapsed += Time.deltaTime;
            currentPatience -= Time.deltaTime;
            float ratio = Mathf.Clamp01(currentPatience / EffectiveMaxPatience);
            UpdatePatienceVisual(ratio);

            CustomerMood newMood = CustomerMood.Calm;
            if (ratio < CurrentYellowRatioThreshold)
            {
                newMood = CustomerMood.Furious;
            }
            else if (ratio < CurrentGreenRatioThreshold)
            {
                newMood = CustomerMood.Impatient;
            }

            if (newMood != currentMood)
            {
                OnMoodTransition(newMood);
            }

            float t = Time.time + initialSpeciesIndex * 1.5f;
            float pulse = 1f + Mathf.Sin(t * 5.5f) * 0.08f;
            if (orderBubble != null)
            {
                orderBubble.transform.localScale = bubbleBaseScale * pulse;
            }
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.2f) * 2.5f);

            if (currentPatience <= 0f)
            {
                LeaveAngry();
            }
        }

        /// <summary>
        /// Initiates the customer's thinking phase when tapped by the player or visited by the hired Waiter.
        /// </summary>
        public bool TryTakeOrder(bool askedByWaiter = false)
        {
            if (!isTableUnlocked || state != CustomerState.WaitingToOrder) return false;

            orderTakenByWaiter = askedByWaiter;
            state = CustomerState.ThinkingOrder;
            stateTimer = 0f;

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.65f);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayButtonClick();
            }

            EnsureBubbleStatusText();
            if (bubbleStatusText != null)
            {
                bubbleStatusText.gameObject.SetActive(true);
                bubbleStatusText.text = LocalizationManager2D.Get("bubble.thinking");
                bubbleStatusText.color = new Color(0.45f, 0.28f, 0.12f, 1f);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.25f, 0f),
                askedByWaiter ? LocalizationManager2D.Get("fx.waiter_ask") : LocalizationManager2D.Get("fx.thinking"),
                new Color(0.98f, 0.88f, 0.45f, 1f),
                2.3f
            );

            OnAnyCustomerStateChanged?.Invoke();
            return true;
        }

        private void UpdateThinkingOrder()
        {
            stateTimer += Time.deltaTime;
            float sway = Mathf.Sin(stateTimer * 12f) * 7.5f;
            transform.localRotation = Quaternion.Euler(0f, 0f, sway);

            if (orderBubble != null)
            {
                float bScale = 1f + Mathf.Sin(stateTimer * 14f) * 0.09f;
                orderBubble.transform.localScale = bubbleBaseScale * bScale;
            }

            if (stateTimer >= Mathf.Max(0.4f, thinkingDuration))
            {
                CompleteThinkingAndRevealOrder();
            }
        }

        private void CompleteThinkingAndRevealOrder()
        {
            state = CustomerState.WaitingForFood;
            currentMood = CustomerMood.Calm;
            currentPatience = EffectiveMaxPatience;
            transform.localRotation = Quaternion.identity;

            if (bubbleStatusText != null)
            {
                bubbleStatusText.gameObject.SetActive(false);
            }

            if (orderBubble != null)
            {
                orderBubble.SetActive(true);
                orderBubble.transform.localScale = bubbleBaseScale;

                Sprite resolvedSprite = GetSpriteForDish(desiredDish);
                if (resolvedSprite != null)
                {
                    defaultDishSprite = resolvedSprite;
                }

                var iconTr = orderBubble.transform.Find("DishIcon");
                if (iconTr != null)
                {
                    iconTr.gameObject.SetActive(true);
                    if (iconTr.TryGetComponent<SpriteRenderer>(out var iconSr) && defaultDishSprite != null)
                    {
                        iconSr.sprite = defaultDishSprite;
                    }
                }
            }

            UpdatePatienceVisual(1f);

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.85f);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCustomerArrive();
            }

            string dishShort = LocalizationManager2D.GetDishShortName(desiredDish);
            string dishLabel = LocalizationManager2D.Format("fx.order_please", dishShort);

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.35f, 0f),
                dishLabel,
                new Color(0.55f, 0.98f, 0.72f, 1f),
                2.6f
            );

            OnAnyCustomerOrderTaken?.Invoke(this);
            OnAnyCustomerStateChanged?.Invoke();
        }

        public void ResetCustomer()
        {
            BeginArrival();
        }

        private void SetPatienceBarVisible(bool visible)
        {
            if (patienceFillBar != null)
            {
                patienceFillBar.gameObject.SetActive(visible);
                Transform bg = transform.Find("PatienceBar_Bg");
                if (bg != null) bg.gameObject.SetActive(visible);
            }
        }

        private void UpdatePatienceAndMood()
        {
            currentPatience -= Time.deltaTime;
            float ratio = Mathf.Clamp01(currentPatience / EffectiveMaxPatience);
            UpdatePatienceVisual(ratio);

            CustomerMood newMood = CustomerMood.Calm;
            if (ratio < CurrentYellowRatioThreshold)
            {
                newMood = CustomerMood.Furious;
            }
            else if (ratio < CurrentGreenRatioThreshold)
            {
                newMood = CustomerMood.Impatient;
            }

            if (newMood != currentMood)
            {
                OnMoodTransition(newMood);
            }

            AnimateWaitingMood(ratio);

            if (currentPatience <= 0f)
            {
                LeaveAngry();
            }
        }

        private void OnMoodTransition(CustomerMood newMood)
        {
            currentMood = newMood;

            if (newMood == CustomerMood.Impatient)
            {
                if (squashFeedback != null) squashFeedback.TriggerSquash(0.65f);
                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 1.25f, 0f),
                    LocalizationManager2D.Get("fx.waiting"),
                    new Color(1f, 0.82f, 0.28f, 1f),
                    2.6f
                );
            }
            else if (newMood == CustomerMood.Furious)
            {
                if (squashFeedback != null) squashFeedback.TriggerSquash(1.1f);
                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotReject();
                }
                if (Managers.VFXManager2D.Instance != null)
                {
                    Managers.VFXManager2D.Instance.PlayChopBurst(
                        transform.position + new Vector3(0f, 0.7f, 0f),
                        new Color(1f, 0.25f, 0.2f, 1f)
                    );
                }
                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 1.35f, 0f),
                    LocalizationManager2D.Get("fx.hurry"),
                    new Color(1f, 0.32f, 0.28f, 1f),
                    3.0f
                );
                OnAnyCustomerFurious?.Invoke(this);
            }

            OnAnyCustomerStateChanged?.Invoke();
        }

        private void AnimateWaitingMood(float ratio)
        {
            float t = Time.time + initialSpeciesIndex * 1.7f;

            if (currentMood == CustomerMood.Calm)
            {
                float breath = Mathf.Sin(t * 2.8f) * 0.025f;
                transform.localPosition = baseLocalPosition;
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.6f) * 1.5f);
                if (customerRenderer != null)
                {
                    customerRenderer.color = Color.white;
                }
                if (orderBubble != null)
                {
                    orderBubble.transform.localScale = bubbleBaseScale * (1f + breath);
                }
            }
            else if (currentMood == CustomerMood.Impatient)
            {
                float swayX = Mathf.Sin(t * 14f) * 0.032f;
                transform.localPosition = baseLocalPosition + new Vector3(swayX, 0f, 0f);
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 10f) * 3.5f);

                if (customerRenderer != null)
                {
                    float pulse = (Mathf.Sin(t * 6f) + 1f) * 0.5f;
                    customerRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.78f, 0.48f, 1f), 0.35f + pulse * 0.2f);
                }

                if (orderBubble != null)
                {
                    float bPulse = 1f + Mathf.Sin(t * 8f) * 0.08f;
                    orderBubble.transform.localScale = bubbleBaseScale * bPulse;
                }
            }
            else if (currentMood == CustomerMood.Furious)
            {
                float shakeX = Mathf.Sin(t * 42f) * 0.068f;
                float shakeY = Mathf.Cos(t * 36f) * 0.032f;
                transform.localPosition = baseLocalPosition + new Vector3(shakeX, shakeY, 0f);
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 26f) * 6.5f);

                if (customerRenderer != null)
                {
                    float flash = (Mathf.Sin(t * 14f) + 1f) * 0.5f;
                    customerRenderer.color = Color.Lerp(
                        new Color(1f, 0.65f, 0.65f, 1f),
                        new Color(1f, 0.28f, 0.28f, 1f),
                        flash
                    );
                }

                if (orderBubble != null)
                {
                    float bPulse = 1f + Mathf.Sin(t * 15f) * 0.14f;
                    orderBubble.transform.localScale = bubbleBaseScale * bPulse;
                }

                angrySteamTimer += Time.deltaTime;
                if (angrySteamTimer >= 1.15f)
                {
                    angrySteamTimer = 0f;
                    if (Managers.VFXManager2D.Instance != null)
                    {
                        Managers.VFXManager2D.Instance.PlayChopBurst(
                            transform.position + new Vector3(0f, 0.65f, 0f),
                            new Color(1f, 0.25f, 0.2f, 0.9f)
                        );
                    }
                }
            }
        }

        private void UpdatePatienceVisual(float ratio)
        {
            if (patienceFillBar != null)
            {
                patienceFillBar.transform.localScale = new Vector3(
                    patienceFillBaseScale.x * ratio,
                    patienceFillBaseScale.y,
                    patienceFillBaseScale.z
                );

                // Dynamic Green / Yellow / Red bands (18s + 5s*extraTables Green, 15s + 5s*waiter Yellow, 12s Red)
                if (ratio >= CurrentGreenRatioThreshold)
                {
                    patienceFillBar.color = new Color(0.22f, 0.92f, 0.38f, 1f);
                }
                else if (ratio >= CurrentYellowRatioThreshold)
                {
                    patienceFillBar.color = new Color(1.0f, 0.82f, 0.16f, 1f);
                }
                else
                {
                    patienceFillBar.color = new Color(0.96f, 0.22f, 0.20f, 1f);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleDishTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleDishTrigger(other);
        }

        private void HandleDishTrigger(Collider2D other)
        {
            if (state != CustomerState.WaitingForFood) return;

            // If the Robot Waiter has already claimed a dish and is walking to this customer,
            // prevent simultaneous player delivery (fixes duplicate/fake delivery race condition!)
            if (isReservedByWaiter) return;

            if (other.TryGetComponent<IngredientItem2D>(out var dish))
            {
                if (dish.Type == desiredDish)
                {
                    // Only accept when the player has deliberately dragged and released the dish onto the customer/table (like TrashRecycler)
                    if (dish.Draggable != null && dish.Draggable.CanDockIntoStation)
                    {
                        dish.Draggable.ConsumeStationDock();
                        ReceiveDish(dish);
                    }
                }
            }
        }

        public void FulfillFromKitchen()
        {
            if (state != CustomerState.WaitingForFood) return;
            BeginEatingSequence(defaultDishSprite, isWaiterDelivery: false);
        }

        /// <summary>
        /// Called by the Robot Waiter upon reaching the table with an already-claimed dish.
        /// Completes the order without removing a second dish from readyDishes.
        /// </summary>
        public void FulfillFromWaiter()
        {
            if (state != CustomerState.WaitingForFood) return;
            isReservedByWaiter = false;
            BeginEatingSequence(defaultDishSprite, isWaiterDelivery: true);
        }

        /// <summary>
        /// Legacy care method (no longer called automatically during Waiter patrol so patience drains naturally).
        /// </summary>
        public void AddWaiterCareBonus(float bonusSeconds = 8f)
        {
            if (state != CustomerState.WaitingForFood) return;

            currentPatience = Mathf.Min(EffectiveMaxPatience, currentPatience + bonusSeconds);
            float ratio = Mathf.Clamp01(currentPatience / EffectiveMaxPatience);
            UpdatePatienceVisual(ratio);

            if (ratio >= GreenRatioThreshold) currentMood = CustomerMood.Calm;
            else if (ratio >= YellowRatioThreshold) currentMood = CustomerMood.Impatient;

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.55f);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.15f, 0f),
                LocalizationManager2D.Get("fx.waiter_care"),
                new Color(0.55f, 0.96f, 1f, 1f),
                2.4f
            );

            OnAnyCustomerStateChanged?.Invoke();
        }

        private void ReceiveDish(IngredientItem2D dish)
        {
            Sprite servedSprite = defaultDishSprite;
            if (dish != null && dish.TryGetComponent<SpriteRenderer>(out var dishSr) && dishSr.sprite != null)
            {
                servedSprite = dishSr.sprite;
            }

            if (dish != null)
            {
                if (Managers.ObjectPoolManager2D.Instance != null)
                {
                    Managers.ObjectPoolManager2D.Instance.Despawn(dish);
                }
                else
                {
                    Destroy(dish.gameObject);
                }
            }

            BeginEatingSequence(servedSprite, isWaiterDelivery: false);
        }

        private void BeginEatingSequence(Sprite servedSprite, bool isWaiterDelivery = false)
        {
            float maxPat = EffectiveMaxPatience;
            float patienceRatio = maxPat > 0f ? Mathf.Clamp01(currentPatience / maxPat) : 1f;
            // Map the customer's dynamic Green/Yellow/Red band to the tip tier (Green -> >= 0.75f, Yellow -> 0.45f, Red -> 0.10f)
            float tipBandScore = 0.10f;
            if (patienceRatio >= CurrentGreenRatioThreshold)
            {
                tipBandScore = 0.85f; // Green band (+10 Gold)
            }
            else if (patienceRatio >= CurrentYellowRatioThreshold)
            {
                tipBandScore = 0.45f; // Yellow band (+5 Gold)
            }
            state = CustomerState.Eating;
            currentMood = CustomerMood.Calm;
            isReservedByWaiter = false;
            eatingTimer = 0f;
            nextBiteTimer = 0.15f;

            if (customerCollider != null) customerCollider.enabled = false;

            transform.localPosition = baseLocalPosition;
            transform.localRotation = Quaternion.identity;

            if (customerRenderer != null)
            {
                customerRenderer.color = Color.white;
            }

            if (orderBubble != null)
            {
                orderBubble.SetActive(false);
            }
            SetPatienceBarVisible(false);

            EnsureEatingDishRenderer();
            if (eatingDishRenderer != null)
            {
                if (servedSprite != null)
                {
                    eatingDishRenderer.sprite = servedSprite;
                }
                eatingDishRenderer.transform.localPosition = new Vector3(0f, -0.82f, 0f);
                eatingDishRenderer.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                eatingDishRenderer.gameObject.SetActive(true);
            }

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.15f);
            }

            int totalEarned = creditReward;
            if (Managers.GameManager2D.Instance != null)
            {
                totalEarned = Managers.GameManager2D.Instance.AwardOrderDelivery(
                    creditReward,
                    tipBandScore,
                    transform.position + new Vector3(0f, 1.45f, 0f),
                    0
                );
            }

            if (Managers.ServiceOrderManager2D.Instance != null)
            {
                if (isWaiterDelivery)
                {
                    Managers.ServiceOrderManager2D.Instance.RecordWaiterServed();
                }
                else
                {
                    Managers.ServiceOrderManager2D.Instance.CustomerServed(desiredDish, totalEarned);
                }
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCashRegister();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayDeliveryBurst(transform.position);
            }

            OnAnyCustomerStateChanged?.Invoke();
        }

        private void UpdateEatingAnimation()
        {
            eatingTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(eatingTimer / Mathf.Max(0.5f, eatingDuration));

            float chewWave = Mathf.Sin(eatingTimer * 20f);
            float scaleX = baseLocalScale.x * (1f + chewWave * 0.085f);
            float scaleY = baseLocalScale.y * (1f - chewWave * 0.085f);
            transform.localScale = new Vector3(scaleX, scaleY, baseLocalScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(eatingTimer * 10f) * 5.5f);
            transform.localPosition = baseLocalPosition + new Vector3(0f, Mathf.Abs(chewWave) * 0.06f, 0f);

            if (eatingDishRenderer != null)
            {
                float dishScale = Mathf.Lerp(0.85f, 0.15f, progress);
                float dishWiggle = Mathf.Sin(eatingTimer * 24f) * 8f;
                eatingDishRenderer.transform.localScale = new Vector3(dishScale, dishScale, 1f);
                eatingDishRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, dishWiggle);
            }

            nextBiteTimer -= Time.deltaTime;
            if (nextBiteTimer <= 0f && progress < 0.90f)
            {
                nextBiteTimer = 0.72f;

                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayChomp();
                }

                Vector3 dishWorldPos = eatingDishRenderer != null
                    ? eatingDishRenderer.transform.position
                    : transform.position + new Vector3(0f, -0.7f, 0f);

                if (Managers.VFXManager2D.Instance != null)
                {
                    Managers.VFXManager2D.Instance.PlayChopBurst(
                        dishWorldPos,
                        new Color(1f, 0.78f, 0.22f, 1f)
                    );
                }

                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 0.95f, 0f),
                    LocalizationManager2D.Get("fx.nom"),
                    new Color(0.55f, 1f, 0.68f, 1f),
                    2.5f
                );
            }

            if (eatingTimer >= eatingDuration)
            {
                LeaveHappy();
            }
        }

        private void LeaveHappy()
        {
            state = CustomerState.SatisfiedLeaving;
            stateTimer = 0f;

            transform.localScale = baseLocalScale;
            transform.localRotation = Quaternion.identity;
            transform.localPosition = baseLocalPosition;

            if (eatingDishRenderer != null)
            {
                eatingDishRenderer.gameObject.SetActive(false);
            }

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 1.15f, 0f),
                LocalizationManager2D.Get("fx.delicious"),
                new Color(1f, 0.55f, 0.85f, 1f),
                2.8f
            );

            OnCustomerFinished?.Invoke(this, true, creditReward);
            OnAnyCustomerFinished?.Invoke(this, true, creditReward);
            OnAnyCustomerStateChanged?.Invoke();
        }

        private void LeaveAngry()
        {
            state = CustomerState.AngryLeaving;
            stateTimer = 0f;

            if (customerCollider != null) customerCollider.enabled = false;

            transform.localScale = baseLocalScale;
            transform.localRotation = Quaternion.identity;
            transform.localPosition = baseLocalPosition;

            if (orderBubble != null) orderBubble.SetActive(false);
            if (eatingDishRenderer != null) eatingDishRenderer.gameObject.SetActive(false);
            SetPatienceBarVisible(false);

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCustomerAngry();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayChopBurst(
                    transform.position + new Vector3(0f, 0.5f, 0f),
                    new Color(1f, 0.22f, 0.2f, 1f)
                );
            }

            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.ApplyAngryCustomerPenalty(
                    angryLeavePenalty,
                    transform.position + new Vector3(0f, 1.35f, 0f)
                );
            }

            OnCustomerFinished?.Invoke(this, false, -angryLeavePenalty);
            OnAnyCustomerFinished?.Invoke(this, false, -angryLeavePenalty);
            OnAnyCustomerLeftAngry?.Invoke(this, angryLeavePenalty);
            OnAnyCustomerStateChanged?.Invoke();
        }

        private void UpdateLeavingAnimation()
        {
            stateTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stateTimer / LeaveDuration);
            float smoothT = t * t;

            Vector3 exitPos = baseLocalPosition + new Vector3(0f, -WalkDistanceY, 0f);
            float stepWobble = Mathf.Sin(t * Mathf.PI * 5f) * 0.14f;
            transform.localPosition = Vector3.Lerp(baseLocalPosition, exitPos, smoothT) + new Vector3(stepWobble, 0f, 0f);
            transform.localScale = Vector3.Lerp(baseLocalScale, baseLocalScale * 0.65f, smoothT);
            transform.localRotation = Quaternion.Euler(0f, 0f, stepWobble * 45f);

            if (customerRenderer != null)
            {
                Color baseCol = state == CustomerState.AngryLeaving
                    ? new Color(1f, 0.35f, 0.35f, 1f)
                    : Color.white;
                customerRenderer.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - smoothT);
            }

            if (t >= 1f)
            {
                float delay = state == CustomerState.AngryLeaving ? nextCustomerDelay + 1.5f : nextCustomerDelay;
                EnterEmptySeatState(delay);
            }
        }
    }
}

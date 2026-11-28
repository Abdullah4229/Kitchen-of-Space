using System;
using UnityEngine;
using SpaceKitchen.UI;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Managers
{
    public enum GamePlayState
    {
        Playing = 0,
        DaySummary = 1,
        Paused = 2
    }

    /// <summary>
    /// Central coordinator for Space Kitchen economy, credits, speed-based tips, and daily shift cycles.
    /// Also owns the global pause state used by the Main Menu / Settings overlay (Time.timeScale = 0).
    /// </summary>
    [DisallowMultipleComponent]
    public class GameManager2D : MonoBehaviour
    {
        public static GameManager2D Instance { get; private set; }

        private const string PrefsKeyCredits = SaveDataManager2D.KeyCredits;
        private const int StartingCredits = 30;

        [Header("Game Mode")]
        [Tooltip("When true, runs a timed challenge shift with countdown timer. When false (normal game), runs endlessly and relaxingly.")]
        [SerializeField] private bool isChallengeMode = false;

        [Header("Economy & Shift Settings")]
        [SerializeField] private int totalCredits = 30;
        [SerializeField] private int currentDay = 1;
        [SerializeField] private float dayDurationSeconds = 90f;

        [Header("Tip Thresholds")]
        [SerializeField] private int superFastTip = 10;
        [SerializeField] private int normalFastTip = 5;

        [Header("Dish Unlock Costs (Section 2.1 Dopamine Economy)")]
        [SerializeField] private int menemenUnlockCost = 200;
        [SerializeField] private int stewUnlockCost = 600;
        public const int Planet2UnlockCost = 700;

        [Header("2x Earnings Ad Reward (Package 5)")]
        [SerializeField] private float doubleEarningsDuration = 90f;

        private const float InitialNoAdSeconds = 5f * 60f;           // First 5 minutes (300s) across ALL scenes (MainMenu + HowToPlay + SampleScene)
        private const float RepeatAdOfferIntervalSeconds = 5f * 60f; // Every 5 minutes (300s) across ALL scenes thereafter
        private static float s_nextAdOfferDueRealtime = -1f;

        private GamePlayState currentState = GamePlayState.Playing;
        private GamePlayState stateBeforePause = GamePlayState.Playing;
        private bool isSavingSuppressed;
        private float dayTimeRemaining;
        private float doubleEarningsRemaining;
        private float adOfferTimer;
        private bool hasRequestedJitForCurrentCycle;
        private bool isDoubleEarningsSideOfferVisible;
        private bool isWaiterAdOfferActive;
        private bool hasDismissedWaiterAdOfferInSession; // In-memory only (NO PlayerPrefs): resets when app restarts!
        private int dayOrdersServed;
        private int dayBaseCreditsEarned;
        private int dayTipsEarned;
        private int daySupplyCost;
        private int dayCustomersLost;
        private int dayPenaltyCost;

        public bool IsChallengeMode => isChallengeMode;
        public int TotalCredits => totalCredits;
        public int CurrentDay => currentDay;
        public float DayTimeRemaining => dayTimeRemaining;
        public float DayDurationSeconds => dayDurationSeconds;
        public bool IsDoubleEarningsActive => doubleEarningsRemaining > 0f;
        public float DoubleEarningsRemaining => doubleEarningsRemaining;
        public float DoubleEarningsDuration => doubleEarningsDuration;
        public bool IsDoubleEarningsSideOfferVisible => isDoubleEarningsSideOfferVisible;
        public bool IsWaiterAdOfferActive => isWaiterAdOfferActive;
        public bool HasDismissedWaiterAdOfferInSession => hasDismissedWaiterAdOfferInSession;
        public int DayOrdersServed => dayOrdersServed;
        public int DayBaseCreditsEarned => dayBaseCreditsEarned;
        public int DayTipsEarned => dayTipsEarned;
        public int DaySupplyCost => daySupplyCost;
        public int DayCustomersLost => dayCustomersLost;
        public int DayPenaltyCost => dayPenaltyCost;
        public int DayTotalCreditsEarned => dayBaseCreditsEarned + dayTipsEarned - daySupplyCost - dayPenaltyCost;
        public GamePlayState State => currentState;
        public bool IsPaused => currentState == GamePlayState.Paused;

        public event Action<int, int> OnCreditsChanged; // (newTotal, delta)
        public event Action<int, float> OnDayTimerChanged; // (currentDay, secondsRemaining)
        public event Action<int, int, int, int, int> OnDayCompleted; // (day, orders, baseCredits, tips, totalCredits)
        public event Action<int> OnDayStarted; // (newDay)
        public event Action<bool> OnPauseChanged; // (isPaused)
        public event Action<Entities.IngredientType> OnDishUnlocked;
        public event Action<bool, float> OnDoubleEarningsChanged; // (isActive, remainingSeconds)
        public event Action<bool> OnDoubleEarningsSideOfferChanged; // (isVisible)

        public const string MainPlanetSceneName = "SampleScene";
        public const string SweetPlanetSceneName = "SweetPlanetScene";

        public static bool IsSweetPlanetActive =>
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SweetPlanetSceneName;

        /// <summary>
        /// Global pause flag that input handlers can query without a scene reference.
        /// </summary>
        public static bool IsGamePaused => Instance != null && Instance.IsPaused;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            superFastTip = 10;
            normalFastTip = 5;
            menemenUnlockCost = 200;
            stewUnlockCost = 600;
            totalCredits = PlayerPrefs.GetInt(PrefsKeyCredits, StartingCredits);
            dayTimeRemaining = dayDurationSeconds;
            isDoubleEarningsSideOfferVisible = false;
            isWaiterAdOfferActive = false;
            hasDismissedWaiterAdOfferInSession = false;

            // Count total time spent in the entire game (MainMenu + HowToPlay + SampleScene) via Time.realtimeSinceStartup
            if (s_nextAdOfferDueRealtime < 0f)
            {
                s_nextAdOfferDueRealtime = InitialNoAdSeconds;
            }
            adOfferTimer = Mathf.Max(0f, s_nextAdOfferDueRealtime - Time.realtimeSinceStartup);

            // Mobile performance & screen sleep settings
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            if (GooglePlayGamesManager2D.Instance != null && GooglePlayGamesManager2D.Instance.IsAuthenticated)
            {
                GooglePlayGamesManager2D.Instance.TryGrantConnectOrDailySyncBonus();
            }

            int savedCredits = PlayerPrefs.GetInt(PrefsKeyCredits, StartingCredits);
            if (savedCredits > totalCredits)
            {
                totalCredits = savedCredits;
            }

            OnCreditsChanged?.Invoke(totalCredits, 0);
            if (isChallengeMode)
            {
                OnDayTimerChanged?.Invoke(currentDay, dayTimeRemaining);
            }
        }

        /// <summary>
        /// Called when the Waiter Ad Repair Offer pops up on screen.
        /// Shares the same 5-minute ad offer category: hides any 2x offer and resets the 2x offer timer to 5 minutes!
        /// </summary>
        public void NotifyWaiterAdOfferShown()
        {
            isWaiterAdOfferActive = true;
            ResetGlobalAdOfferCooldown();
            if (isDoubleEarningsSideOfferVisible)
            {
                isDoubleEarningsSideOfferVisible = false;
                OnDoubleEarningsSideOfferChanged?.Invoke(false);
            }
        }

        /// <summary>
        /// Called when the Waiter Ad Offer is closed or accepted.
        /// If dismissedByPlayer is true, suppresses future Waiter Ad Offers for the rest of this app session (without PlayerPrefs),
        /// while keeping 2x offers recurring every 5 minutes!
        /// </summary>
        public void NotifyWaiterAdOfferClosed(bool dismissedByPlayer)
        {
            if (dismissedByPlayer)
            {
                hasDismissedWaiterAdOfferInSession = true;
            }
            isWaiterAdOfferActive = false;
            ResetGlobalAdOfferCooldown();
        }

        public void DismissDoubleEarningsSideOffer()
        {
            isDoubleEarningsSideOfferVisible = false;
            ResetGlobalAdOfferCooldown();
            OnDoubleEarningsSideOfferChanged?.Invoke(false);
        }

        private void ResetGlobalAdOfferCooldown()
        {
            s_nextAdOfferDueRealtime = Time.realtimeSinceStartup + RepeatAdOfferIntervalSeconds;
            adOfferTimer = RepeatAdOfferIntervalSeconds;
            hasRequestedJitForCurrentCycle = false;
        }

        private void Update()
        {
            if (currentState != GamePlayState.Playing) return;

            if (doubleEarningsRemaining > 0f)
            {
                doubleEarningsRemaining -= Time.deltaTime;
                if (doubleEarningsRemaining <= 0f)
                {
                    doubleEarningsRemaining = 0f;
                    OnDoubleEarningsChanged?.Invoke(false, 0f);
                }
                else
                {
                    OnDoubleEarningsChanged?.Invoke(true, doubleEarningsRemaining);
                }
            }
            else if (isWaiterAdOfferActive)
            {
                // While a Waiter Ad Offer is on screen, never show the 2x offer and keep the 5-minute cooldown ready
                ResetGlobalAdOfferCooldown();
                if (isDoubleEarningsSideOfferVisible)
                {
                    isDoubleEarningsSideOfferVisible = false;
                    OnDoubleEarningsSideOfferChanged?.Invoke(false);
                }
            }
            else if (!isDoubleEarningsSideOfferVisible)
            {
                adOfferTimer = Mathf.Max(0f, s_nextAdOfferDueRealtime - Time.realtimeSinceStartup);

                // Smart JIT Preload: 15 seconds before the 2x offer slides in, preload the Rewarded Ad in the background
                // so the player has 0s wait time AND we never waste AdMob requests during the first 7 minutes!
                float leadTime = AdMobAndFirebaseManager2D.Instance != null ? AdMobAndFirebaseManager2D.Instance.JitPreloadLeadSeconds : 15f;
                if (!hasRequestedJitForCurrentCycle && adOfferTimer <= leadTime)
                {
                    hasRequestedJitForCurrentCycle = true;
                    if (AdMobAndFirebaseManager2D.Instance != null)
                    {
                        AdMobAndFirebaseManager2D.Instance.RequestJitPreloadRewardedAd("jit_15s_before_2x_offer");
                    }
                }

                if (adOfferTimer <= 0f)
                {
                    isDoubleEarningsSideOfferVisible = true;
                    OnDoubleEarningsSideOfferChanged?.Invoke(true);
                }
            }

            if (isChallengeMode)
            {
                dayTimeRemaining -= Time.deltaTime;
                if (dayTimeRemaining <= 0f)
                {
                    dayTimeRemaining = 0f;
                    OnDayTimerChanged?.Invoke(currentDay, dayTimeRemaining);
                    CompleteCurrentDay();
                }
                else
                {
                    OnDayTimerChanged?.Invoke(currentDay, dayTimeRemaining);
                }
            }
        }

        public void ActivateDoubleEarningsBuff(float customDuration = -1f)
        {
            isDoubleEarningsSideOfferVisible = false;
            ResetGlobalAdOfferCooldown();
            OnDoubleEarningsSideOfferChanged?.Invoke(false);

            float addSeconds = customDuration > 0f ? customDuration : doubleEarningsDuration;
            doubleEarningsRemaining = Mathf.Max(doubleEarningsRemaining, addSeconds);
            OnDoubleEarningsChanged?.Invoke(true, doubleEarningsRemaining);

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayCookComplete();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayShootingStarShower();
            }
        }

        public int GetDishUnlockCost(Entities.IngredientType dishType)
        {
            switch (dishType)
            {
                case Entities.IngredientType.SpaceBurger:
                case Entities.IngredientType.CosmicWaffle:
                    return 0;
                case Entities.IngredientType.SpaceMenemen:
                    return 200;
                case Entities.IngredientType.CosmicStew:
                    return 600;
                case Entities.IngredientType.GalacticSouffle:
                    return 250;
                case Entities.IngredientType.StarSundae:
                    return 650;
                default:
                    return 0;
            }
        }

        public bool IsDishUnlocked(Entities.IngredientType dishType)
        {
            if (dishType == Entities.IngredientType.SpaceBurger ||
                dishType == Entities.IngredientType.CosmicWaffle)
            {
                return true; // Starter dish on each planet is always unlocked
            }

            int cost = GetDishUnlockCost(dishType);
            if (cost <= 0) return true;

            return PlayerPrefs.GetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)dishType, 0) == 1;
        }

        public System.Collections.Generic.List<Entities.IngredientType> GetUnlockedDishes()
        {
            return GetUnlockedDishesForPlanet(IsSweetPlanetActive);
        }

        public System.Collections.Generic.List<Entities.IngredientType> GetUnlockedDishesForPlanet(bool sweetPlanet)
        {
            if (sweetPlanet)
            {
                var sweetList = new System.Collections.Generic.List<Entities.IngredientType>(3)
                {
                    Entities.IngredientType.CosmicWaffle
                };

                if (IsDishUnlocked(Entities.IngredientType.GalacticSouffle))
                {
                    sweetList.Add(Entities.IngredientType.GalacticSouffle);
                }

                if (IsDishUnlocked(Entities.IngredientType.StarSundae))
                {
                    sweetList.Add(Entities.IngredientType.StarSundae);
                }

                return sweetList;
            }

            var list = new System.Collections.Generic.List<Entities.IngredientType>(3)
            {
                Entities.IngredientType.SpaceBurger
            };

            if (IsDishUnlocked(Entities.IngredientType.SpaceMenemen))
            {
                list.Add(Entities.IngredientType.SpaceMenemen);
            }

            if (IsDishUnlocked(Entities.IngredientType.CosmicStew))
            {
                list.Add(Entities.IngredientType.CosmicStew);
            }

            return list;
        }

        public bool TryUnlockDish(Entities.IngredientType dishType)
        {
            if (IsDishUnlocked(dishType)) return true;

            int cost = GetDishUnlockCost(dishType);
            if (!TrySpendCredits(cost))
            {
                return false;
            }

            PlayerPrefs.SetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)dishType, 1);
            PlayerPrefs.Save();

            if (AdMobAndFirebaseManager2D.Instance != null)
            {
                AdMobAndFirebaseManager2D.Instance.LogEconomyMilestone("dish_unlock", dishType.ToString(), cost);
            }

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.RecordPlayGamesEvent(GooglePlayGamesManager2D.EventDishesUnlockedId, 1);
                GooglePlayGamesManager2D.Instance.ScheduleCloudSave("dish_unlock");
            }

            OnDishUnlocked?.Invoke(dishType);
            return true;
        }

        /// <summary>
        /// Awards base credits plus a patience-based speed tip (+ optional table decor tip) when a customer is served.
        /// Doubles all earnings (base + tip) while the 2x Earnings Ad Buff is active.
        /// </summary>
        public int AwardOrderDelivery(int baseCredits, float patienceRatio, Vector3 popupWorldPosition, int extraDecorTip = 0)
        {
            int tip = 0;
            if (patienceRatio >= Entities.Customer2D.GreenRatioThreshold)
            {
                tip = superFastTip;
            }
            else if (patienceRatio >= Entities.Customer2D.YellowRatioThreshold)
            {
                tip = normalFastTip;
            }
            tip += Mathf.Max(0, extraDecorTip);

            bool is2x = IsDoubleEarningsActive;
            int multiplier = is2x ? 2 : 1;

            int finalBase = baseCredits * multiplier;
            int finalTip = tip * multiplier;
            int totalAward = finalBase + finalTip;

            totalCredits += totalAward;
            SaveCredits();
            dayOrdersServed++;
            dayBaseCreditsEarned += finalBase;
            dayTipsEarned += finalTip;

            OnCreditsChanged?.Invoke(totalCredits, totalAward);

            string prefix2x = is2x ? "2X! " : "";
            string popupText = finalTip > 0
                ? prefix2x + LocalizationManager2D.Format("fx.tip", totalAward, finalTip)
                : $"{prefix2x}+{totalAward}";

            Color popupColor = is2x
                ? new Color(1.0f, 0.88f, 0.22f, 1f)
                : (tip >= superFastTip
                    ? new Color(0.35f, 1.0f, 0.55f, 1f)
                    : new Color(1.0f, 0.88f, 0.32f, 1f));

            FloatingText2D.Spawn(popupWorldPosition, popupText, popupColor, is2x ? 3.6f : 3.4f, true);

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.TriggerCameraShake(0.07f, 0.14f);
            }

            return totalAward;
        }

        public void AddCredits(int amount)
        {
            if (amount <= 0) return;
            totalCredits += amount;
            SaveCredits();
            OnCreditsChanged?.Invoke(totalCredits, amount);
        }

        public bool TrySpendCredits(int amount)
        {
            if (amount <= 0 || totalCredits < amount) return false;

            totalCredits -= amount;
            SaveCredits();
            OnCreditsChanged?.Invoke(totalCredits, -amount);
            return true;
        }

        /// <summary>
        /// Deducts credits each time the greenhouse launches a raw ingredient into the kitchen.
        /// </summary>
        public void ChargeGreenhouseSupply(int cost, Vector3 popupWorldPosition)
        {
            if (cost <= 0) return;

            int deducted = Mathf.Min(totalCredits, cost);
            totalCredits = Mathf.Max(0, totalCredits - cost);
            SaveCredits();
            daySupplyCost += cost;
            OnCreditsChanged?.Invoke(totalCredits, -deducted);

            FloatingText2D.Spawn(
                popupWorldPosition + new Vector3(0.45f, 0.35f, 0f),
                LocalizationManager2D.Format("fx.greenhouse_supply", cost),
                new Color(1.0f, 0.58f, 0.38f, 0.96f),
                1.9f,
                true
            );
        }

        /// <summary>
        /// Deducts penalty credits and records a lost customer when an alien customer runs out of patience and leaves.
        /// </summary>
        public void ApplyAngryCustomerPenalty(int penaltyCredits, Vector3 customerWorldPosition)
        {
            int actualPenalty = Mathf.Max(0, penaltyCredits);
            totalCredits -= actualPenalty;
            SaveCredits();
            dayCustomersLost++;
            dayPenaltyCost += actualPenalty;

            OnCreditsChanged?.Invoke(totalCredits, -actualPenalty);

            Color penaltyColor = new Color(1.0f, 0.28f, 0.28f, 1f);
            string penaltyText = LocalizationManager2D.Format("fx.customer_left", actualPenalty);
            FloatingText2D.Spawn(
                customerWorldPosition,
                penaltyText,
                penaltyColor,
                3.2f
            );

            // If player is currently in the Kitchen room, also spawn a visible world-space warning in the kitchen
            if (RoomNavigationManager2D.Instance != null &&
                RoomNavigationManager2D.Instance.CurrentRoom == RoomView.Kitchen)
            {
                FloatingText2D.Spawn(
                    new Vector3(0f, 1.8f, 0f),
                    penaltyText,
                    penaltyColor,
                    3.6f
                );
            }

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.TriggerCameraShake(0.18f, 0.28f);
            }
        }

        private void CompleteCurrentDay()
        {
            currentState = GamePlayState.DaySummary;
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayDayComplete();
            }
            OnDayCompleted?.Invoke(currentDay, dayOrdersServed, dayBaseCreditsEarned, dayTipsEarned, totalCredits);
        }

        public void StartNextDay()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }
            currentDay++;
            dayTimeRemaining = dayDurationSeconds;
            dayOrdersServed = 0;
            dayBaseCreditsEarned = 0;
            dayTipsEarned = 0;
            daySupplyCost = 0;
            dayCustomersLost = 0;
            dayPenaltyCost = 0;
            currentState = GamePlayState.Playing;

            OnDayStarted?.Invoke(currentDay);
            OnDayTimerChanged?.Invoke(currentDay, dayTimeRemaining);
        }

        public void SaveCredits()
        {
            if (isSavingSuppressed) return;
            PlayerPrefs.SetInt(PrefsKeyCredits, totalCredits);
            PlayerPrefs.Save();

            if (Application.isPlaying && GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.ScheduleCloudSave("credits_saved");
            }
        }

        public void ReloadFromPrefs()
        {
            totalCredits = Mathf.Max(0, PlayerPrefs.GetInt(PrefsKeyCredits, StartingCredits));
            OnCreditsChanged?.Invoke(totalCredits, 0);
        }

        /// <summary>
        /// Blocks any further credit writes (used right before a Reset Data scene reload,
        /// so OnApplicationQuit / OnDestroy paths cannot restore the old credit value).
        /// </summary>
        public void SuppressSaving()
        {
            isSavingSuppressed = true;
        }

        /// <summary>
        /// Pauses or resumes the whole simulation (physics, customers, timers) via Time.timeScale.
        /// Audio sources keep playing so menu music and UI clicks remain audible.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (paused == IsPaused) return;

            if (paused)
            {
                stateBeforePause = currentState;
                currentState = GamePlayState.Paused;
                Time.timeScale = 0f;
                SaveCredits();
            }
            else
            {
                currentState = stateBeforePause;
                Time.timeScale = 1f;
            }

            OnPauseChanged?.Invoke(paused);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                // Never leave the next scene frozen if this manager is torn down while paused.
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveCredits();
            }
        }

        private void OnApplicationQuit()
        {
            SaveCredits();
        }

        /// <summary>
        /// Clears all stored progress for Space Kitchen (settings are preserved) and reloads the scene.
        /// </summary>
        [ContextMenu("Reset Save Data")]
        public void ResetAllSaveData()
        {
            if (Application.isPlaying)
            {
                SaveDataManager2D.ResetProgressAndReload();
                return;
            }

            SaveDataManager2D.DeleteProgressKeys();
            totalCredits = StartingCredits;
            OnCreditsChanged?.Invoke(totalCredits, 0);
        }
    }
}

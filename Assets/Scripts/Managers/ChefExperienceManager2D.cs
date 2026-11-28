using System;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Localization;
using SpaceKitchen.Stations;
using SpaceKitchen.UI;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Manages Chef Experience (XP), Manual Rank-Up Approval, Cooking Speed Bonus, and Google Play Leaderboard sync (Section 2.3).
    /// - Players earn XP by slicing ingredients, cooking dishes, serving customers, and claiming quest rewards.
    /// - When XP reaches the next Rank threshold, the player does NOT auto-rank-up; instead IsRankUpReadyToApprove becomes true,
    ///   the top Quests button glows, and the player manually approves the Rank-Up inside Modal_Quests!
    /// - As approved Chef Rank increases, cooking durations on CookingPotStation2D and BurgerAssemblyStation2D decrease!
    /// </summary>
    [DisallowMultipleComponent]
    public class ChefExperienceManager2D : MonoBehaviour
    {
        public static ChefExperienceManager2D Instance { get; private set; }

        // Cumulative XP thresholds for Ranks 1..7
        private static readonly int[] RankThresholds =
        {
            0,      // Rank 1: Space Trainee (0% speed bonus)
            120,    // Rank 2: Orbital Cook (+5% faster cooking)
            300,    // Rank 3: Nebula Chef (+10% faster cooking)
            580,    // Rank 4: Galactic Head Chef (+15% faster cooking)
            950,    // Rank 5: Star Master (+20% faster cooking)
            1450,   // Rank 6: Cosmic Grandmaster (+25% faster cooking)
            2100    // Rank 7: Celestial Legend (+30% faster cooking)
        };

        // Cooking speed bonus percentage per rank (Rank 1 -> 0%, Rank 7 -> 30%)
        private static readonly int[] RankSpeedBonusPercent =
        {
            0, 5, 10, 15, 20, 25, 30
        };

        public const int MaxRank = 7;

        public const int XpPerSlice = 2;
        public const int XpPerCook = 8;
        public const int XpPerServe = 14;
        public const int XpPerSpeedTip = 8;
        public const int XpPerQuestClaim = 45;

        private int totalXp;
        private int approvedRank = 1;
        private int lastNotifiedReadyRank = 1;
        private bool subscribedEvents;

        public int TotalXp => totalXp;
        public int CurrentRank => approvedRank;
        public int CurrentSpeedBonusPercent => RankSpeedBonusPercent[Mathf.Clamp(approvedRank - 1, 0, RankSpeedBonusPercent.Length - 1)];

        public int NextSpeedBonusPercent
        {
            get
            {
                int nextIdx = Mathf.Clamp(approvedRank, 0, RankSpeedBonusPercent.Length - 1);
                return RankSpeedBonusPercent[nextIdx];
            }
        }

        /// <summary>
        /// True when the player has enough XP for the next rank and needs to manually click "APPROVE RANK UP" in Modal_Quests.
        /// </summary>
        public bool IsRankUpReadyToApprove => approvedRank < MaxRank && totalXp >= GetNextRankTargetXp();

        /// <summary>
        /// Multiplier applied to station cooking durations (e.g. Rank 3 -> 10% bonus -> 0.90f duration multiplier).
        /// </summary>
        public float CookingDurationMultiplier => Mathf.Clamp(1f - (CurrentSpeedBonusPercent * 0.01f), 0.65f, 1f);

        public static float ActiveCookingDurationMultiplier =>
            Instance != null ? Instance.CookingDurationMultiplier : 1f;

        public event Action<int, int> OnXpChanged;   // (totalXp, approvedRank)
        public event Action<int> OnRankUpReady;      // (nextRankReadyToApprove)
        public event Action<int> OnRankUp;           // (newApprovedRank)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            EnsureInstance();
        }

        public static ChefExperienceManager2D EnsureInstance()
        {
            if (Instance != null) return Instance;

            Instance = FindAnyObjectByType<ChefExperienceManager2D>();
            if (Instance != null) return Instance;

            var go = new GameObject("ChefExperienceManager2D");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ChefExperienceManager2D>();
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
            DontDestroyOnLoad(gameObject);
            ReloadFromPrefs();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void SubscribeEvents()
        {
            if (subscribedEvents) return;
            subscribedEvents = true;

            StationBase2D.OnAnyItemProcessed += HandleItemSliced;
            CookingPotStation2D.OnAnyCookingCompleted += HandlePotCooked;
            BurgerAssemblyStation2D.OnAnyBurgerCompleted += HandleBurgerCooked;
            Customer2D.OnAnyCustomerFinished += HandleCustomerFinished;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribedEvents) return;
            subscribedEvents = false;

            StationBase2D.OnAnyItemProcessed -= HandleItemSliced;
            CookingPotStation2D.OnAnyCookingCompleted -= HandlePotCooked;
            BurgerAssemblyStation2D.OnAnyBurgerCompleted -= HandleBurgerCooked;
            Customer2D.OnAnyCustomerFinished -= HandleCustomerFinished;
        }

        public void ReloadFromPrefs()
        {
            int rawXp = Mathf.Max(0, PlayerPrefs.GetInt(SaveDataManager2D.KeyChefXp, 0));
            int maxPossibleRank = CalculateMaxPossibleRankForXp(rawXp);
            int savedApproved = PlayerPrefs.GetInt(SaveDataManager2D.KeyChefApprovedRank, 1);
            approvedRank = Mathf.Clamp(savedApproved, 1, maxPossibleRank);

            // Prevent multi-level jumps: cap XP at the immediate next rank threshold until manually approved
            if (approvedRank < MaxRank)
            {
                int nextTarget = GetNextRankTargetXp();
                if (rawXp > nextTarget)
                {
                    rawXp = nextTarget;
                    PlayerPrefs.SetInt(SaveDataManager2D.KeyChefXp, rawXp);
                    PlayerPrefs.Save();
                }
            }

            totalXp = rawXp;
            lastNotifiedReadyRank = IsRankUpReadyToApprove ? approvedRank + 1 : approvedRank;
            OnXpChanged?.Invoke(totalXp, approvedRank);
        }

        public static int CalculateMaxPossibleRankForXp(int xp)
        {
            int rank = 1;
            for (int i = 0; i < RankThresholds.Length; i++)
            {
                if (xp >= RankThresholds[i])
                {
                    rank = i + 1;
                }
                else
                {
                    break;
                }
            }
            return Mathf.Clamp(rank, 1, MaxRank);
        }

        public int GetCurrentRankStartXp()
        {
            int idx = Mathf.Clamp(approvedRank - 1, 0, RankThresholds.Length - 1);
            return RankThresholds[idx];
        }

        public int GetNextRankTargetXp()
        {
            if (approvedRank >= MaxRank)
            {
                return RankThresholds[RankThresholds.Length - 1];
            }
            return RankThresholds[approvedRank];
        }

        public int GetXpRemainingToNextRank()
        {
            if (approvedRank >= MaxRank) return 0;
            return Mathf.Max(0, GetNextRankTargetXp() - totalXp);
        }

        public float GetRankProgressRatio()
        {
            if (approvedRank >= MaxRank) return 1f;
            int start = GetCurrentRankStartXp();
            int next = GetNextRankTargetXp();
            int span = Mathf.Max(1, next - start);
            return Mathf.Clamp01((float)(totalXp - start) / span);
        }

        public string GetRankTitle(int rank = -1)
        {
            int r = rank > 0 ? Mathf.Clamp(rank, 1, MaxRank) : approvedRank;
            return LocalizationManager2D.Get("rank.title_" + r);
        }

        public void AwardXp(int amount, Vector3? popupWorldPos = null, bool showPopup = false)
        {
            if (amount <= 0) return;

            // If a Rank-Up is already waiting for manual approval, hold XP at the threshold
            // so the player never jumps 2-3 ranks back-to-back!
            if (IsRankUpReadyToApprove)
            {
                return;
            }

            totalXp += amount;
            if (approvedRank < MaxRank)
            {
                int nextTarget = GetNextRankTargetXp();
                if (totalXp > nextTarget)
                {
                    totalXp = nextTarget;
                }
            }

            PlayerPrefs.SetInt(SaveDataManager2D.KeyChefXp, totalXp);
            PlayerPrefs.Save();

            if (showPopup && popupWorldPos.HasValue)
            {
                FloatingText2D.Spawn(
                    popupWorldPos.Value,
                    $"+{amount} XP",
                    new Color(0.45f, 0.92f, 1.0f, 1f),
                    2.2f
                );
            }

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.SubmitChefXpToLeaderboard(totalXp);
            }

            OnXpChanged?.Invoke(totalXp, approvedRank);

            // Notify player once when they become eligible to manually approve the next rank!
            if (IsRankUpReadyToApprove && lastNotifiedReadyRank < approvedRank + 1)
            {
                lastNotifiedReadyRank = approvedRank + 1;
                int nextRank = approvedRank + 1;
                string nextTitle = GetRankTitle(nextRank);

                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayCookComplete();
                }

                var hud = FindAnyObjectByType<GameHUD2D>();
                if (hud != null)
                {
                    hud.ShowAlertBanner(
                        LocalizationManager2D.Format("rank.banner_ready", nextTitle),
                        new Color(0.96f, 0.76f, 0.14f, 0.98f),
                        new Color(0.16f, 0.09f, 0.01f, 1f),
                        3.6f
                    );
                }

                OnRankUpReady?.Invoke(nextRank);
            }
        }

        /// <summary>
        /// Called when the player manually taps the Rank-Up Approval button inside Modal_Quests.
        /// Advances approvedRank by 1, unlocks faster stove cooking speed, and plays celebratory FX.
        /// </summary>
        public bool TryApproveRankUp()
        {
            if (!IsRankUpReadyToApprove)
            {
                return false;
            }

            approvedRank = Mathf.Clamp(approvedRank + 1, 1, MaxRank);
            lastNotifiedReadyRank = approvedRank;
            PlayerPrefs.SetInt(SaveDataManager2D.KeyChefApprovedRank, approvedRank);
            PlayerPrefs.Save();

            CelebrateRankUp(approvedRank);
            OnXpChanged?.Invoke(totalXp, approvedRank);

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.SubmitChefXpToLeaderboard(totalXp);
                GooglePlayGamesManager2D.Instance.ScheduleCloudSave("rank_approved_" + approvedRank);
            }

            return true;
        }

        private void CelebrateRankUp(int newRank)
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayDayComplete();
            }

            Vector3 fxCenter = (RoomNavigationManager2D.Instance != null &&
                                RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
                ? new Vector3(24f, 0.5f, 0f)
                : new Vector3(0f, 0.5f, 0f);

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayQuestCompleteBurst(fxCenter);
                VFXManager2D.Instance.PlayShootingStarShower();
            }

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.TriggerCameraShake(0.14f, 0.22f);
            }

            string rankTitle = GetRankTitle(newRank);
            int speedPct = CurrentSpeedBonusPercent;

            FloatingText2D.Spawn(
                fxCenter + new Vector3(0f, 1.1f, 0f),
                LocalizationManager2D.Format("rank.fx_up", newRank, speedPct),
                new Color(0.42f, 0.96f, 1f, 1f),
                3.8f,
                true
            );

            var hud = FindAnyObjectByType<GameHUD2D>();
            if (hud != null)
            {
                hud.ShowAlertBanner(
                    LocalizationManager2D.Format("rank.banner_up", rankTitle, speedPct),
                    new Color(0.18f, 0.58f, 0.88f, 0.98f),
                    Color.white,
                    3.8f
                );
            }

            OnRankUp?.Invoke(newRank);
        }

        private void HandleItemSliced(StationBase2D station, IngredientType output)
        {
            AwardXp(XpPerSlice);
        }

        private void HandlePotCooked(CookingPotStation2D pot, CookingPotStation2D.PotRecipe recipe)
        {
            Vector3? pos = pot != null ? pot.transform.position + new Vector3(0f, 1.15f, 0f) : (Vector3?)null;
            AwardXp(XpPerCook, pos, showPopup: true);
        }

        private void HandleBurgerCooked(BurgerAssemblyStation2D station, IngredientType dishType)
        {
            Vector3? pos = station != null ? station.transform.position + new Vector3(0f, 1.15f, 0f) : (Vector3?)null;
            AwardXp(XpPerCook, pos, showPopup: true);
        }

        private void HandleCustomerFinished(Customer2D customer, bool wasSatisfied, int reward)
        {
            if (!wasSatisfied) return;
            int xp = XpPerServe;
            if (customer != null && customer.PatienceRatio >= customer.CurrentGreenRatioThreshold)
            {
                xp += XpPerSpeedTip;
            }
            Vector3? pos = customer != null ? customer.transform.position + new Vector3(0f, 1.85f, 0f) : (Vector3?)null;
            AwardXp(xp, pos, showPopup: true);
        }
    }
}

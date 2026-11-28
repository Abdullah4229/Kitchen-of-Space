using System;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Localization;
using SpaceKitchen.Stations;
using SpaceKitchen.UI;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Tracks all 12 quests simultaneously (4 tracks x 3 milestones = 12 visible quests) with manual reward claiming:
    /// - Track 0 (Galactic Service): Serve 15 / 45 / 100 Dishes
    /// - Track 1 (Master Stove): Cook 15 / 45 / 100 Dishes
    /// - Track 2 (Lightning Chef): Earn 10 / 30 / 70 Green-Bar Speed Tips
    /// - Track 3 (Galactic Empire):
    ///     Tier 0: Unlock All 3 Tables & Hire Waiter (3 milestones)
    ///     Tier 1: Unlock Both Space Menemen & Galactic Stew Pots (2 milestones)
    ///     Tier 2: Unlock 2nd Planet (Sweet Planet) (1 milestone)
    /// All 12 quests are visible simultaneously inside Modal_Quests and can be claimed independently as soon as completed!
    /// </summary>
    [DisallowMultipleComponent]
    public class QuestManager2D : MonoBehaviour
    {
        public static QuestManager2D Instance { get; private set; }

        public const int TrackCount = SaveDataManager2D.MaxQuestTrackCount; // 4 Major Tracks
        public const int TiersPerTrack = 3;
        public const int TotalTierCount = TrackCount * TiersPerTrack;      // 12 Individual Quests

        private const string PrefsKeyQuestClaimedPrefix = "SpaceKitchen_QuestClaimed_";

        public struct QuestTrackSnapshot
        {
            public int trackIndex;
            public int tier;
            public bool isAllComplete;
            public bool isClaimable;
            public string title;
            public string description;
            public int currentProgress;
            public int targetProgress;
            public int nextReward;
            public float ratio;
        }

        public struct SingleQuestSnapshot
        {
            public int flatIndex;
            public int trackIndex;
            public int tierIndex;
            public bool isClaimed;
            public bool isClaimable;
            public string categoryTitle;
            public string description;
            public int currentProgress;
            public int targetProgress;
            public int reward;
            public float ratio;
        }

        private static readonly int[][] TierTargets =
        {
            new[] { 15, 45, 100 }, // Track 0: Serve Dishes
            new[] { 15, 45, 100 }, // Track 1: Cook Dishes
            new[] { 10, 30, 70 },  // Track 2: Speed Tips (Green Bar)
            new[] { 3, 2, 1 }      // Track 3: Empire Milestones (Tier 0: Table2+Table3+Waiter=3, Tier 1: Menemen+Stew=2, Tier 2: Planet2=1)
        };

        // XP-only quest rewards (0 Gold awarded by quests so restaurant economy stays balanced!)
        private static readonly int[][] TierRewards =
        {
            new[] { 40, 75, 130 }, // Track 0 (XP)
            new[] { 40, 75, 130 }, // Track 1 (XP)
            new[] { 45, 85, 140 }, // Track 2 (XP)
            new[] { 60, 100, 160 } // Track 3 (XP)
        };

        private readonly int[] trackTiers = new int[TrackCount];
        private readonly int[] trackProgress = new int[TrackCount];
        private readonly bool[,] tierClaimed = new bool[TrackCount, TiersPerTrack];
        private readonly bool[,] notifiedReadyTiers = new bool[TrackCount, TiersPerTrack];

        private bool subscribedStaticEvents;
        private bool subscribedGameEvents;
        private bool subscribedWaiterEvents;

        public event Action<int, int, string, int> OnQuestTierCompleted; // (trackIndex, completedTier, questDesc, reward)
        public event Action<int, int, string, int> OnQuestReadyToClaim;  // (trackIndex, readyTier, questDesc, reward)
        public event Action OnQuestsUpdated;

        public static QuestManager2D EnsureInstance()
        {
            if (Instance != null) return Instance;

            Instance = FindAnyObjectByType<QuestManager2D>();
            if (Instance != null) return Instance;

            GameObject host = GameManager2D.Instance != null
                ? GameManager2D.Instance.gameObject
                : GameObject.Find("[Managers]");

            if (host == null)
            {
                host = new GameObject("Manager_Quests");
            }

            Instance = host.AddComponent<QuestManager2D>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            LoadProgress();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
            SyncUnlockProgress();
            EvaluateAllQuestsSilentlyOnLoad();
            OnQuestsUpdated?.Invoke();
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
            if (!subscribedStaticEvents)
            {
                Customer2D.OnAnyCustomerFinished += HandleCustomerFinished;
                Customer2D.OnAnyTableUnlocked += HandleTableUnlocked;
                CookingPotStation2D.OnAnyCookingCompleted += HandlePotCookingCompleted;
                BurgerAssemblyStation2D.OnAnyBurgerCompleted += HandleBurgerCompleted;
                PlanetPortalStation2D.OnPlanet2Unlocked += HandlePlanet2Unlocked;
                subscribedStaticEvents = true;
            }

            if (!subscribedGameEvents && GameManager2D.Instance != null)
            {
                GameManager2D.Instance.OnDishUnlocked += HandleDishUnlocked;
                subscribedGameEvents = true;
            }

            if (!subscribedWaiterEvents && WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged += HandleWaiterHiredStateChanged;
                subscribedWaiterEvents = true;
            }
        }

        private void UnsubscribeEvents()
        {
            if (subscribedStaticEvents)
            {
                Customer2D.OnAnyCustomerFinished -= HandleCustomerFinished;
                Customer2D.OnAnyTableUnlocked -= HandleTableUnlocked;
                CookingPotStation2D.OnAnyCookingCompleted -= HandlePotCookingCompleted;
                BurgerAssemblyStation2D.OnAnyBurgerCompleted -= HandleBurgerCompleted;
                PlanetPortalStation2D.OnPlanet2Unlocked -= HandlePlanet2Unlocked;
                subscribedStaticEvents = false;
            }

            if (subscribedGameEvents && GameManager2D.Instance != null)
            {
                GameManager2D.Instance.OnDishUnlocked -= HandleDishUnlocked;
                subscribedGameEvents = false;
            }

            if (subscribedWaiterEvents && WaiterController2D.Instance != null)
            {
                WaiterController2D.Instance.OnWaiterHiredStateChanged -= HandleWaiterHiredStateChanged;
                subscribedWaiterEvents = false;
            }
        }

        private static string GetClaimedKey(int trackIndex, int tierIndex)
        {
            return $"{PrefsKeyQuestClaimedPrefix}{trackIndex}_{tierIndex}";
        }

        private void LoadProgress()
        {
            for (int i = 0; i < TrackCount; i++)
            {
                int legacyCompletedTierCount = Mathf.Clamp(PlayerPrefs.GetInt(SaveDataManager2D.KeyQuestTierPrefix + i, 0), 0, TiersPerTrack);
                trackProgress[i] = Mathf.Max(0, PlayerPrefs.GetInt(SaveDataManager2D.KeyQuestProgPrefix + i, 0));

                for (int t = 0; t < TiersPerTrack; t++)
                {
                    string claimKey = GetClaimedKey(i, t);
                    bool claimed = PlayerPrefs.HasKey(claimKey)
                        ? PlayerPrefs.GetInt(claimKey, 0) == 1
                        : (t < legacyCompletedTierCount);

                    if (t < legacyCompletedTierCount)
                    {
                        claimed = true;
                    }

                    tierClaimed[i, t] = claimed;
                    if (claimed)
                    {
                        notifiedReadyTiers[i, t] = true;
                    }
                }

                UpdateLegacySequentialTierCount(i);
            }
        }

        private void UpdateLegacySequentialTierCount(int trackIndex)
        {
            int count = 0;
            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (tierClaimed[trackIndex, t])
                {
                    count++;
                }
            }
            trackTiers[trackIndex] = count;
        }

        public void ReloadFromPrefs()
        {
            LoadProgress();
            SyncUnlockProgress();
            EvaluateAllQuestsSilentlyOnLoad();
            OnQuestsUpdated?.Invoke();
        }

        private void SaveTrack(int trackIndex)
        {
            UpdateLegacySequentialTierCount(trackIndex);
            PlayerPrefs.SetInt(SaveDataManager2D.KeyQuestTierPrefix + trackIndex, trackTiers[trackIndex]);
            PlayerPrefs.SetInt(SaveDataManager2D.KeyQuestProgPrefix + trackIndex, trackProgress[trackIndex]);
            for (int t = 0; t < TiersPerTrack; t++)
            {
                PlayerPrefs.SetInt(GetClaimedKey(trackIndex, t), tierClaimed[trackIndex, t] ? 1 : 0);
            }
            PlayerPrefs.Save();
        }

        private void EvaluateAllQuestsSilentlyOnLoad()
        {
            for (int i = 0; i < TrackCount; i++)
            {
                for (int t = 0; t < TiersPerTrack; t++)
                {
                    if (!tierClaimed[i, t] && GetRawProgressForQuest(i, t) >= TierTargets[i][t])
                    {
                        notifiedReadyTiers[i, t] = true;
                    }
                }
            }
        }

        private void HandleCustomerFinished(Customer2D customer, bool wasSatisfied, int reward)
        {
            if (!wasSatisfied) return;

            IncrementTrack(0, 1);

            if (customer != null && customer.PatienceRatio >= customer.CurrentGreenRatioThreshold)
            {
                IncrementTrack(2, 1);
            }
        }

        private void HandlePotCookingCompleted(CookingPotStation2D pot, CookingPotStation2D.PotRecipe recipe)
        {
            IncrementTrack(1, 1);
        }

        private void HandleBurgerCompleted(BurgerAssemblyStation2D station, IngredientType dishType)
        {
            IncrementTrack(1, 1);
        }

        private void HandleTableUnlocked(int tableIndex) => SyncUnlockProgress();
        private void HandleDishUnlocked(IngredientType dishType) => SyncUnlockProgress();
        private void HandleWaiterHiredStateChanged(bool hired) => SyncUnlockProgress();
        private void HandlePlanet2Unlocked() => SyncUnlockProgress();

        private void IncrementTrack(int trackIndex, int delta)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount || delta <= 0) return;

            trackProgress[trackIndex] += delta;
            EvaluateTrackAllTiers(trackIndex);
            SaveTrack(trackIndex);
            OnQuestsUpdated?.Invoke();
        }

        private void EvaluateTrackAllTiers(int trackIndex)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount) return;

            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (tierClaimed[trackIndex, t]) continue;

                int current = GetRawProgressForQuest(trackIndex, t);
                int target = TierTargets[trackIndex][t];
                if (current >= target)
                {
                    NotifyTierReadyIfNeeded(trackIndex, t);
                }
            }
        }

        private void NotifyTierReadyIfNeeded(int trackIndex, int tier)
        {
            if (tier < 0 || tier >= TiersPerTrack) return;
            if (tierClaimed[trackIndex, tier] || notifiedReadyTiers[trackIndex, tier]) return;

            notifiedReadyTiers[trackIndex, tier] = true;
            int reward = TierRewards[trackIndex][tier];
            string desc = GetStepDescription(trackIndex, tier);

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.UnlockQuestTierAchievement(trackIndex, tier);
            }

            OnQuestReadyToClaim?.Invoke(trackIndex, tier, desc, reward);
        }

        public void SyncUnlockProgress()
        {
            int newTotalUnlockProg = ComputeTrack3StepProgress(0) + ComputeTrack3StepProgress(1) + ComputeTrack3StepProgress(2);
            bool changed = trackProgress[3] != newTotalUnlockProg;
            trackProgress[3] = newTotalUnlockProg;

            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (!tierClaimed[3, t] && ComputeTrack3StepProgress(t) >= TierTargets[3][t])
                {
                    if (!notifiedReadyTiers[3, t])
                    {
                        changed = true;
                    }
                    NotifyTierReadyIfNeeded(3, t);
                }
            }

            if (changed)
            {
                SaveTrack(3);
                OnQuestsUpdated?.Invoke();
            }
        }

        private int GetRawProgressForQuest(int trackIndex, int tierIndex)
        {
            if (trackIndex == 3)
            {
                return ComputeTrack3StepProgress(tierIndex);
            }
            return trackProgress[trackIndex];
        }

        private static int ComputeTrack3StepProgress(int tier)
        {
            switch (tier)
            {
                case 0:
                {
                    int p = 0;
                    if (PlayerPrefs.GetInt(SaveDataManager2D.KeyTableUnlockedPrefix + 2, 0) == 1) p++;
                    if (PlayerPrefs.GetInt(SaveDataManager2D.KeyTableUnlockedPrefix + 3, 0) == 1) p++;
                    bool waiter = PlayerPrefs.GetInt(SaveDataManager2D.KeyWaiterHired, 0) == 1 ||
                                  PlayerPrefs.GetInt(SaveDataManager2D.KeySweetWaiterHired, 0) == 1 ||
                                  (WaiterController2D.Instance != null && WaiterController2D.Instance.IsHired);
                    if (waiter) p++;
                    return p;
                }

                case 1:
                {
                    int p = 0;
                    bool menemen = GameManager2D.Instance != null
                        ? GameManager2D.Instance.IsDishUnlocked(IngredientType.SpaceMenemen)
                        : PlayerPrefs.GetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)IngredientType.SpaceMenemen, 0) == 1;
                    bool stew = GameManager2D.Instance != null
                        ? GameManager2D.Instance.IsDishUnlocked(IngredientType.CosmicStew)
                        : PlayerPrefs.GetInt(SaveDataManager2D.KeyDishUnlockedPrefix + (int)IngredientType.CosmicStew, 0) == 1;
                    if (menemen) p++;
                    if (stew) p++;
                    return p;
                }

                case 2:
                    return PlayerPrefs.GetInt(SaveDataManager2D.KeyPlanet2Unlocked, 0) == 1 ? 1 : 0;

                default:
                    return 0;
            }
        }

        public bool IsQuestClaimable(int trackIndex, int tierIndex)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount || tierIndex < 0 || tierIndex >= TiersPerTrack)
            {
                return false;
            }
            if (tierClaimed[trackIndex, tierIndex])
            {
                return false;
            }

            int current = GetRawProgressForQuest(trackIndex, tierIndex);
            int target = TierTargets[trackIndex][tierIndex];
            return current >= target;
        }

        public bool IsTrackClaimable(int trackIndex)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount) return false;
            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (IsQuestClaimable(trackIndex, t))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasAnyClaimableQuest()
        {
            for (int i = 0; i < TrackCount; i++)
            {
                for (int t = 0; t < TiersPerTrack; t++)
                {
                    if (IsQuestClaimable(i, t))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool TryClaimQuestByFlatIndex(int flatIndex)
        {
            if (flatIndex < 0 || flatIndex >= TotalTierCount) return false;
            int trackIndex = flatIndex / TiersPerTrack;
            int tierIndex = flatIndex % TiersPerTrack;
            return TryClaimQuestReward(trackIndex, tierIndex);
        }

        public bool TryClaimQuestReward(int trackIndex, int tierIndex)
        {
            if (!IsQuestClaimable(trackIndex, tierIndex))
            {
                return false;
            }

            CompleteTier(trackIndex, tierIndex);
            SaveTrack(trackIndex);
            OnQuestsUpdated?.Invoke();
            return true;
        }

        public bool TryClaimTrackReward(int trackIndex)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount) return false;
            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (IsQuestClaimable(trackIndex, t))
                {
                    return TryClaimQuestReward(trackIndex, t);
                }
            }
            return false;
        }

        private void CompleteTier(int trackIndex, int completedTier)
        {
            tierClaimed[trackIndex, completedTier] = true;
            UpdateLegacySequentialTierCount(trackIndex);

            int xpReward = TierRewards[trackIndex][completedTier];
            string desc = GetStepDescription(trackIndex, completedTier);

            // Quests grant Chef XP ONLY (no Gold), preserving a healthy restaurant Gold economy!
            if (ChefExperienceManager2D.Instance != null)
            {
                ChefExperienceManager2D.Instance.AwardXp(xpReward);
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayDayComplete();
            }

            Vector3 fxCenter = GetActiveViewCenter();
            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayQuestCompleteBurst(fxCenter);
                VFXManager2D.Instance.PlayShootingStarShower();
            }

            if (RoomNavigationManager2D.Instance != null)
            {
                RoomNavigationManager2D.Instance.TriggerCameraShake(0.14f, 0.22f);
            }

            FloatingText2D.Spawn(
                fxCenter + new Vector3(0f, 0.9f, 0f),
                LocalizationManager2D.Format("quest.fx_complete", xpReward),
                new Color(0.45f, 0.94f, 1.0f, 1f),
                3.6f,
                true
            );

            if (GooglePlayGamesManager2D.Instance != null)
            {
                GooglePlayGamesManager2D.Instance.UnlockQuestTierAchievement(trackIndex, completedTier);
                GooglePlayGamesManager2D.Instance.ScheduleCloudSave("quest_complete");
            }

            OnQuestTierCompleted?.Invoke(trackIndex, completedTier, desc, xpReward);
        }

        private static Vector3 GetActiveViewCenter()
        {
            if (RoomNavigationManager2D.Instance != null &&
                RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
            {
                return new Vector3(24f, 0.4f, 0f);
            }
            return new Vector3(0f, 0.4f, 0f);
        }

        public int GetCompletedTiersTotal()
        {
            int total = 0;
            for (int i = 0; i < TrackCount; i++)
            {
                for (int t = 0; t < TiersPerTrack; t++)
                {
                    if (tierClaimed[i, t])
                    {
                        total++;
                    }
                }
            }
            return total;
        }

        public SingleQuestSnapshot GetQuestItemSnapshot(int flatIndex)
        {
            if (flatIndex < 0 || flatIndex >= TotalTierCount)
            {
                return default;
            }

            int trackIndex = flatIndex / TiersPerTrack;
            int tierIndex = flatIndex % TiersPerTrack;

            bool claimed = tierClaimed[trackIndex, tierIndex];
            int target = TierTargets[trackIndex][tierIndex];
            int rawProg = GetRawProgressForQuest(trackIndex, tierIndex);
            int current = claimed ? target : Mathf.Clamp(rawProg, 0, target);
            bool claimable = !claimed && rawProg >= target;
            int reward = TierRewards[trackIndex][tierIndex];

            return new SingleQuestSnapshot
            {
                flatIndex = flatIndex,
                trackIndex = trackIndex,
                tierIndex = tierIndex,
                isClaimed = claimed,
                isClaimable = claimable,
                categoryTitle = LocalizationManager2D.Get($"quest.m{trackIndex}.title"),
                description = GetStepDescription(trackIndex, tierIndex),
                currentProgress = current,
                targetProgress = target,
                reward = reward,
                ratio = target > 0 ? Mathf.Clamp01((float)current / target) : 1f
            };
        }

        public QuestTrackSnapshot GetTrackSnapshot(int trackIndex)
        {
            if (trackIndex < 0 || trackIndex >= TrackCount)
            {
                return default;
            }

            int activeTier = TiersPerTrack;
            for (int t = 0; t < TiersPerTrack; t++)
            {
                if (!tierClaimed[trackIndex, t])
                {
                    activeTier = t;
                    break;
                }
            }

            bool allDone = activeTier >= TiersPerTrack;
            int displayTier = allDone ? TiersPerTrack - 1 : activeTier;
            int target = TierTargets[trackIndex][displayTier];
            int rawProg = GetRawProgressForQuest(trackIndex, displayTier);
            int current = allDone ? target : Mathf.Clamp(rawProg, 0, target);
            int reward = allDone ? 0 : TierRewards[trackIndex][displayTier];
            bool claimable = !allDone && IsQuestClaimable(trackIndex, displayTier);

            return new QuestTrackSnapshot
            {
                trackIndex = trackIndex,
                tier = trackTiers[trackIndex],
                isAllComplete = allDone,
                isClaimable = claimable,
                title = LocalizationManager2D.Get($"quest.m{trackIndex}.title"),
                description = allDone
                    ? LocalizationManager2D.Get("quest.done_label")
                    : GetStepDescription(trackIndex, displayTier),
                currentProgress = current,
                targetProgress = target,
                nextReward = reward,
                ratio = target > 0 ? Mathf.Clamp01((float)current / target) : 1f
            };
        }

        public string GetStepDescription(int trackIndex, int tierIndex)
        {
            int safeTier = Mathf.Clamp(tierIndex, 0, TiersPerTrack - 1);
            if (trackIndex == 3)
            {
                return LocalizationManager2D.Get($"quest.m3.s{safeTier}");
            }

            int target = TierTargets[trackIndex][safeTier];
            return LocalizationManager2D.Format($"quest.m{trackIndex}.desc", target);
        }
    }
}

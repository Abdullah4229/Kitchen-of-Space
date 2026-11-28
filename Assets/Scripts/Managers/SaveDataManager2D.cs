using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Central registry of all persistent PlayerPrefs keys and the safe "Reset Progress" routine.
    /// Progress keys (credits, tables, waiter, served count) are wiped on reset;
    /// settings keys (language, audio) are intentionally preserved so the player keeps their preferences.
    /// </summary>
    public static class SaveDataManager2D
    {
        // Progress
        public const string KeyCredits = "SpaceKitchen_Credits";
        public const string KeyWaiterHired = "SpaceKitchen_WaiterHired";
        public const string KeyWaiterRemainingDeliveries = "SpaceKitchen_WaiterRemainingDeliveries";
        public const string KeyWaiterMaxDeliveries = "SpaceKitchen_WaiterMaxDeliveries";
        public const string KeyServedCount = "SpaceKitchen_ServedCount";
        public const string KeyTutorialCompleted = "SpaceKitchen_TutorialCompleted";
        public const string KeyTableUnlockedPrefix = "SpaceKitchen_TableUnlocked_";
        public const string KeyTableDecorPrefix = "SpaceKitchen_TableDecor_";
        public const string KeyDishUnlockedPrefix = "SpaceKitchen_DishUnlocked_";
        public const string KeyQuestTierPrefix = "SpaceKitchen_QuestTier_";
        public const string KeyQuestProgPrefix = "SpaceKitchen_QuestProg_";
        public const string KeyChefXp = "SpaceKitchen_ChefXP";
        public const string KeyChefApprovedRank = "SpaceKitchen_ChefApprovedRank";
        public const string KeyPlanet2Unlocked = "SpaceKitchen_Planet2Unlocked";
        public const string KeyCurrentPlanetIndex = "SpaceKitchen_CurrentPlanetIndex";
        public const string KeySweetTableUnlockedPrefix = "SpaceKitchen_SweetTableUnlocked_";
        public const string KeySweetWaiterHired = "SpaceKitchen_SweetWaiterHired";
        public const string KeySweetWaiterRemaining = "SpaceKitchen_SweetWaiterRemaining";
        public const string KeySweetWaiterMax = "SpaceKitchen_SweetWaiterMax";
        public const string KeyGpgsConnectBonusClaimed = "SpaceKitchen_GPGS_ConnectBonusClaimed_v3";
        public const string KeyGpgsDailySyncDate = "SpaceKitchen_GPGS_DailySyncDate";
        public const int MaxTableCount = 8;
        public const int MaxQuestTrackCount = 4;

        // Settings
        public const string KeyLanguage = Localization.LocalizationManager2D.PrefsKeyLanguage;
        public const string KeyAdDifficulty = "SpaceKitchen_AdDifficulty";
        public const string KeySfxVolume = "SpaceKitchen_SfxVolume";
        public const string KeyMusicVolume = "SpaceKitchen_MusicVolume";
        public const string KeySfxMuted = "SpaceKitchen_SfxMuted";
        public const string KeyMusicMuted = "SpaceKitchen_MusicMuted";

        // Intro & Cloud / Google Play Games
        public const string KeyIntroCinematicPlayed = "SpaceKitchen_IntroCinematicPlayed";
        public const string KeyGpgsUserConnected = "SpaceKitchen_GPGS_UserConnected";
        public const string KeyCloudSnapshotCache = "SpaceKitchen_CloudSnapshotCache";

        // One-shot flag consumed by the main menu after a reset reload
        private const string KeyPendingResetNotice = "SpaceKitchen_PendingResetNotice";

        [System.Serializable]
        public class CloudSaveSnapshot
        {
            public int version = 1;
            public int credits = 30;
            public int totalServed;
            public bool tutorialCompleted;
            public bool burgerUnlocked;
            public bool menemenUnlocked;
            public bool stewUnlocked;
            public bool waiterHired;
            public int waiterRemaining;
            public int waiterMax;
            public bool[] tableUnlocked = new bool[MaxTableCount];
            public int[] tableDecor = new int[MaxTableCount];
            public int[] questTiers = new int[MaxQuestTrackCount];
            public int[] questProgress = new int[MaxQuestTrackCount];
            public int chefXp;
            public int chefApprovedRank = 1;
            public bool planet2Unlocked;
            public bool souffleUnlocked;
            public bool sundaeUnlocked;
            public bool sweetWaiterHired;
            public bool[] sweetTableUnlocked = new bool[MaxTableCount];
            public bool gpgsConnectBonusClaimed;
            public long savedAtUtcTicks;

            public int ComputeProgressScore()
            {
                int score = credits + totalServed * 25 + chefXp * 2;
                if (tutorialCompleted) score += 50;
                if (burgerUnlocked) score += 200;
                if (menemenUnlocked) score += 400;
                if (stewUnlocked) score += 600;
                if (waiterHired) score += 150;
                if (planet2Unlocked) score += 1000;
                if (tableUnlocked != null)
                {
                    for (int i = 0; i < tableUnlocked.Length; i++)
                    {
                        if (tableUnlocked[i]) score += 120;
                    }
                }
                if (questTiers != null)
                {
                    for (int i = 0; i < questTiers.Length; i++)
                    {
                        score += questTiers[i] * 300;
                    }
                }
                return score;
            }
        }

        public static bool HasPlayedIntroCinematic()
        {
            return PlayerPrefs.GetInt(KeyIntroCinematicPlayed, 0) == 1;
        }

        public static void SetIntroCinematicPlayed(bool played)
        {
            PlayerPrefs.SetInt(KeyIntroCinematicPlayed, played ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool IsGpgsUserConnected()
        {
            return PlayerPrefs.GetInt(KeyGpgsUserConnected, 0) == 1;
        }

        public static void SetGpgsUserConnected(bool connected)
        {
            PlayerPrefs.SetInt(KeyGpgsUserConnected, connected ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static CloudSaveSnapshot CaptureLocalSnapshot()
        {
            var snap = new CloudSaveSnapshot
            {
                credits = Mathf.Max(0, PlayerPrefs.GetInt(KeyCredits, 30)),
                totalServed = Mathf.Max(0, PlayerPrefs.GetInt(KeyServedCount, 0)),
                tutorialCompleted = PlayerPrefs.GetInt(KeyTutorialCompleted, 0) == 1,
                burgerUnlocked = PlayerPrefs.GetInt(KeyDishUnlockedPrefix + (int)Entities.IngredientType.SpaceBurger, 0) == 1,
                menemenUnlocked = PlayerPrefs.GetInt(KeyDishUnlockedPrefix + (int)Entities.IngredientType.SpaceMenemen, 0) == 1,
                stewUnlocked = PlayerPrefs.GetInt(KeyDishUnlockedPrefix + (int)Entities.IngredientType.CosmicStew, 0) == 1,
                waiterHired = PlayerPrefs.GetInt(KeyWaiterHired, 0) == 1,
                waiterRemaining = Mathf.Max(0, PlayerPrefs.GetInt(KeyWaiterRemainingDeliveries, 0)),
                waiterMax = Mathf.Max(0, PlayerPrefs.GetInt(KeyWaiterMaxDeliveries, 0)),
                chefXp = Mathf.Max(0, PlayerPrefs.GetInt(KeyChefXp, 0)),
                chefApprovedRank = Mathf.Clamp(PlayerPrefs.GetInt(KeyChefApprovedRank, 1), 1, ChefExperienceManager2D.MaxRank),
                planet2Unlocked = PlayerPrefs.GetInt(KeyPlanet2Unlocked, 0) == 1,
                souffleUnlocked = PlayerPrefs.GetInt(KeyDishUnlockedPrefix + (int)Entities.IngredientType.GalacticSouffle, 0) == 1,
                sundaeUnlocked = PlayerPrefs.GetInt(KeyDishUnlockedPrefix + (int)Entities.IngredientType.StarSundae, 0) == 1,
                sweetWaiterHired = PlayerPrefs.GetInt(KeySweetWaiterHired, 0) == 1,
                gpgsConnectBonusClaimed = PlayerPrefs.GetInt(KeyGpgsConnectBonusClaimed, 0) == 1,
                savedAtUtcTicks = System.DateTime.UtcNow.Ticks
            };

            for (int i = 0; i < MaxTableCount; i++)
            {
                snap.tableUnlocked[i] = PlayerPrefs.GetInt(KeyTableUnlockedPrefix + i, 0) == 1;
                snap.sweetTableUnlocked[i] = PlayerPrefs.GetInt(KeySweetTableUnlockedPrefix + i, 0) == 1;
                snap.tableDecor[i] = Mathf.Max(0, PlayerPrefs.GetInt(KeyTableDecorPrefix + i, 0));
            }

            for (int i = 0; i < MaxQuestTrackCount; i++)
            {
                snap.questTiers[i] = Mathf.Max(0, PlayerPrefs.GetInt(KeyQuestTierPrefix + i, 0));
                snap.questProgress[i] = Mathf.Max(0, PlayerPrefs.GetInt(KeyQuestProgPrefix + i, 0));
            }

            return snap;
        }

        public static string ExportCloudSaveJson()
        {
            return UnityEngine.JsonUtility.ToJson(CaptureLocalSnapshot());
        }

        public static bool ImportAndMergeCloudSaveJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            CloudSaveSnapshot incoming;
            try
            {
                incoming = UnityEngine.JsonUtility.FromJson<CloudSaveSnapshot>(json);
            }
            catch (System.Exception)
            {
                return false;
            }

            if (incoming == null)
            {
                return false;
            }

            int localCredits = Mathf.Max(0, PlayerPrefs.GetInt(KeyCredits, 30));
            PlayerPrefs.SetInt(KeyCredits, Mathf.Max(localCredits, incoming.credits));

            int localServed = Mathf.Max(0, PlayerPrefs.GetInt(KeyServedCount, 0));
            PlayerPrefs.SetInt(KeyServedCount, Mathf.Max(localServed, incoming.totalServed));

            if (incoming.tutorialCompleted || PlayerPrefs.GetInt(KeyTutorialCompleted, 0) == 1)
            {
                PlayerPrefs.SetInt(KeyTutorialCompleted, 1);
            }

            MergeDishUnlock(Entities.IngredientType.SpaceBurger, incoming.burgerUnlocked);
            MergeDishUnlock(Entities.IngredientType.SpaceMenemen, incoming.menemenUnlocked);
            MergeDishUnlock(Entities.IngredientType.CosmicStew, incoming.stewUnlocked);
            MergeDishUnlock(Entities.IngredientType.GalacticSouffle, incoming.souffleUnlocked);
            MergeDishUnlock(Entities.IngredientType.StarSundae, incoming.sundaeUnlocked);

            if (incoming.sweetWaiterHired || PlayerPrefs.GetInt(KeySweetWaiterHired, 0) == 1)
            {
                PlayerPrefs.SetInt(KeySweetWaiterHired, 1);
            }

            if (incoming.sweetTableUnlocked != null)
            {
                int count = Mathf.Min(MaxTableCount, incoming.sweetTableUnlocked.Length);
                for (int i = 0; i < count; i++)
                {
                    if (incoming.sweetTableUnlocked[i] || PlayerPrefs.GetInt(KeySweetTableUnlockedPrefix + i, 0) == 1)
                    {
                        PlayerPrefs.SetInt(KeySweetTableUnlockedPrefix + i, 1);
                    }
                }
            }

            bool localWaiter = PlayerPrefs.GetInt(KeyWaiterHired, 0) == 1;
            if (incoming.waiterHired || localWaiter)
            {
                PlayerPrefs.SetInt(KeyWaiterHired, 1);
                int localRem = Mathf.Max(0, PlayerPrefs.GetInt(KeyWaiterRemainingDeliveries, 0));
                int localMax = Mathf.Max(0, PlayerPrefs.GetInt(KeyWaiterMaxDeliveries, 0));
                PlayerPrefs.SetInt(KeyWaiterRemainingDeliveries, Mathf.Max(localRem, incoming.waiterRemaining));
                PlayerPrefs.SetInt(KeyWaiterMaxDeliveries, Mathf.Max(localMax, incoming.waiterMax));
            }

            if (incoming.tableUnlocked != null)
            {
                int count = Mathf.Min(MaxTableCount, incoming.tableUnlocked.Length);
                for (int i = 0; i < count; i++)
                {
                    if (incoming.tableUnlocked[i] || PlayerPrefs.GetInt(KeyTableUnlockedPrefix + i, 0) == 1)
                    {
                        PlayerPrefs.SetInt(KeyTableUnlockedPrefix + i, 1);
                    }
                }
            }

            if (incoming.tableDecor != null)
            {
                int count = Mathf.Min(MaxTableCount, incoming.tableDecor.Length);
                for (int i = 0; i < count; i++)
                {
                    int localDecor = Mathf.Max(0, PlayerPrefs.GetInt(KeyTableDecorPrefix + i, 0));
                    PlayerPrefs.SetInt(KeyTableDecorPrefix + i, Mathf.Max(localDecor, incoming.tableDecor[i]));
                }
            }

            for (int i = 0; i < MaxQuestTrackCount; i++)
            {
                int localTier = Mathf.Max(0, PlayerPrefs.GetInt(KeyQuestTierPrefix + i, 0));
                int inTier = (incoming.questTiers != null && i < incoming.questTiers.Length) ? incoming.questTiers[i] : 0;
                int mergedTier = Mathf.Max(localTier, inTier);
                PlayerPrefs.SetInt(KeyQuestTierPrefix + i, mergedTier);

                int localProg = Mathf.Max(0, PlayerPrefs.GetInt(KeyQuestProgPrefix + i, 0));
                int inProg = (incoming.questProgress != null && i < incoming.questProgress.Length) ? incoming.questProgress[i] : 0;
                int mergedProg = mergedTier > localTier
                    ? (mergedTier > inTier ? Mathf.Max(localProg, inProg) : inProg)
                    : (inTier > localTier ? inProg : Mathf.Max(localProg, inProg));
                PlayerPrefs.SetInt(KeyQuestProgPrefix + i, Mathf.Max(0, mergedProg));
            }

            int localXp = Mathf.Max(0, PlayerPrefs.GetInt(KeyChefXp, 0));
            PlayerPrefs.SetInt(KeyChefXp, Mathf.Max(localXp, incoming.chefXp));

            int localRank = Mathf.Clamp(PlayerPrefs.GetInt(KeyChefApprovedRank, 1), 1, ChefExperienceManager2D.MaxRank);
            int inRank = Mathf.Clamp(incoming.chefApprovedRank > 0 ? incoming.chefApprovedRank : 1, 1, ChefExperienceManager2D.MaxRank);
            PlayerPrefs.SetInt(KeyChefApprovedRank, Mathf.Max(localRank, inRank));

            if (incoming.planet2Unlocked || PlayerPrefs.GetInt(KeyPlanet2Unlocked, 0) == 1)
            {
                PlayerPrefs.SetInt(KeyPlanet2Unlocked, 1);
            }

            if (incoming.gpgsConnectBonusClaimed || PlayerPrefs.GetInt(KeyGpgsConnectBonusClaimed, 0) == 1)
            {
                PlayerPrefs.SetInt(KeyGpgsConnectBonusClaimed, 1);
            }

            PlayerPrefs.Save();
            return true;
        }

        private static void MergeDishUnlock(Entities.IngredientType dishType, bool unlockedInCloud)
        {
            string key = KeyDishUnlockedPrefix + (int)dishType;
            if (unlockedInCloud || PlayerPrefs.GetInt(key, 0) == 1)
            {
                PlayerPrefs.SetInt(key, 1);
            }
        }

        /// <summary>
        /// Deletes every gameplay progress key while keeping language and audio settings.
        /// </summary>
        public static void DeleteProgressKeys()
        {
            PlayerPrefs.DeleteKey(KeyCredits);
            PlayerPrefs.DeleteKey(KeyWaiterHired);
            PlayerPrefs.DeleteKey(KeyWaiterRemainingDeliveries);
            PlayerPrefs.DeleteKey(KeyWaiterMaxDeliveries);
            PlayerPrefs.DeleteKey(KeySweetWaiterHired);
            PlayerPrefs.DeleteKey(KeySweetWaiterRemaining);
            PlayerPrefs.DeleteKey(KeySweetWaiterMax);
            PlayerPrefs.DeleteKey(KeyServedCount);
            PlayerPrefs.DeleteKey(KeyTutorialCompleted);
            for (int i = 1; i <= MaxTableCount; i++)
            {
                PlayerPrefs.DeleteKey(KeyTableUnlockedPrefix + i);
                PlayerPrefs.DeleteKey(KeySweetTableUnlockedPrefix + i);
                PlayerPrefs.DeleteKey(KeyTableDecorPrefix + i);
            }
            for (int i = 0; i < MaxQuestTrackCount; i++)
            {
                PlayerPrefs.DeleteKey(KeyQuestTierPrefix + i);
                PlayerPrefs.DeleteKey(KeyQuestProgPrefix + i);
                for (int t = 0; t < 3; t++)
                {
                    PlayerPrefs.DeleteKey($"SpaceKitchen_QuestClaimed_{i}_{t}");
                }
            }
            foreach (Entities.IngredientType type in System.Enum.GetValues(typeof(Entities.IngredientType)))
            {
                PlayerPrefs.DeleteKey(KeyDishUnlockedPrefix + (int)type);
            }
            PlayerPrefs.DeleteKey(KeyIntroCinematicPlayed);
            PlayerPrefs.DeleteKey(KeyChefXp);
            PlayerPrefs.DeleteKey(KeyChefApprovedRank);
            PlayerPrefs.DeleteKey(KeyPlanet2Unlocked);
            PlayerPrefs.DeleteKey(KeyCurrentPlanetIndex);
            PlayerPrefs.DeleteKey(KeyCloudSnapshotCache);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Wipes progress and reloads the active scene so every system boots from a clean state.
        /// </summary>
        public static void ResetProgressAndReload()
        {
            // Prevent the GameManager from re-saving the old credit value during scene teardown.
            if (GameManager2D.Instance != null)
            {
                GameManager2D.Instance.SuppressSaving();
            }

            DeleteProgressKeys();
            PlayerPrefs.SetInt(KeyPendingResetNotice, 1);
            PlayerPrefs.Save();

            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }

        /// <summary>
        /// Returns true once after a reset reload, so the UI can confirm the reset to the player.
        /// </summary>
        public static bool ConsumePendingResetNotice()
        {
            if (PlayerPrefs.GetInt(KeyPendingResetNotice, 0) != 1) return false;
            PlayerPrefs.DeleteKey(KeyPendingResetNotice);
            PlayerPrefs.Save();
            return true;
        }
    }
}

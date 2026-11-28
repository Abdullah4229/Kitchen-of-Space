using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Gentle, non-blocking connectivity & Google Play Games encouragement helper (Section 1.3).
    /// Never locks or pauses gameplay when offline so the player's flow is never broken.
    /// Instead, when the player returns online, it automatically triggers Google Play Games
    /// silent sign-in, cloud save sync, and leaderboard/achievement sync.
    /// </summary>
    [DisallowMultipleComponent]
    public class InternetConnectionGuard2D : MonoBehaviour
    {
        public static InternetConnectionGuard2D Instance { get; private set; }

        private const float CheckIntervalSeconds = 4.0f;

        private float checkTimer;
        private bool wasOnlineLastCheck = true;

        public static bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;
            var go = new GameObject("InternetConnectionGuard2D");
            DontDestroyOnLoad(go);
            go.AddComponent<InternetConnectionGuard2D>();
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
            wasOnlineLastCheck = IsOnline;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            checkTimer -= Time.unscaledDeltaTime;
            if (checkTimer <= 0f)
            {
                checkTimer = CheckIntervalSeconds;
                bool onlineNow = IsOnline;

                // When player reconnects to the internet, gently auto-sync Play Games & Cloud Save in the background
                if (onlineNow && !wasOnlineLastCheck)
                {
                    if (GooglePlayGamesManager2D.Instance != null)
                    {
                        GooglePlayGamesManager2D.Instance.ScheduleCloudSave("internet_reconnected");
                    }
                }

                wasOnlineLastCheck = onlineNow;
            }
        }
    }
}


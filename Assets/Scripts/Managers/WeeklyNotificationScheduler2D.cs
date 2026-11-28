using System;
using UnityEngine;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Automatically schedules non-intrusive twice-weekly local notifications (Section 3.1):
    /// - One on Wednesday at 19:30 local time
    /// - One on Sunday at 19:30 local time
    /// Uses native Android AlarmManager + SpaceKitchenNotificationReceiver with zero external package overhead.
    /// Automatically refreshes notification text whenever the player switches language (EN / TR / PT-BR).
    /// </summary>
    [DisallowMultipleComponent]
    public class WeeklyNotificationScheduler2D : MonoBehaviour
    {
        public static WeeklyNotificationScheduler2D Instance { get; private set; }

        private const int NotificationIdWednesday = 2103;
        private const int NotificationIdSunday = 2107;
        private const int TargetHourLocal = 19;
        private const int TargetMinuteLocal = 30;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;
            var go = new GameObject("WeeklyNotificationScheduler2D");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<WeeklyNotificationScheduler2D>();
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
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
        }

        private void Start()
        {
            RequestNotificationPermissionIfNeeded();
            ScheduleTwiceWeeklyNotifications();
        }

        private static void RequestNotificationPermissionIfNeeded()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                const string PostNotificationsPerm = "android.permission.POST_NOTIFICATIONS";
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(PostNotificationsPerm))
                {
                    UnityEngine.Android.Permission.RequestUserPermission(PostNotificationsPerm);
                }
            }
            catch (Exception)
            {
                // Ignored on pre-Android 13 devices
            }
#endif
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ScheduleTwiceWeeklyNotifications();
            }
        }

        private void OnDestroy()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            ScheduleTwiceWeeklyNotifications();
        }

        public void ScheduleTwiceWeeklyNotifications()
        {
            DateTime nowLocal = DateTime.Now;

            DateTime nextWednesday = ComputeNextDayOfWeek(nowLocal, DayOfWeek.Wednesday, TargetHourLocal, TargetMinuteLocal);
            DateTime nextSunday = ComputeNextDayOfWeek(nowLocal, DayOfWeek.Sunday, TargetHourLocal, TargetMinuteLocal);

            string wedTitle = LocalizationManager2D.Get("notif.wed_title");
            string wedBody = LocalizationManager2D.Get("notif.wed_body");

            string sunTitle = LocalizationManager2D.Get("notif.sun_title");
            string sunBody = LocalizationManager2D.Get("notif.sun_body");

            ScheduleAndroidAlarm(NotificationIdWednesday, nextWednesday, wedTitle, wedBody);
            ScheduleAndroidAlarm(NotificationIdSunday, nextSunday, sunTitle, sunBody);
        }

        private static DateTime ComputeNextDayOfWeek(DateTime fromLocal, DayOfWeek targetDay, int hour, int minute)
        {
            int daysAhead = ((int)targetDay - (int)fromLocal.DayOfWeek + 7) % 7;
            DateTime candidate = new DateTime(fromLocal.Year, fromLocal.Month, fromLocal.Day, hour, minute, 0, DateTimeKind.Local)
                .AddDays(daysAhead);

            // If today is the target day and the time has already passed (or is within the next 20 minutes), schedule for next week
            if (candidate <= fromLocal.AddMinutes(20))
            {
                candidate = candidate.AddDays(7);
            }

            return candidate;
        }

        private static void ScheduleAndroidAlarm(int notificationId, DateTime targetLocalTime, string title, string body)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                DateTimeOffset dto = new DateTimeOffset(targetLocalTime);
                long triggerAtMillis = dto.ToUnixTimeMilliseconds();

                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                using (var receiverClass = new AndroidJavaClass("com.ucgen6.kitchenofspace.SpaceKitchenNotificationReceiver"))
                using (var intent = new AndroidJavaObject("android.content.Intent", context, receiverClass))
                {
                    intent.Call<AndroidJavaObject>("putExtra", "notification_id", notificationId);
                    intent.Call<AndroidJavaObject>("putExtra", "title", title);
                    intent.Call<AndroidJavaObject>("putExtra", "body", body);

                    // FLAG_UPDATE_CURRENT (134217728) | FLAG_IMMUTABLE (67108864) = 201326592
                    const int PendingIntentFlags = 134217728 | 67108864;
                    using (var pendingIntentClass = new AndroidJavaClass("android.app.PendingIntent"))
                    using (var pendingIntent = pendingIntentClass.CallStatic<AndroidJavaObject>(
                        "getBroadcast", context, notificationId, intent, PendingIntentFlags))
                    using (var alarmManager = context.Call<AndroidJavaObject>("getSystemService", "alarm"))
                    {
                        if (alarmManager != null && pendingIntent != null)
                        {
                            // RTC_WAKEUP = 0
                            alarmManager.Call("setAndAllowWhileIdle", 0, triggerAtMillis, pendingIntent);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (Debug.isDebugBuild)
                {
                    Debug.LogWarning($"[WeeklyNotificationScheduler2D] Could not schedule alarm {notificationId}: {e.Message}");
                }
            }
#endif
        }
    }
}

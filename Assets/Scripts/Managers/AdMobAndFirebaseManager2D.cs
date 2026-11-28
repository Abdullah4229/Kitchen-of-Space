using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpaceKitchen.Localization;

#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

#if FIREBASE_ANALYTICS
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

#if FIREBASE_MESSAGING
using Firebase.Messaging;
#endif

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Central manager for:
    /// 1. AdMob Rewarded Ads with Smart Just-In-Time (JIT) Preloading:
    ///    - Never requests an ad at startup (protects AdMob Show Rate / Match Rate during the first 7 no-ad minutes).
    ///    - Preloads the Rewarded Ad ONLY 15 seconds before the 2x offer appears, when the player opens the 2x question modal,
    ///      or when the Robot Waiter has 2 deliveries left before breaking down.
    ///    - Reuses any already-loaded ad without duplicate requests, and shows with 0s wait time when the player clicks Watch.
    /// 2. Firebase Analytics:
    ///    - Tracks ad offer impressions, side-box clicks, Watch clicks, Close/Dismiss clicks, and completed rewards.
    ///    - Tracks active game language (TR / EN / PT-BR) both as a User Property ("game_language") and event ("language_selected").
    ///    - Tracks AdMob paid events ("ad_impression") and key economy milestones (dish unlock, table unlock, waiter hire/repair).
    /// 3. Firebase Cloud Messaging (Push Notifications):
    ///    - Initializes FCM, requests Android 13+ notification permission, and subscribes to language topics
    ///      ("topic_all", "topic_lang_tr", "topic_lang_en", "topic_lang_pt") so targeted notifications can be sent per language.
    ///
    /// Note on SDK Activation:
    /// Add Scripting Define Symbols in Player Settings once the packages are imported:
    ///   - GOOGLE_MOBILE_ADS   (when Google Mobile Ads Unity Plugin is imported)
    ///   - FIREBASE_ANALYTICS  (when FirebaseAnalytics.unitypackage is imported)
    ///   - FIREBASE_MESSAGING  (when FirebaseMessaging.unitypackage is imported)
    /// Without those symbols, this manager runs in safe Editor/Dev simulation mode with detailed console logs.
    /// </summary>
    [DisallowMultipleComponent]
    public class AdMobAndFirebaseManager2D : MonoBehaviour
    {
        public static AdMobAndFirebaseManager2D Instance { get; private set; }

        public const string PlacementDoubleEarnings = "2x_earnings";
        public const string PlacementWaiterRepair = "waiter_repair";

        private const string ProductionAndroidRewardedId = "ca-app-pub-5465511296963451/4872526959";
        private const string ProductionAndroidBannerId = "ca-app-pub-5465511296963451/6810734086";

        [Header("AdMob Rewarded Ad Unit IDs")]
        [Tooltip("Production Android Rewarded Ad Unit ID from AdMob Console.")]
        [SerializeField] private string androidRewardedAdUnitId = ProductionAndroidRewardedId;
        [Tooltip("Replace with your production iOS Rewarded Ad Unit ID from AdMob Console before release.")]
        private string iosRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";     // Official Google Test ID

        [Header("AdMob Bottom Banner Ad Unit IDs (Kitchen & Service Room Only)")]
        [Tooltip("Production Android Banner Ad Unit ID from AdMob Console.")]
        [SerializeField] private string androidBannerAdUnitId = ProductionAndroidBannerId;
        [SerializeField] private string iosBannerAdUnitId = "ca-app-pub-3940256099942544/2934735716";
        [Tooltip("Seconds after SampleScene starts before the bottom banner ad is displayed.")]
        [SerializeField] private float bannerShowDelaySeconds = 90f;

        [Header("Smart JIT Preload Settings")]
        [Tooltip("How many seconds before the 2x offer appears should we preload the Rewarded Ad?")]
        [SerializeField] private float jitPreloadLeadSeconds = 15f;
        [Tooltip("Maximum time (seconds) to wait if the player clicks Watch while a preload is still downloading.")]
        [SerializeField] private float maxWaitIfLoadingSeconds = 3.0f;
        [Tooltip("Ad cache expiration in seconds (AdMob rewarded ads expire after ~55 minutes).")]
        [SerializeField] private float adCacheExpirationSeconds = 55f * 60f;

        [Header("Debug / Editor Logs")]
        [SerializeField] private bool enableDebugLogs = true;

        private bool isAdMobInitialized;
        private bool isFirebaseReady;
        private bool isAdLoading;
        private bool isSimulatingAdReady;
        private float lastAdLoadedRealtime = -9999f;
        private string currentSubscribedLangTopic = string.Empty;

#if GOOGLE_MOBILE_ADS
        private RewardedAd rewardedAd;
        private BannerView bannerView;
#endif
        private bool isBannerVisibleWanted;
        private Coroutine bannerDelayCoroutine;

        public float JitPreloadLeadSeconds => jitPreloadLeadSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("AdMobAndFirebaseManager2D");
            Instance = go.AddComponent<AdMobAndFirebaseManager2D>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            // Always enforce production AdMob Unit IDs on Android (prevents any stale Inspector test ID override)
            if (string.IsNullOrEmpty(androidRewardedAdUnitId) || androidRewardedAdUnitId.Contains("3940256099942544"))
            {
                androidRewardedAdUnitId = ProductionAndroidRewardedId;
            }
            if (string.IsNullOrEmpty(androidBannerAdUnitId) || androidBannerAdUnitId.Contains("3940256099942544"))
            {
                androidBannerAdUnitId = ProductionAndroidBannerId;
            }

            if (Instance != null && Instance != this)
            {
                Instance.androidRewardedAdUnitId = ProductionAndroidRewardedId;
                Instance.androidBannerAdUnitId = ProductionAndroidBannerId;
                Destroy(gameObject);
                return;
            }

            Instance = this;
            androidRewardedAdUnitId = ProductionAndroidRewardedId;
            androidBannerAdUnitId = ProductionAndroidBannerId;
            DontDestroyOnLoad(gameObject);

            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            InitializeFirebaseAndNotifications();
            InitializeAdMobSdkOnly();

            // Log initial language on session start
            LogLanguageState(LocalizationManager2D.CurrentLanguage, isInitialSessionStart: true);
            UpdateBannerVisibilityForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            DestroyCachedRewardedAd();
            DestroyBannerAd();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        // =====================================================================
        // 1. ADMOB INITIALIZATION & SMART JUST-IN-TIME (JIT) PRELOADING
        // =====================================================================

        /// <summary>
        /// Initializes the AdMob SDK at startup WITHOUT requesting an ad yet!
        /// This ensures 0 wasted ad requests during the first 7 minutes while keeping the SDK warm.
        /// </summary>
        private void InitializeAdMobSdkOnly()
        {
#if GOOGLE_MOBILE_ADS
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(initStatus =>
            {
                isAdMobInitialized = true;
                LogDebug("[AdMob] SDK Initialized.");
                if (isBannerVisibleWanted)
                {
                    ShowGameplayBannerAd();
                }
            });
#else
            isAdMobInitialized = true;
            LogDebug("[AdMob-Sim] SDK Initialized in Simulation Mode (Define GOOGLE_MOBILE_ADS when plugin is imported).");
#endif
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpdateBannerVisibilityForScene(scene.name);
        }

        private static bool IsGameplaySceneName(string sceneName)
        {
            return string.Equals(sceneName, GameManager2D.MainPlanetSceneName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, GameManager2D.SweetPlanetSceneName, StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateBannerVisibilityForScene(string sceneName)
        {
            if (bannerDelayCoroutine != null)
            {
                StopCoroutine(bannerDelayCoroutine);
                bannerDelayCoroutine = null;
            }

            bool isGameplayScene = IsGameplaySceneName(sceneName);
            if (isGameplayScene)
            {
                HideGameplayBannerAd();
                bannerDelayCoroutine = StartCoroutine(ShowBannerAfterDelayRoutine(Mathf.Max(0f, bannerShowDelaySeconds)));
            }
            else
            {
                HideGameplayBannerAd();
            }
        }

        private IEnumerator ShowBannerAfterDelayRoutine(float delaySeconds)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                if (!IsGameplaySceneName(SceneManager.GetActiveScene().name))
                {
                    bannerDelayCoroutine = null;
                    yield break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            bannerDelayCoroutine = null;
            if (IsGameplaySceneName(SceneManager.GetActiveScene().name))
            {
                ShowGameplayBannerAd();
            }
        }

        /// <summary>
        /// Shows the bottom banner ad ONLY while in the Kitchen / Service Room (SampleScene).
        /// Floating food items and the Hire Waiter button are inset above this bottom strip to prevent accidental clicks.
        /// </summary>
        public void ShowGameplayBannerAd()
        {
            isBannerVisibleWanted = true;
#if GOOGLE_MOBILE_ADS
            if (!isAdMobInitialized)
            {
                return;
            }

            if (bannerView == null)
            {
                string unitId = GetBannerAdUnitId();
                if (string.IsNullOrEmpty(unitId)) return;

                bannerView = new BannerView(unitId, AdSize.Banner, AdPosition.Bottom);
                bannerView.OnAdPaid += (AdValue adValue) =>
                {
                    if (adValue == null) return;
                    double revenueInUnits = adValue.Value / 1000000.0;
                    LogAdImpressionRevenue(revenueInUnits, adValue.CurrencyCode);
                };
                var request = new AdRequest();
                bannerView.LoadAd(request);
                LogDebug("[AdMob] Bottom Gameplay Banner requested & shown.");
            }
            else
            {
                bannerView.Show();
            }
#endif
        }

        public void HideGameplayBannerAd()
        {
            isBannerVisibleWanted = false;
#if GOOGLE_MOBILE_ADS
            if (bannerView != null)
            {
                bannerView.Hide();
            }
#endif
        }

        public void DestroyBannerAd()
        {
            isBannerVisibleWanted = false;
#if GOOGLE_MOBILE_ADS
            if (bannerView != null)
            {
                bannerView.Destroy();
                bannerView = null;
            }
#endif
        }

        private string GetBannerAdUnitId()
        {
#if UNITY_ANDROID
            return androidBannerAdUnitId;
#elif UNITY_IOS
            return iosBannerAdUnitId;
#else
            return "unused";
#endif
        }

        /// <summary>
        /// Returns true if a Rewarded Ad is currently loaded in memory and has not expired.
        /// </summary>
        public bool IsRewardedAdReady()
        {
            bool notExpired = (Time.realtimeSinceStartup - lastAdLoadedRealtime) < adCacheExpirationSeconds;
#if GOOGLE_MOBILE_ADS
            return rewardedAd != null && rewardedAd.CanShowAd() && notExpired;
#else
            return isSimulatingAdReady && notExpired;
#endif
        }

        /// <summary>
        /// Smart Just-In-Time (JIT) Preload:
        /// Call this ONLY right before an ad offer is shown (e.g., 15s before 2x timer hits 0,
        /// when the player clicks the 2x side box, or when the Robot Waiter has <= 2 deliveries left).
        /// If an ad is already loaded and valid, does nothing (zero duplicate requests!).
        /// </summary>
        public void RequestJitPreloadRewardedAd(string triggerReason)
        {
            if (IsRewardedAdReady())
            {
                // Already have a fresh ad ready in memory! Do not request again.
                return;
            }

            if (isAdLoading)
            {
                return;
            }

            isAdLoading = true;
            LogDebug($"[AdMob] JIT Preloading Rewarded Ad... (Reason: {triggerReason})");
            LogFirebaseEvent("ad_jit_preload_requested", "trigger_reason", triggerReason);

#if GOOGLE_MOBILE_ADS
            if (!isAdMobInitialized)
            {
                isAdLoading = false;
                InitializeAdMobSdkOnly();
                return;
            }

            DestroyCachedRewardedAd();

            string adUnitId = GetRewardedAdUnitId();
            var adRequest = new AdRequest();

            RewardedAd.Load(adUnitId, adRequest, (RewardedAd ad, LoadAdError error) =>
            {
                isAdLoading = false;
                if (error != null || ad == null)
                {
                    LogDebug($"[AdMob] Rewarded Ad failed to preload: {error?.GetMessage()}");
                    LogFirebaseEvent("ad_preload_failed", "reason", error != null ? error.GetMessage() : "null_ad");
                    return;
                }

                rewardedAd = ad;
                lastAdLoadedRealtime = Time.realtimeSinceStartup;
                RegisterRewardedAdCallbacks(rewardedAd);
                LogDebug("[AdMob] Rewarded Ad JIT Preloaded & Ready (0s wait for player)!");
            });
#else
            // Simulation mode: ready immediately
            isAdLoading = false;
            isSimulatingAdReady = true;
            lastAdLoadedRealtime = Time.realtimeSinceStartup;
            LogDebug($"[AdMob-Sim] Rewarded Ad JIT Preloaded & Ready ({triggerReason}).");
#endif
        }

        /// <summary>
        /// Shows the Rewarded Ad for the specified placement ("2x_earnings" or "waiter_repair").
        /// Grants the reward ONLY inside onRewardEarned.
        /// If the ad is still finishes loading on a slow connection, waits up to maxWaitIfLoadingSeconds.
        /// </summary>
        public void ShowRewardedAd(string placement, Action onRewardEarned, Action onAdClosedOrFailed = null)
        {
            LogAdWatchClicked(placement);
            StartCoroutine(ShowRewardedAdRoutine(placement, onRewardEarned, onAdClosedOrFailed));
        }

        private IEnumerator ShowRewardedAdRoutine(string placement, Action onRewardEarned, Action onAdClosedOrFailed)
        {
            // If neither ready nor loading, trigger an immediate load
            if (!IsRewardedAdReady() && !isAdLoading)
            {
                RequestJitPreloadRewardedAd("immediate_" + placement);
            }

            // If a load is currently in flight (e.g. slow connection), wait briefly (unscaled time because game may be paused)
            float waited = 0f;
            while (isAdLoading && !IsRewardedAdReady() && waited < maxWaitIfLoadingSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

#if GOOGLE_MOBILE_ADS
            if (rewardedAd != null && rewardedAd.CanShowAd())
            {
                bool rewardEarnedFlag = false;

                void HandleAdClosed()
                {
                    rewardedAd.OnAdFullScreenContentClosed -= HandleAdClosed;
                    DestroyCachedRewardedAd();

                    if (rewardEarnedFlag)
                    {
                        LogAdRewardCompleted(placement);
                        onRewardEarned?.Invoke();
                    }
                    else
                    {
                        LogAdClosedEarlyOrFailed(placement, "closed_before_reward");
                        onAdClosedOrFailed?.Invoke();
                    }
                }

                void HandleAdFailedToShow(AdError adError)
                {
                    rewardedAd.OnAdFullScreenContentFailed -= HandleAdFailedToShow;
                    DestroyCachedRewardedAd();
                    LogAdClosedEarlyOrFailed(placement, adError != null ? adError.GetMessage() : "show_failed");
                    onAdClosedOrFailed?.Invoke();
                }

                rewardedAd.OnAdFullScreenContentClosed += HandleAdClosed;
                rewardedAd.OnAdFullScreenContentFailed += HandleAdFailedToShow;

                rewardedAd.Show((Reward reward) =>
                {
                    rewardEarnedFlag = true;
                });
            }
            else
            {
                LogDebug($"[AdMob] Ad not ready after {waited:F1}s for placement '{placement}'.");
                LogAdClosedEarlyOrFailed(placement, "not_ready_timeout");
                onAdClosedOrFailed?.Invoke();
            }
#else
            // Editor / Pre-SDK Simulation Mode: grant reward immediately so gameplay flow can be tested seamlessly
            isSimulatingAdReady = false;
            LogDebug($"[AdMob-Sim] Showing Simulated Rewarded Ad for '{placement}' -> Reward Granted!");
            LogAdRewardCompleted(placement);
            onRewardEarned?.Invoke();
#endif
        }

        private string GetRewardedAdUnitId()
        {
#if UNITY_ANDROID
            return androidRewardedAdUnitId;
#elif UNITY_IOS
            return iosRewardedAdUnitId;
#else
            return "unused";
#endif
        }

        private void DestroyCachedRewardedAd()
        {
#if GOOGLE_MOBILE_ADS
            if (rewardedAd != null)
            {
                rewardedAd.Destroy();
                rewardedAd = null;
            }
#endif
            isSimulatingAdReady = false;
        }

#if GOOGLE_MOBILE_ADS
        private void RegisterRewardedAdCallbacks(RewardedAd ad)
        {
            // Forward AdMob Impression-Level Ad Revenue (ILAR) directly to Firebase "ad_impression" event
            ad.OnAdPaid += (AdValue adValue) =>
            {
                if (adValue == null) return;
                double revenueInUnits = adValue.Value / 1000000.0; // AdMob reports in micro-units
                LogAdImpressionRevenue(revenueInUnits, adValue.CurrencyCode);
            };
        }
#endif

        // =====================================================================
        // 2. FIREBASE ANALYTICS & CLOUD MESSAGING (PUSH NOTIFICATIONS)
        // =====================================================================

        private void InitializeFirebaseAndNotifications()
        {
            RequestAndroidNotificationPermissionIfNeeded();

#if FIREBASE_ANALYTICS || FIREBASE_MESSAGING
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var status = task.Result;
                if (status == DependencyStatus.Available)
                {
                    isFirebaseReady = true;
                    LogDebug("[Firebase] Dependencies available and initialized.");

#if FIREBASE_ANALYTICS
                    if (!Application.isEditor)
                    {
                        try
                        {
                            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                            ApplyLanguageUserProperty(LocalizationManager2D.CurrentLanguage);
                        }
                        catch (Exception ex)
                        {
                            LogDebug($"[Firebase Analytics] Init warning: {ex.Message}");
                        }
                    }
                    else
                    {
                        LogDebug("[Firebase Analytics] Running in Unity Editor: Analytics simulated.");
                    }
#endif

#if FIREBASE_MESSAGING
                    if (!Application.isEditor)
                    {
                        try
                        {
                            FirebaseMessaging.TokenReceived += OnFirebaseTokenReceived;
                            FirebaseMessaging.MessageReceived += OnFirebaseMessageReceived;
                            FirebaseMessaging.TokenRegistrationOnInitEnabled = true;
                            UpdateNotificationLanguageTopic(LocalizationManager2D.CurrentLanguage);
                        }
                        catch (Exception ex)
                        {
                            LogDebug($"[FCM] Init warning: {ex.Message}");
                        }
                    }
                    else
                    {
                        LogDebug("[FCM] Running in Unity Editor: Push Notifications simulated.");
                    }
#endif
                }
                else
                {
                    LogDebug($"[Firebase] Could not resolve dependencies: {status}");
                }
            });
#else
            isFirebaseReady = true;
            LogDebug("[Firebase-Sim] Analytics & Push Notification Manager active in Simulation Mode (Define FIREBASE_ANALYTICS & FIREBASE_MESSAGING when SDKs are imported).");
            UpdateNotificationLanguageTopic(LocalizationManager2D.CurrentLanguage);
#endif
        }

        /// <summary>
        /// Requests Android 13+ (API 33+) POST_NOTIFICATIONS runtime permission so push notifications can be displayed.
        /// </summary>
        private void RequestAndroidNotificationPermissionIfNeeded()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    int sdkInt = version.GetStatic<int>("SDK_INT");
                    if (sdkInt >= 33)
                    {
                        const string PostNotificationsPerm = "android.permission.POST_NOTIFICATIONS";
                        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(PostNotificationsPerm))
                        {
                            UnityEngine.Android.Permission.RequestUserPermission(PostNotificationsPerm);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogDebug($"[Notifications] Android 13 permission check warning: {e.Message}");
            }
#endif
        }

#if FIREBASE_MESSAGING
        private void OnFirebaseTokenReceived(object sender, TokenReceivedEventArgs token)
        {
            LogDebug($"[FCM] Push Registration Token received: {token.Token}");
        }

        private void OnFirebaseMessageReceived(object sender, MessageReceivedEventArgs e)
        {
            LogDebug($"[FCM] Push Notification received from: {e.Message.From}");
            LogFirebaseEvent("push_notification_received", "from", e.Message.From ?? "unknown");
        }
#endif

        private void HandleLanguageChanged(GameLanguage newLanguage)
        {
            LogLanguageState(newLanguage, isInitialSessionStart: false);
            UpdateNotificationLanguageTopic(newLanguage);
        }

        public static string GetLanguageIsoCode(GameLanguage language)
        {
            switch (language)
            {
                case GameLanguage.Turkish: return "tr";
                case GameLanguage.Portuguese: return "pt_br";
                default: return "en";
            }
        }

        private void ApplyLanguageUserProperty(GameLanguage language)
        {
            string iso = GetLanguageIsoCode(language);
#if FIREBASE_ANALYTICS
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseAnalytics.SetUserProperty("game_language", iso);
                }
                catch (Exception ex)
                {
                    LogDebug($"[Firebase Analytics] SetUserProperty failed: {ex.Message}");
                }
            }
#endif
            LogDebug($"[Firebase Analytics] UserProperty 'game_language' = '{iso}'");
        }

        private void UpdateNotificationLanguageTopic(GameLanguage language)
        {
            string newTopic = "topic_lang_" + GetLanguageIsoCode(language);
            if (currentSubscribedLangTopic == newTopic) return;

#if FIREBASE_MESSAGING
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseMessaging.SubscribeAsync("topic_all");
                    if (!string.IsNullOrEmpty(currentSubscribedLangTopic))
                    {
                        FirebaseMessaging.UnsubscribeAsync(currentSubscribedLangTopic);
                    }
                    FirebaseMessaging.SubscribeAsync(newTopic);
                }
                catch (Exception ex)
                {
                    LogDebug($"[FCM] Topic subscription failed: {ex.Message}");
                }
            }
#endif
            currentSubscribedLangTopic = newTopic;
            LogDebug($"[FCM] Subscribed to notification topics: 'topic_all' & '{newTopic}'");
        }

        // =====================================================================
        // 3. HIGH-LEVEL ANALYTICS EVENTS FOR AD FUNNEL, LANGUAGE & ECONOMY
        // =====================================================================

        /// <summary>
        /// Updates the per-user "game_language" User Property in Firebase ("tr", "en", or "pt_br").
        /// Because User Properties are stored 1-per-user on the user's profile, switching from Turkish to English
        /// automatically moves that 1 user from "tr" (-1) to "en" (+1) without ever inflating total user counts!
        /// </summary>
        public void LogLanguageState(GameLanguage language, bool isInitialSessionStart)
        {
            ApplyLanguageUserProperty(language);
        }

        /// <summary>
        /// Logged when an ad offer appears on screen ("2x_earnings" side button or "waiter_repair" side panel).
        /// </summary>
        public void LogAdOfferShown(string offerType)
        {
            LogFirebaseEvent("ad_offer_shown", "offer_type", offerType);
        }

        /// <summary>
        /// Logged when the player clicks the sliding "2x Kazanmak İster misin?" side button to open the modal.
        /// </summary>
        public void LogAdSideBoxClicked(string offerType)
        {
            LogFirebaseEvent("ad_side_box_clicked", "offer_type", offerType);
        }

        /// <summary>
        /// Logged when the player clicks the "Watch Ad" button ("2x_earnings" or "waiter_repair").
        /// </summary>
        public void LogAdWatchClicked(string offerType)
        {
            LogFirebaseEvent("ad_watch_clicked", "offer_type", offerType);
        }

        /// <summary>
        /// Logged when the player clicks "CLOSE / KAPAT" on an ad offer without watching the ad.
        /// Compare `ad_watch_clicked` vs `ad_offer_closed` in Firebase to see exact acceptance vs dismissal rate!
        /// </summary>
        public void LogAdOfferClosed(string offerType)
        {
            LogFirebaseEvent("ad_offer_closed", "offer_type", offerType);
        }

        /// <summary>
        /// Logged when the player completes the rewarded video and receives the reward.
        /// </summary>
        public void LogAdRewardCompleted(string offerType)
        {
            LogFirebaseEvent("ad_reward_completed", "offer_type", offerType);
        }

        /// <summary>
        /// Logged if the ad was closed early before earning the reward or failed to display.
        /// </summary>
        public void LogAdClosedEarlyOrFailed(string offerType, string reason)
        {
#if FIREBASE_ANALYTICS
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseAnalytics.LogEvent("ad_closed_or_failed",
                        new Parameter("offer_type", offerType),
                        new Parameter("reason", reason ?? "unknown"));
                }
                catch (Exception ex)
                {
                    LogDebug($"[Firebase Analytics] Event failed: {ex.Message}");
                }
            }
#endif
            LogDebug($"[Firebase Event] ad_closed_or_failed | offer_type={offerType}, reason={reason}");
        }

        /// <summary>
        /// Logs AdMob OnAdPaid micro-revenue directly to Firebase's standard `ad_impression` event.
        /// </summary>
        private void LogAdImpressionRevenue(double value, string currencyCode)
        {
#if FIREBASE_ANALYTICS
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseAnalytics.LogEvent("ad_impression",
                        new Parameter("ad_platform", "AdMob"),
                        new Parameter("ad_format", "rewarded"),
                        new Parameter("value", value),
                        new Parameter("currency", string.IsNullOrEmpty(currencyCode) ? "USD" : currencyCode));
                }
                catch (Exception ex)
                {
                    LogDebug($"[Firebase Analytics] Event failed: {ex.Message}");
                }
            }
#endif
            LogDebug($"[Firebase Event] ad_impression | value={value:F6} {currencyCode}");
        }

        /// <summary>
        /// Logs economy progression events (unlocking tables, unlocking dishes, hiring/repairing waiter).
        /// </summary>
        public void LogEconomyMilestone(string milestoneType, string itemName, int goldSpent)
        {
#if FIREBASE_ANALYTICS
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseAnalytics.LogEvent("economy_milestone",
                        new Parameter("milestone_type", milestoneType),
                        new Parameter("item_name", itemName),
                        new Parameter("gold_spent", goldSpent));
                }
                catch (Exception ex)
                {
                    LogDebug($"[Firebase Analytics] Event failed: {ex.Message}");
                }
            }
#endif
            LogDebug($"[Firebase Event] economy_milestone | type={milestoneType}, item={itemName}, gold={goldSpent}");
        }

        private void LogFirebaseEvent(string eventName, string paramKey, string paramValue)
        {
#if FIREBASE_ANALYTICS
            if (isFirebaseReady && !Application.isEditor)
            {
                try
                {
                    FirebaseAnalytics.LogEvent(eventName, new Parameter(paramKey, paramValue ?? string.Empty));
                }
                catch (Exception ex)
                {
                    LogDebug($"[Firebase Analytics] Event failed: {ex.Message}");
                }
            }
#endif
            LogDebug($"[Firebase Event] {eventName} | {paramKey}={paramValue}");
        }

        private void LogDebug(string message)
        {
            if (!enableDebugLogs) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(message);
#endif
        }
    }
}

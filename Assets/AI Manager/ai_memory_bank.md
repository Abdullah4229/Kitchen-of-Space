# Kitchen of Space - AI Memory Bank & Troubleshooting Reference (v3.0)

## 1. Project Identity & Core Configuration
- **Game Title:** Kitchen of Space (`com.ucgen6.kitchenofspace`)
- **Play Store URL:** `https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace`
- **Version:** `6.0` (`bundleVersion: 6.0`, `AndroidBundleVersionCode: 6`)
- **Engine & Pipeline:** Unity `6000.6.0f1`, URP 2D, `UnityEngine.InputSystem` active.
- **Target Orientation:** Portrait (9:16 reference `1080x1920`, `CanvasScaler.MatchWidthOrHeight = 0.5`). `Assets/Plugins/Android/AndroidManifest.xml` declares `<uses-feature android:name="android.hardware.screen.portrait" android:required="false" />` so Play Console does not flag portrait orientation as a device-restricting hardware requirement.
- **Build Scenes:**
  1. `Assets/Scenes/MainMenuScene.unity` (Build Index 0)
  2. `Assets/Scenes/SampleScene.unity` (Build Index 1 - Planet 1 Main Restaurant)
  3. `Assets/Scenes/HowToPlayScene.unity` (Build Index 2)
  4. `Assets/Scenes/SweetPlanetScene.unity` (Build Index 3 - Planet 2 Galactic Sweet Restaurant)
- **Supported Languages (`LocalizationTable2D.cs`):** English (`EN`, default on cold launch), Turkish (`TR`), Brazilian Portuguese (`PT-BR`).
- **Android Scripting Define Symbols (`ProjectSettings.asset`):**
  - `APP_UI_EDITOR_ONLY;SENTIS_ANALYTICS_ENABLED;GOOGLE_MOBILE_ADS;FIREBASE_ANALYTICS;FIREBASE_MESSAGING;GOOGLE_PLAY_GAMES`
- **R8 / ProGuard & Embedded Debug Symbols:** `useCustomProguardFile: 1` with `Assets/Plugins/Android/proguard-user.txt` keeping `com.google.games.bridge.**`, `com.google.android.gms.games.**`, `com.google.android.gms.ads.**`, and `com.google.firebase.**`. `Assets/Settings/Build Profiles/Android™.asset` sets `m_DebugSymbolLevel: 2` (`SymbolTable`) and `m_DebugSymbolFormat: 2` (`IncludeInBundle`) so native IL2CPP symbols are embedded directly inside the `.aab` bundle for Google Play Console without needing a separate `.symbols.zip` upload. `AndroidManifest.xml` also explicitly declares `com.google.android.gms.permission.AD_ID`.

### Critical Rule (Scale Immutability)
- Never alter `transform.localScale` of world stations, pots, counters, ingredients, or cooked dishes in `SampleScene.unity` or prefabs. Those scales are manually tuned by the developer.

---

## 2. What Was Built & System Map (Troubleshooting Reference)

### A. Scene Flow & High-Quality Portrait Intro Cinematics
- **Files:**
  - `Assets/Scripts/UI/IntroCinematicPlayer2D.cs`
  - `Assets/Scripts/UI/MainMenuController2D.cs`
  - `Assets/Scripts/UI/HowToPlayController2D.cs`
  - `Assets/Scripts/Editor/IntroVideoOptimizerEditor2D.cs`
  - `Assets/Sprites/Giris/hero_flyby.mp4` (`guid: 8affade552beea541bc91f44f53dca25`)
  - `Assets/Sprites/Giris/restoran_animasyon.mp4` (`guid: d4a0f5f9c5df89941bd30fa3c8d61250`)
- **How It Works / Troubleshooting:**
  - Every time the player transitions into `SampleScene` (from `MainMenuScene` or `HowToPlayScene`) or travels between planets via `PlanetPortalStation2D`, `IntroCinematicPlayer2D.PlaySequence` runs.
  - Uses dual `VideoPlayer` instances (`playerA` and `playerB`) with full-resolution `ARGB32` `RenderTexture` surfaces (`up to 2160x3840`) so there is zero black frame delay and zero resolution downscaling.
  - `IntroVideoOptimizerEditor2D` (`KitchenOfSpace/Optimize Intro Videos`) enforces `VideoCodec.H264`, `VideoBitrateMode.High`, `VideoSpatialQuality.HighSpatialQuality`, and `VideoResizeMode.OriginalSize` on both Default and Android targets so videos look crisp and never pixelated on mobile phones.

### B. Multi-Room Camera Navigation & Door Transition FX
- **File:** `Assets/Scripts/Managers/RoomNavigationManager2D.cs`
- **How It Works / Troubleshooting:**
  - Kitchen is at `x = 0` (`(0, 0, -10)`), Dining/Service Room is at `x = 24` (`(24, 0, -10)`).
  - Camera transitions between rooms using a `0.36s` `EaseInOutCubic` curve (`transitionDuration = 0.36f`), dynamic orthographic zoom punch (`transitionZoomPunch = 0.55f`), and a landing micro-shake.
  - `EnsureDoorIconOnNavButton()` attaches a procedural door sprite (`Icon_RoomDoor`) on the left side of `Button_RoomNav`.
  - `EnsureTransitionFxOverlay()` renders a non-blocking directional neon warp sweep + 5 speed lines.

### C. Top HUD Layout, Manual Rank-Up Approval, 4 Major Quests & Rate Us Button
- **Files:**
  - `Assets/Scripts/UI/GameHUD2D.cs`
  - `Assets/Scripts/Managers/QuestManager2D.cs`
  - `Assets/Scripts/Managers/ChefExperienceManager2D.cs`
- **How It Works / Troubleshooting:**
  - **Top HUD Portrait Slots (`ApplyTopBarPortraitLayout`):**
    1. `Badge_Credits`: `x = 0.015 .. 0.285` (`creditsText` is `MiddleLeft` starting at `offsetMin.x = 54f` right next to `Icon_GoldCoin`, with `offsetMax.x = -76f` when `Badge_2xTag` is active so Gold digits never overlap the `2X` badge).
    2. `Button_Quests`: `x = 0.298 .. 0.568` (Displays `Icon_TopRankBadge` from `ChefRankBadgeSprites2D`, completed quests, and current Chef Rank `R1..R7`. Pulses gold ONLY when a quest reward or Rank-Up approval is ready).
    3. `Button_InGameSettings`: `x = 0.580 .. 0.665`
    4. `Button_RoomNav`: `x = 0.678 .. 0.985`
    5. `Button_HireWaiter` (Service Room bottom button): Raised to `anchoredPosition = (0f, 255f)` so it sits well above the bottom AdMob Banner safe zone.
  - **7 Custom Chef Rank Badges (`ChefRankBadgeSprites2D.cs`) & Live XP Bar (`Modal_Quests`):**
    - `ChefRankBadgeSprites2D` procedurally generates and caches 7 distinct `96x96` anti-aliased emblems matching each rank's name (`R1` White Toque Hat, `R2` Orbital Planet & Ring, `R3` Nebula Swirl, `R4` Golden Toque Crest, `R5` Supernova Star, `R6` Winged Cosmic Diamond, `R7` Imperial Crown with Gems), shown on both `Button_Quests` (`Icon_TopRankBadge`) and `Modal_Quests` (`Icon_ModalRankBadge`) alongside the live cyan/emerald `Modal_XpProgressBar` (`XP: X / Y`).
  - **Manual Chef Rank-Up Approval (`ChefExperienceManager2D` + `Btn_ApproveRankUp`):**
    - Players earn XP from slicing (`+2 XP`), cooking (`+8 XP`), serving (`+14 XP`), green-bar speed tips (`+8 XP`), and claiming quest rewards (`+45 XP`).
    - Ranks 1..7 reduce cooking times on `CookingPotStation2D` and `BurgerAssemblyStation2D` by `0%`, `+5%`, `+10%`, `+15%`, `+20%`, `+25%`, and `+30%`.
    - When `TotalXp >= GetNextRankTargetXp()`, XP caps at `GetNextRankTargetXp()` (preventing multi-rank jumps!) and `IsRankUpReadyToApprove` becomes `true`, `Button_Quests` glows gold, and the player taps `Btn_ApproveRankUp` inside `Modal_Quests` to manually approve 1 rank at a time.
  - **All 12 Quests Visible Simultaneously & XP-Only Rewards (`QuestManager2D` + `Modal_Quests` 2x6 Grid):**
    - While `Modal_Quests` (or `Modal_DoubleEarningsQuestion`) is open, `GameHUD2D.Update()` strictly locks `GameManager2D.SetPaused(true)` and `Time.timeScale = 0f` every frame so customers and greenhouse spawning freeze completely in the background.
    - Quests award **XP ONLY (0 Gold)** so Gold economy stays strictly tied to serving dishes:
      - `GALACTIC SERVICE`: Serve `15 / 45 / 100` Customer Orders (`+40 / +75 / +130 XP`).
      - `MASTER STOVE`: Cook `15 / 45 / 100` Hot Dishes (`+40 / +75 / +130 XP`).
      - `LIGHTNING CHEF`: Earn `10 / 30 / 70` Green-Bar Speed Tips (`+45 / +85 / +140 XP`).
      - `GALACTIC EMPIRE`: Unlock All 3 Tables & Hire Waiter (`+60 XP`), Unlock Both Menemen & Stew Pots (`+100 XP`), Unlock 2nd Planet (`+160 XP`).
    - `Button_Quests` ONLY pulses gold when an actual quest reward (`AL +XX`) or `IsRankUpReadyToApprove` is ready.
  - **Bottom Buttons inside `Modal_Quests` & `SettingsModalUI2D`:**
    - Left (`Btn_GpgsConnect` / `Button_GooglePlayGames`): Connects to Google Play Games (grants `+50 Gold & +25 XP` welcome bonus on first sign-in and `+15 Gold & +10 XP` daily sync bonus).
    - Right (`Btn_GpgsAchievements` / `Button_GooglePlayAchievements` repurposed as Rate Us): Displays `"BIZI PUANLAYIN"` / `"RATE US ON PLAY STORE"` / `"AVALIE-NOS NA LOJA"` and opens `https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace`.
    - Bottom Row Left (`Btn_OpenLeaderboard` inside `Modal_Quests`): Displays `"LIDERLIK TABLOSU"` and calls `GooglePlayGamesManager2D.ShowRealLeaderboardUI` to open Google Play Games's real native Leaderboard UI (`PlayGamesPlatform.Instance.ShowLeaderboardUI`, auto-detecting any `leaderboard_*` constant in `GPGSIds.cs` or `LeaderboardChefXpId`). No simulated/fake AI players exist.

### D. Google Play Games Services (GPGS), Cloud Save & Voluntary Online Magnet
- **Files:**
  - `Assets/Scripts/Managers/GooglePlayGamesManager2D.cs`
  - `Assets/Scripts/Managers/SaveDataManager2D.cs`
  - `Assets/Scripts/Managers/InternetConnectionGuard2D.cs`
- **How It Works / Troubleshooting:**
  - Google Play Games App ID: `953229007327`.
  - Real Google Play Games Leaderboard ID (`Galaktik Sef Siralamasi`): `CgkI37OBh98bEAIQAQ` (wired in `GooglePlayGamesManager2D.LeaderboardChefXpId` and `Assets/GPGSIds.cs`).
  - `InternetConnectionGuard2D` never blocks or pauses offline players. Instead, when internet connectivity is available, it triggers background cloud save and leaderboard sync.
  - `SaveDataManager2D.ImportAndMergeCloudSaveJson` monotonically merges credits, served count, chef XP, approved rank, Planet 2 unlock state, unlocked dishes, waiter state, unlocked tables, and quest tiers/progress.

### E. Production AdMob (Rewarded + 90s Delayed Bottom Banner) & Firebase Integration
- **Files:**
  - `Assets/Scripts/Managers/AdMobAndFirebaseManager2D.cs`
  - `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`
- **Production AdMob IDs (Android):**
  - **App ID:** `ca-app-pub-5465511296963451~3923066507`
  - **Rewarded Ad Unit ID:** `ca-app-pub-5465511296963451/4872526959` (Enforced in `Awake()` so no stale Inspector test ID can override it).
  - **Bottom Banner Ad Unit ID:** `ca-app-pub-5465511296963451/6810734086` (Enforced in `Awake()`, shown 90 seconds after `SampleScene` starts, hidden in menus).
- **Safe Zone & Global 5m+5m Rewarded Timer:**
  - `PlayAreaBoundary2D`, `ZeroGravityFloating2D`, and `DraggableItem2D` enforce `bottomInset = 1.35f` (`minY = -6.45f`), and `Button_HireWaiter` sits at `y = 155f` so gameplay taps never accidentally hit the bottom banner.
  - `GameManager2D` tracks `InitialNoAdSeconds = 300f` (5m) and `RepeatAdOfferIntervalSeconds = 300f` (5m) across all scenes using `Time.realtimeSinceStartup`.

### F. Twice-Weekly Automatic Local Notifications (Wednesdays & Sundays)
- **Files:**
  - `Assets/Scripts/Managers/WeeklyNotificationScheduler2D.cs`
  - `Assets/Plugins/Android/SpaceKitchenNotificationReceiver.java`
  - `Assets/Plugins/Android/AndroidManifest.xml`
- **How It Works / Troubleshooting:**
  - Schedules two non-intrusive local notifications on Android via `AlarmManager.setAndAllowWhileIdle`:
    - **Wednesday at 19:30 local time** (`id = 2103`)
    - **Sunday at 19:30 local time** (`id = 2107`)
  - Uses localized notification titles and bodies (`notif.wed_title`, `notif.wed_body`, `notif.sun_title`, `notif.sun_body`) and re-schedules automatically on app start, pause, or language change.

### G. Core Gameplay, Dopamine Economy, 3-Table Layout & Planet 2 Portal
- **Files:**
  - `Assets/Scripts/Managers/GameManager2D.cs`
  - `Assets/Scripts/Entities/Customer2D.cs`
  - `Assets/Scripts/Entities/WaiterController2D.cs`
  - `Assets/Scripts/Stations/CookingPotStation2D.cs`, `BurgerAssemblyStation2D.cs`, `PlanetPortalStation2D.cs`
- **Economy & Patience Summary:**
  - Starting Credits: `30 CR`. Greenhouse supply cost: `-2 CR` per ingredient. Missed angry customer penalty: `-15 CR`.
  - **Unlock Progression:**
    1. Table 1 (`Free`) + `SpaceBurger` (`Free`, reward `20 CR` + tip).
    2. `SpaceMenemen`: Unlock cost **`200 CR`** (reward `35 CR` + tip).
    3. Table 2: Unlock cost **`200 CR`**.
    4. Robot Waiter: Hire cost **`300 CR`** (breaks after 20 deliveries, repair `150 CR` or free via ad).
    5. Table 3 (Final Table): Unlock cost **`400 CR`**.
    6. `CosmicStew`: Unlock cost **`600 CR`** (reward `50 CR` + tip).
    7. 2nd Planet Portal (`PlanetPortalStation2D` at Table 4's former position): Unlock cost **`700 CR`** (requires 3 Tables + Waiter + 3 Dishes). Plays fullscreen portrait transition video when unlocked or tapped to travel between Planet 1 and Planet 2.
  - **Customer Patience Timers (`Customer2D.cs`):**
    - `WaitingToOrder` (before order is taken): **27 seconds total** (`12s Green + 8s Yellow + 7s Red`). Robot Waiter has 0s delay and immediately walks to newly seated customers.
    - `WaitingForFood` (after order is taken): `18s base Green + 5s per extra unlocked table + 12s bonus if order was taken by Robot Waiter + 8s bonus if dish is SpaceMenemen or CosmicStew`, plus `15s Yellow` and `12s Red`.

### H. Background Music Playlist (`SoundManager2D.cs`)
- **Files:**
  - `Assets/Scripts/Managers/SoundManager2D.cs`
  - `Assets/Audio/Music/Lunch_Break_on_Mars.mp3` (`guid: 77fe0c1775fab8748839b52574e88ae0`)
  - `Assets/Audio/Music/Morning_in_the_Mess_Hall.mp3` (`guid: 6c2a3cb1006ec4a44b1c29800e8e7c9f`)
- **How It Works:**
  - Both `.mp3` tracks are organized under `Assets/Audio/Music/` with mobile-friendly `Streaming` (`loadType: 2`, `loadInBackground: 1`, `3D: 0`) audio import settings.
  - Wired into `SoundManager2D.musicPlaylist` in both `MainMenuScene.unity` and `SampleScene.unity`. Plays sequentially in an endless cozy playlist loop (`Lunch_Break_on_Mars` -> `Morning_in_the_Mess_Hall` -> repeat) across all scenes and respects the player's Music On/Off toggle in `SettingsModalUI2D`.
  - **CRITICAL SHARED `[Managers]` RULE:** In `SampleScene.unity` and `SweetPlanetScene.unity`, `SoundManager2D` is attached to the shared `[Managers]` GameObject (which also holds `GameManager2D`, `ObjectPoolManager2D`, `RoomNavigationManager2D`, `ServiceOrderManager2D`, `InteractionManager2D`, and `VFXManager2D`). Therefore, when `SoundManager2D.Awake()` detects an existing `Instance` carried over from `MainMenuScene`, it MUST call `Destroy(this)` (NEVER `Destroy(gameObject)`) when `GetComponents<MonoBehaviour>().Length > 1`, so `[Managers]` and all gameplay managers stay alive!

### I. Planet 2 Galactic Sweet Restaurant (`SweetPlanetScene.unity`) & Directional Transition Videos
- **Files:**
  - `Assets/Scenes/SweetPlanetScene.unity`
  - `Assets/Scripts/UI/SweetPlanetSprites2D.cs` & `Assets/Scripts/UI/SweetPlanetAtmosphere2D.cs`
  - `Assets/Sprites/SweetPlanet/Sprite_*.png` (11 sprites at exact PPU 104/105) & `Assets/Prefabs/SweetPlanet/Prefab_*.prefab` (8 pooled prefabs with untouched `localScale = (1,1,1)`)
  - `Assets/Scripts/Stations/PlanetPortalStation2D.cs`
- **How It Works:**
  - `GameManager2D.IsSweetPlanetActive` automatically detects `SweetPlanetScene` and routes Greenhouse spawning, Cutting Board slicing (`RawStrawberry -> SlicedStrawberry`, `RawBanana -> SlicedBanana`, `RawCocoa -> CrushedCocoa`), Waffle Counter (`CosmicWaffle`, `0 CR` unlock, `25 CR` reward), Souffle Pot (`GalacticSouffle`, `250 CR` unlock, `42 CR` reward), Sundae Pot (`StarSundae`, `650 CR` unlock, `60 CR` reward), 3-column Recipe Notebook (`WAFFLE | SOUFFLE | SUNDAE`), independent Planet 2 Table unlocks (`0 / 250 / 450 CR`) and Sweet Robot Waiter (`350 CR`), while sharing Total Gold, Chef XP/Rank speed bonus, and Quests.
  - `PlanetPortalStation2D` auto-loads directional videos (`planet_1_to_2.mp4` and `planet_2_to_1.mp4` from `Assets/Sprites/Giris/` or `Assets/Resources/Transitions/`), plays them fullscreen via `IntroCinematicPlayer2D`, and transitions between `SampleScene` and `SweetPlanetScene`.

### J. Dual-Mode Online Co-op & 1v1 Live Cooking Duel
- **Files:**
  - `Assets/Scripts/Managers/OnlineSessionManager2D.cs`
  - `Assets/Scripts/UI/OnlineHubModalUI2D.cs`
  - `Assets/Scripts/UI/OnlineMatchHUD2D.cs`
- **How It Works:**
  - `MainMenuScene` includes `Button_OnlinePlay` opening `Modal_OnlineHub` with two mode tabs (`2P Co-op Kitchen` and `1v1 Live Duel 90s`), Planet 1/Planet 2 selector, Quick Match, 6-character Room Code host/join, and Instant Partner/Rival Chef start.
  - Supports Unity Gaming Services (`Relay + Lobby + Authentication`) when UGS packages/project ID are active, alongside zero-config UDP peer discovery (`Port 47777`) for local Wi-Fi/hotspot 2-phone rooms and single-device AI Partner/Rival testing.
  - `OnlineMatchHUD2D` renders the live top pill (`CO-OP • Partner: Kitchen/Service Room` or `01:30 | YOU vs RIVAL`) and the end-of-duel `Modal_DuelResult` awarding `+60 Gold & +50 XP` on victory.

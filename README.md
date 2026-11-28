<p align="center">
  <img src="OzellikGrafigi_1024x500.jpg" alt="Kitchen of Space Banner" width="100%" />
</p>

<h1 align="center">Kitchen of Space</h1>

<p align="center">
  <strong>A 2D Sci-Fi Cooking & Restaurant Management Game built with Unity</strong><br/>
  Developed by <strong>Vektis Game</strong> · Unity <code>6000.6.0f1</code> · Android
</p>

<p align="center">
  <a href="https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace">
    <img src="https://img.shields.io/badge/Google_Play-Download-34A853?style=for-the-badge&logo=google-play&logoColor=white" alt="Get it on Google Play" />
  </a>
</p>

---

## Overview

**Kitchen of Space** is a fast-paced 2D mobile cooking and restaurant management game set in outer space. Players prepare cosmic dishes across interactive kitchen stations, manage orders and quests, unlock chef ranks, and compete or play with others via online sessions.

## Key Features

- **Interactive Kitchen & Stations**
  - Modular station architecture (`StationBase2D`) featuring cooking pots (`CookingPotStation2D`), burger assembly (`BurgerAssemblyStation2D`), greenhouse ingredient spawning (`GreenhouseSpawner2D`), planet portals (`PlanetPortalStation2D`), service pass boxes (`ServicePassBox2D`), and trash recyclers (`TrashRecycler2D`).
  - Drag-and-drop item handling (`DraggableItem2D`), waiter controls (`WaiterController2D`), and customer order flow (`Customer2D`, `ServiceOrderManager2D`).
- **Juicy 2D Feel & Physics**
  - Zero-gravity floating effects (`ZeroGravityFloating2D`), squash-and-stretch animations (`SquashAndStretch2D`), floating feedback text (`FloatingText2D`), VFX (`VFXManager2D`), and audio management (`SoundManager2D`).
- **Progression & Retention**
  - Chef XP & rank badge system (`ChefExperienceManager2D`, `ChefRankBadgeSprites2D`), daily/weekly quests (`QuestManager2D`), multi-room navigation (`RoomNavigationManager2D`), persistent save data (`SaveDataManager2D`), and weekly local notifications (`WeeklyNotificationScheduler2D`).
- **Online & Social**
  - Online session management and match HUD (`OnlineSessionManager2D`, `OnlineHubModalUI2D`, `OnlineMatchHUD2D`).
  - Google Play Games Services integration (`GooglePlayGamesManager2D`).
- **Localization & Mobile Optimization**
  - Multi-language support (`LocalizationManager2D`, `LocalizationTable2D`, `LocalizedText2D`).
  - Object pooling (`ObjectPoolManager2D`), mobile safe-area adaptation (`SafeAreaHelper2D`), and custom Android shader stripping (`FastAndroidShaderStripper`).
- **Monetization & Analytics**
  - AdMob (Banner & Rewarded Ads) and Firebase integration (`AdMobAndFirebaseManager2D`).

## Tech Stack

- **Engine:** Unity `6000.6.0f1` (2D / Universal Render Pipeline)
- **Language:** C#
- **Platform:** Android (Google Play)
- **Services & SDKs:** Firebase, Google AdMob, Google Play Games Services, TextMesh Pro

## Project Structure

```text
Assets/
├── Audio/              # Sound effects and music
├── Fonts/              # Custom typography
├── Materials/          # 2D materials & shaders
├── Prefabs/            # Reusable stations, items, and UI prefabs
├── Resources/          # Runtime-loaded assets
├── Scenes/             # Intro, Main Menu, How To Play, and Gameplay scenes
├── Scripts/            # Core C# gameplay, UI, localization, and manager scripts
├── Settings/           # URP & project render settings
├── Sprites/            # Character, station, planet, and UI artwork
└── StreamingAssets/    # Video / streaming assets
```

## Setup Notes

1. Open the project in **Unity 6000.6.0f1** (or compatible Unity 6 release).
2. Sensitive configuration files (`google-services.json`, Android `.keystore` files, and build outputs) are intentionally excluded via `.gitignore`.
3. To build for Android with Firebase/AdMob enabled, place your own `google-services.json` inside `Assets/` and configure your signing keystore in Unity Player Settings.

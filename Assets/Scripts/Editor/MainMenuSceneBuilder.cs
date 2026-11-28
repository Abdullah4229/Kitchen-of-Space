using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using SpaceKitchen.UI;
using SpaceKitchen.Managers;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Editor
{
    public static class MainMenuSceneBuilder
    {
        [MenuItem("Tools/Space Kitchen/Build MainMenu Scene")]
        public static string BuildScene()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Roboto-Bold.ttf");
            var boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_RoundedBox.png");
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/ArkaPlan.jpg");
            var logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/logo.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.08f, 0.14f, 1f); // Deep cozy cosmic dark violet
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem
            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            // 3. SoundManager
            var soundGo = new GameObject("SoundManager");
            soundGo.AddComponent<SoundManager2D>();

            // 4. UI Canvas
            var canvasGo = new GameObject("UI_MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // 4b. Fullscreen Background Image
            if (bgSprite != null)
            {
                var bgGo = new GameObject("Background_Image");
                bgGo.transform.SetParent(canvasGo.transform, false);
                var bgRect = bgGo.AddComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;
                var bgImg = bgGo.AddComponent<Image>();
                bgImg.sprite = bgSprite;
                bgImg.color = new Color(0.48f, 0.48f, 0.52f, 1f); // Loş ve şık derin uzay mutfağı
                bgImg.raycastTarget = false;
            }

            // 5. SafeAreaContainer
            var safeAreaGo = new GameObject("SafeAreaContainer");
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            var safeRect = safeAreaGo.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaGo.AddComponent<SafeAreaHelper2D>();

            // 6. Header (Game Logo + Title + Subtitle with zero overlap)
            var headerGo = new GameObject("Header_Container");
            headerGo.transform.SetParent(safeRect, false);
            var headerRect = headerGo.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.5f, 0.72f);
            headerRect.anchorMax = new Vector2(0.5f, 0.72f);
            headerRect.sizeDelta = new Vector2(900f, 480f);

            // Game Logo Image (Kitchen of Space)
            if (logoSprite != null)
            {
                var logoGo = new GameObject("Image_Logo");
                logoGo.transform.SetParent(headerRect, false);
                var logoRect = logoGo.AddComponent<RectTransform>();
                logoRect.anchorMin = new Vector2(0.5f, 1f);
                logoRect.anchorMax = new Vector2(0.5f, 1f);
                logoRect.pivot = new Vector2(0.5f, 1f);
                logoRect.anchoredPosition = new Vector2(0f, 0f);
                logoRect.sizeDelta = new Vector2(230f, 230f);
                var logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite = logoSprite;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
            }

            // Title: KITCHEN OF SPACE
            var titleGo = new GameObject("Text_Title");
            titleGo.transform.SetParent(headerRect, false);
            var titleRect = titleGo.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0f);
            titleRect.anchorMax = new Vector2(0.5f, 0f);
            titleRect.pivot = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 165f);
            titleRect.sizeDelta = new Vector2(900f, 75f);
            var titleText = titleGo.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 62;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(0.98f, 0.85f, 0.45f, 1f); // Warm Gold
            titleText.text = "KITCHEN OF SPACE";

            // Subtitle
            var subtitleGo = new GameObject("Text_Subtitle");
            subtitleGo.transform.SetParent(headerRect, false);
            var subRect = subtitleGo.AddComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0.5f, 0f);
            subRect.anchorMax = new Vector2(0.5f, 0f);
            subRect.pivot = new Vector2(0.5f, 0.5f);
            subRect.anchoredPosition = new Vector2(0f, 105f);
            subRect.sizeDelta = new Vector2(900f, 40f);
            var subText = subtitleGo.AddComponent<Text>();
            subText.font = font;
            subText.fontSize = 25;
            subText.fontStyle = FontStyle.Bold;
            subText.alignment = TextAnchor.MiddleCenter;
            subText.color = new Color(0.85f, 0.82f, 0.94f, 1f); // Soft Lavender
            subText.text = "Zero-Gravity Cozy Restaurant";
            var subLoc = subtitleGo.AddComponent<LocalizedText2D>();
            subLoc.SetKey("menu.subtitle");

            // 7. Menu Buttons (With CanvasGroup to prevent touch-through!)
            var menuButtonsGo = new GameObject("Menu_Buttons");
            menuButtonsGo.transform.SetParent(safeRect, false);
            var mbRect = menuButtonsGo.AddComponent<RectTransform>();
            mbRect.anchorMin = new Vector2(0.5f, 0.35f);
            mbRect.anchorMax = new Vector2(0.5f, 0.35f);
            mbRect.sizeDelta = new Vector2(520f, 440f);
            var menuCg = menuButtonsGo.AddComponent<CanvasGroup>();

            // Play Button
            var playBtnGo = CreateButton(mbRect, "Button_Play", new Vector2(0f, 135f), new Vector2(500f, 95f), boxSprite, new Color(0.96f, 0.80f, 0.38f, 1f));
            var playText = CreateButtonText(playBtnGo.transform, font, 38, new Color(0.18f, 0.12f, 0.08f, 1f), "PLAY", "menu.play");

            // How To Play Button
            var howToPlayBtnGo = CreateButton(mbRect, "Button_HowToPlay", new Vector2(0f, 25f), new Vector2(500f, 85f), boxSprite, new Color(0.38f, 0.76f, 0.68f, 1f));
            var howToPlayText = CreateButtonText(howToPlayBtnGo.transform, font, 32, new Color(0.10f, 0.22f, 0.18f, 1f), "HOW TO PLAY", "menu.how_to_play");

            // Settings Button
            var settingsBtnGo = CreateButton(mbRect, "Button_Settings", new Vector2(0f, -75f), new Vector2(500f, 80f), boxSprite, new Color(0.68f, 0.65f, 0.86f, 1f));
            var settingsText = CreateButtonText(settingsBtnGo.transform, font, 32, new Color(0.14f, 0.12f, 0.22f, 1f), "SETTINGS", "menu.settings");

            // Quit Button
            var quitBtnGo = CreateButton(mbRect, "Button_Quit", new Vector2(0f, -165f), new Vector2(500f, 75f), boxSprite, new Color(0.32f, 0.28f, 0.40f, 1f));
            var quitText = CreateButtonText(quitBtnGo.transform, font, 28, new Color(0.88f, 0.85f, 0.94f, 1f), "EXIT", "menu.exit");

            // Version Text
            var versionGo = new GameObject("Text_Version");
            versionGo.transform.SetParent(safeRect, false);
            var vRect = versionGo.AddComponent<RectTransform>();
            vRect.anchorMin = new Vector2(0.5f, 0.05f);
            vRect.anchorMax = new Vector2(0.5f, 0.05f);
            vRect.sizeDelta = new Vector2(400f, 50f);
            var vText = versionGo.AddComponent<Text>();
            vText.font = font;
            vText.fontSize = 24;
            vText.fontStyle = FontStyle.Bold;
            vText.alignment = TextAnchor.MiddleCenter;
            vText.color = new Color(0.48f, 0.44f, 0.60f, 1f);
            vText.text = "Version 2.1";

            // 8. Toast Notification Bar
            var toastGo = new GameObject("Toast_ResetNotice");
            toastGo.transform.SetParent(safeRect, false);
            var toastRect = toastGo.AddComponent<RectTransform>();
            toastRect.anchorMin = new Vector2(0.5f, 0.88f);
            toastRect.anchorMax = new Vector2(0.5f, 0.88f);
            toastRect.sizeDelta = new Vector2(740f, 80f);
            var toastImg = toastGo.AddComponent<Image>();
            toastImg.sprite = boxSprite;
            toastImg.type = Image.Type.Sliced;
            toastImg.color = new Color(0.36f, 0.76f, 0.52f, 0.96f); // Soft Pastel Mint
            var toastTextGo = new GameObject("Text");
            toastTextGo.transform.SetParent(toastRect, false);
            var ttRect = toastTextGo.AddComponent<RectTransform>();
            ttRect.anchorMin = Vector2.zero;
            ttRect.anchorMax = Vector2.one;
            ttRect.offsetMin = Vector2.zero;
            ttRect.offsetMax = Vector2.zero;
            var toastTxt = toastTextGo.AddComponent<Text>();
            toastTxt.font = font;
            toastTxt.fontSize = 26;
            toastTxt.fontStyle = FontStyle.Bold;
            toastTxt.alignment = TextAnchor.MiddleCenter;
            toastTxt.color = new Color(0.08f, 0.24f, 0.12f, 1f);
            toastTxt.text = "PROGRESS RESET! FRESH START.";
            toastGo.SetActive(false);

            // 9. Settings Modal Panel
            var settingsModalGo = new GameObject("Modal_Settings");
            settingsModalGo.transform.SetParent(safeRect, false);
            var smRect = settingsModalGo.AddComponent<RectTransform>();
            smRect.anchorMin = Vector2.zero;
            smRect.anchorMax = Vector2.one;
            smRect.offsetMin = Vector2.zero;
            smRect.offsetMax = Vector2.zero;

            // Dim backdrop
            var backdropImg = settingsModalGo.AddComponent<Image>();
            backdropImg.color = new Color(0.04f, 0.03f, 0.07f, 0.75f);

            // Central Card
            var cardGo = new GameObject("Settings_Card");
            cardGo.transform.SetParent(smRect, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(700f, 740f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.14f, 0.12f, 0.20f, 0.98f); // Soft dark slate

            // Modal Title
            var smTitleGo = new GameObject("Text_Title");
            smTitleGo.transform.SetParent(cardRect, false);
            var smtRect = smTitleGo.AddComponent<RectTransform>();
            smtRect.anchorMin = new Vector2(0.5f, 0.92f);
            smtRect.anchorMax = new Vector2(0.5f, 0.92f);
            smtRect.sizeDelta = new Vector2(400f, 60f);
            var smTitleText = smTitleGo.AddComponent<Text>();
            smTitleText.font = font;
            smTitleText.fontSize = 38;
            smTitleText.fontStyle = FontStyle.Bold;
            smTitleText.alignment = TextAnchor.MiddleCenter;
            smTitleText.color = new Color(0.96f, 0.82f, 0.44f, 1f);
            smTitleText.text = "SETTINGS";
            var smTitleLoc = smTitleGo.AddComponent<LocalizedText2D>();
            smTitleLoc.SetKey("settings.title");

            // Close 'X' Button
            var closeBtnGo = CreateButton(cardRect, "Button_CloseX", new Vector2(300f, 325f), new Vector2(65f, 65f), boxSprite, new Color(0.24f, 0.20f, 0.32f, 1f));
            CreateButtonText(closeBtnGo.transform, font, 30, new Color(0.85f, 0.80f, 0.95f, 1f), "✕");

            // Language Row
            var langLabelGo = new GameObject("Label_Language");
            langLabelGo.transform.SetParent(cardRect, false);
            var llRect = langLabelGo.AddComponent<RectTransform>();
            llRect.anchorMin = new Vector2(0.5f, 0.81f);
            llRect.anchorMax = new Vector2(0.5f, 0.81f);
            llRect.sizeDelta = new Vector2(580f, 38f);
            var llText = langLabelGo.AddComponent<Text>();
            llText.font = font;
            llText.fontSize = 24;
            llText.fontStyle = FontStyle.Bold;
            llText.alignment = TextAnchor.MiddleLeft;
            llText.color = new Color(0.80f, 0.76f, 0.90f, 1f);
            llText.text = "LANGUAGE";
            var llLoc = langLabelGo.AddComponent<LocalizedText2D>();
            llLoc.SetKey("settings.language");

            var btnEnGo = CreateButton(cardRect, "Button_Lang_EN", new Vector2(-197f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.96f, 0.82f, 0.44f, 1f));
            var txtEn = CreateButtonText(btnEnGo.transform, font, 22, new Color(0.20f, 0.16f, 0.10f, 1f), "ENGLISH");
            var btnTrGo = CreateButton(cardRect, "Button_Lang_TR", new Vector2(0f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.90f, 0.90f, 0.94f, 0.85f));
            var txtTr = CreateButtonText(btnTrGo.transform, font, 22, new Color(0.40f, 0.38f, 0.44f, 1f), "TÜRKÇE");
            var btnPtGo = CreateButton(cardRect, "Btn_LangPT", new Vector2(197f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.90f, 0.90f, 0.94f, 0.85f));
            var txtPt = CreateButtonText(btnPtGo.transform, font, 22, new Color(0.40f, 0.38f, 0.44f, 1f), "PORTUGUÊS");

            // SFX Row
            CreateAudioRow(cardRect, "Row_SFX", new Vector2(0f, 65f), font, boxSprite, "SOUND EFFECTS", "settings.sfx", out var sfxBtn, out var sfxStatusTxt, out var sfxLabelTxt);

            // Music Row
            CreateAudioRow(cardRect, "Row_Music", new Vector2(0f, -25f), font, boxSprite, "MUSIC", "settings.music", out var musicBtn, out var musicStatusTxt, out var musicLabelTxt);

            // Social Buttons: Instagram & YouTube (Replacing Reset Data)
            var igBtnGo = CreateButton(cardRect, "Button_Instagram", new Vector2(-151f, -145f), new Vector2(278f, 78f), boxSprite, new Color(0.78f, 0.24f, 0.52f, 1f));
            var igText = CreateButtonText(igBtnGo.transform, font, 24, Color.white, "📸 INSTAGRAM", "settings.instagram");

            var ytBtnGo = CreateButton(cardRect, "Button_YouTube", new Vector2(151f, -145f), new Vector2(278f, 78f), boxSprite, new Color(0.86f, 0.20f, 0.22f, 1f));
            var ytText = CreateButtonText(ytBtnGo.transform, font, 24, Color.white, "▶ YOUTUBE", "settings.youtube");

            settingsModalGo.SetActive(false);

            // 11. Attach and wire SettingsModalUI2D
            var smUI = settingsModalGo.AddComponent<SettingsModalUI2D>();
            var smSerialized = new SerializedObject(smUI);
            smSerialized.FindProperty("settingsPanel").objectReferenceValue = settingsModalGo;
            smSerialized.FindProperty("resetConfirmModal").objectReferenceValue = null;
            smSerialized.FindProperty("toastBanner").objectReferenceValue = toastGo;
            smSerialized.FindProperty("toastText").objectReferenceValue = toastTxt;
            smSerialized.FindProperty("titleText").objectReferenceValue = smTitleText;
            smSerialized.FindProperty("closeButton").objectReferenceValue = null;
            smSerialized.FindProperty("closeXButton").objectReferenceValue = closeBtnGo.GetComponent<Button>();

            smSerialized.FindProperty("btnEnglish").objectReferenceValue = btnEnGo.GetComponent<Button>();
            smSerialized.FindProperty("imgEnglishBg").objectReferenceValue = btnEnGo.GetComponent<Image>();
            smSerialized.FindProperty("txtEnglish").objectReferenceValue = txtEn;

            smSerialized.FindProperty("btnTurkish").objectReferenceValue = btnTrGo.GetComponent<Button>();
            smSerialized.FindProperty("imgTurkishBg").objectReferenceValue = btnTrGo.GetComponent<Image>();
            smSerialized.FindProperty("txtTurkish").objectReferenceValue = txtTr;

            smSerialized.FindProperty("btnPortuguese").objectReferenceValue = btnPtGo.GetComponent<Button>();
            smSerialized.FindProperty("imgPortugueseBg").objectReferenceValue = btnPtGo.GetComponent<Image>();
            smSerialized.FindProperty("txtPortuguese").objectReferenceValue = txtPt;

            smSerialized.FindProperty("btnSfxToggle").objectReferenceValue = sfxBtn;
            smSerialized.FindProperty("txtSfxLabel").objectReferenceValue = sfxLabelTxt;
            smSerialized.FindProperty("txtSfxStatus").objectReferenceValue = sfxStatusTxt;

            smSerialized.FindProperty("btnMusicToggle").objectReferenceValue = musicBtn;
            smSerialized.FindProperty("txtMusicLabel").objectReferenceValue = musicLabelTxt;
            smSerialized.FindProperty("txtMusicStatus").objectReferenceValue = musicStatusTxt;

            smSerialized.FindProperty("btnInstagram").objectReferenceValue = igBtnGo.GetComponent<Button>();
            smSerialized.FindProperty("txtInstagram").objectReferenceValue = igText;
            smSerialized.FindProperty("btnYouTube").objectReferenceValue = ytBtnGo.GetComponent<Button>();
            smSerialized.FindProperty("txtYouTube").objectReferenceValue = ytText;

            smSerialized.ApplyModifiedProperties();

            // 12. Attach and wire MainMenuController2D
            var mmCtrl = canvasGo.AddComponent<MainMenuController2D>();
            var mmSerialized = new SerializedObject(mmCtrl);
            mmSerialized.FindProperty("menuCanvasGroup").objectReferenceValue = menuCg;
            mmSerialized.FindProperty("btnPlay").objectReferenceValue = playBtnGo.GetComponent<Button>();
            mmSerialized.FindProperty("txtPlay").objectReferenceValue = playText;
            mmSerialized.FindProperty("btnHowToPlay").objectReferenceValue = howToPlayBtnGo.GetComponent<Button>();
            mmSerialized.FindProperty("txtHowToPlay").objectReferenceValue = howToPlayText;
            mmSerialized.FindProperty("btnSettings").objectReferenceValue = settingsBtnGo.GetComponent<Button>();
            mmSerialized.FindProperty("txtSettings").objectReferenceValue = settingsText;
            mmSerialized.FindProperty("btnQuit").objectReferenceValue = quitBtnGo.GetComponent<Button>();
            mmSerialized.FindProperty("txtQuit").objectReferenceValue = quitText;
            mmSerialized.FindProperty("txtTitle").objectReferenceValue = titleText;
            mmSerialized.FindProperty("txtSubtitle").objectReferenceValue = subText;
            mmSerialized.FindProperty("txtVersion").objectReferenceValue = vText;
            mmSerialized.FindProperty("settingsModal").objectReferenceValue = smUI;
            mmSerialized.FindProperty("gameSceneName").stringValue = "SampleScene";
            mmSerialized.FindProperty("howToPlaySceneName").stringValue = "HowToPlayScene";
            mmSerialized.FindProperty("toastPanel").objectReferenceValue = toastGo;
            mmSerialized.FindProperty("toastText").objectReferenceValue = toastTxt;
            mmSerialized.ApplyModifiedProperties();

            // Save Scene
            string scenePath = "Assets/Scenes/MainMenuScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            // Configure Build Settings
            var buildScenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenuScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/HowToPlayScene.unity", true)
            };
            EditorBuildSettings.scenes = buildScenes;

            return "MainMenuScene successfully created and configured at index 0!";
        }

        public static string AddInGameSettingsToSampleScene()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Roboto-Bold.ttf");
            var boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_RoundedBox.png");

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var canvasGo = GameObject.Find("UI_RecipeCanvas");
            if (canvasGo == null) return "UI_RecipeCanvas not found";
            var safeAreaGo = canvasGo.transform.Find("SafeAreaContainer");
            if (safeAreaGo == null) return "SafeAreaContainer not found";

            var hud = canvasGo.GetComponent<GameHUD2D>();
            if (hud == null) return "GameHUD2D not found";

            // 1. Settings Button on top center
            var existingBtn = safeAreaGo.Find("Button_InGameSettings");
            GameObject settingsBtnGo;
            if (existingBtn != null)
            {
                settingsBtnGo = existingBtn.gameObject;
            }
            else
            {
                settingsBtnGo = new GameObject("Button_InGameSettings");
                settingsBtnGo.transform.SetParent(safeAreaGo, false);
                var btnRect = settingsBtnGo.AddComponent<RectTransform>();
                btnRect.anchorMin = new Vector2(0.5f, 1f);
                btnRect.anchorMax = new Vector2(0.5f, 1f);
                btnRect.pivot = new Vector2(0.5f, 1f);
                btnRect.anchoredPosition = new Vector2(0f, -14f);
                btnRect.sizeDelta = new Vector2(80f, 80f);
                var img = settingsBtnGo.AddComponent<Image>();
                img.sprite = boxSprite;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.28f, 0.24f, 0.38f, 0.95f);
                var btn = settingsBtnGo.AddComponent<Button>();
                btn.targetGraphic = img;

                var txtGo = new GameObject("Text");
                txtGo.transform.SetParent(btnRect, false);
                var tr = txtGo.AddComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                var txt = txtGo.AddComponent<Text>();
                txt.font = font;
                txt.fontSize = 48;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(0.92f, 0.88f, 0.98f, 1f);
                txt.text = "⚙";
            }

            // Hide Badge_DeliveredCount
            var badgeDelivered = safeAreaGo.Find("Badge_DeliveredCount");
            if (badgeDelivered != null)
            {
                badgeDelivered.gameObject.SetActive(false);
            }

            // 2. Settings Modal
            var existingModal = safeAreaGo.Find("Modal_InGameSettings");
            if (existingModal != null)
            {
                GameObject.DestroyImmediate(existingModal.gameObject);
            }

            var modalGo = new GameObject("Modal_InGameSettings");
            modalGo.transform.SetParent(safeAreaGo, false);
            var mRect = modalGo.AddComponent<RectTransform>();
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = Vector2.zero;
            mRect.offsetMax = Vector2.zero;
            var backdrop = modalGo.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.03f, 0.07f, 0.78f);

            // Card
            var cardGo = new GameObject("Settings_Card");
            cardGo.transform.SetParent(mRect, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(700f, 740f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.14f, 0.12f, 0.20f, 0.98f);

            // Title
            var titleGo = new GameObject("Text_Title");
            titleGo.transform.SetParent(cardRect, false);
            var tRect = titleGo.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.5f, 0.93f);
            tRect.anchorMax = new Vector2(0.5f, 0.93f);
            tRect.sizeDelta = new Vector2(400f, 60f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = font;
            titleTxt.fontSize = 38;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.96f, 0.82f, 0.44f, 1f);
            titleTxt.text = "SETTINGS";
            var titleLoc = titleGo.AddComponent<LocalizedText2D>();
            titleLoc.SetKey("settings.title");

            // Close 'X' Button
            var closeXGo = CreateButton(cardRect, "Button_CloseX", new Vector2(300f, 325f), new Vector2(65f, 65f), boxSprite, new Color(0.24f, 0.20f, 0.32f, 1f));
            CreateButtonText(closeXGo.transform, font, 30, new Color(0.85f, 0.80f, 0.95f, 1f), "✕");

            // Language Row
            var langLabelGo = new GameObject("Label_Language");
            langLabelGo.transform.SetParent(cardRect, false);
            var llRect = langLabelGo.AddComponent<RectTransform>();
            llRect.anchorMin = new Vector2(0.5f, 0.81f);
            llRect.anchorMax = new Vector2(0.5f, 0.81f);
            llRect.sizeDelta = new Vector2(580f, 38f);
            var llText = langLabelGo.AddComponent<Text>();
            llText.font = font;
            llText.fontSize = 24;
            llText.fontStyle = FontStyle.Bold;
            llText.alignment = TextAnchor.MiddleLeft;
            llText.color = new Color(0.80f, 0.76f, 0.90f, 1f);
            llText.text = "LANGUAGE";
            var llLoc = langLabelGo.AddComponent<LocalizedText2D>();
            llLoc.SetKey("settings.language");

            var btnEnGo = CreateButton(cardRect, "Button_Lang_EN", new Vector2(-197f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.96f, 0.82f, 0.44f, 1f));
            var txtEn = CreateButtonText(btnEnGo.transform, font, 22, new Color(0.20f, 0.16f, 0.10f, 1f), "ENGLISH");
            var btnTrGo = CreateButton(cardRect, "Button_Lang_TR", new Vector2(0f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.90f, 0.90f, 0.94f, 0.85f));
            var txtTr = CreateButtonText(btnTrGo.transform, font, 22, new Color(0.40f, 0.38f, 0.44f, 1f), "TÜRKÇE");
            var btnPtGo = CreateButton(cardRect, "Btn_LangPT", new Vector2(197f, 160f), new Vector2(185f, 72f), boxSprite, new Color(0.90f, 0.90f, 0.94f, 0.85f));
            var txtPt = CreateButtonText(btnPtGo.transform, font, 22, new Color(0.40f, 0.38f, 0.44f, 1f), "PORTUGUÊS");

            // Audio Rows
            CreateAudioRow(cardRect, "Row_SFX", new Vector2(0f, 65f), font, boxSprite, "SOUND EFFECTS", "settings.sfx", out var sfxBtn, out var sfxStatusTxt, out var sfxLabelTxt);
            CreateAudioRow(cardRect, "Row_Music", new Vector2(0f, -25f), font, boxSprite, "MUSIC", "settings.music", out var musicBtn, out var musicStatusTxt, out var musicLabelTxt);

            // Main Menu Button
            var mainMenuBtnGo = CreateButton(cardRect, "Button_MainMenu", new Vector2(0f, -125f), new Vector2(580f, 80f), boxSprite, new Color(0.32f, 0.28f, 0.44f, 1f));
            var mainMenuText = CreateButtonText(mainMenuBtnGo.transform, font, 28, new Color(0.92f, 0.88f, 0.98f, 1f), "MAIN MENU", "menu.main_menu");

            // Social Buttons: Instagram & YouTube (Replacing Reset Data)
            var igBtnGo = CreateButton(cardRect, "Button_Instagram", new Vector2(-151f, -225f), new Vector2(278f, 78f), boxSprite, new Color(0.78f, 0.24f, 0.52f, 1f));
            var igText = CreateButtonText(igBtnGo.transform, font, 24, Color.white, "📸 INSTAGRAM", "settings.instagram");

            var ytBtnGo = CreateButton(cardRect, "Button_YouTube", new Vector2(151f, -225f), new Vector2(278f, 78f), boxSprite, new Color(0.86f, 0.20f, 0.22f, 1f));
            var ytText = CreateButtonText(ytBtnGo.transform, font, 24, Color.white, "▶ YOUTUBE", "settings.youtube");

            modalGo.SetActive(false);

            // 4. Attach SettingsModalUI2D
            var smUI = modalGo.AddComponent<SettingsModalUI2D>();
            var smSerialized = new SerializedObject(smUI);
            smSerialized.FindProperty("settingsPanel").objectReferenceValue = modalGo;
            smSerialized.FindProperty("resetConfirmModal").objectReferenceValue = null;
            smSerialized.FindProperty("titleText").objectReferenceValue = titleTxt;
            smSerialized.FindProperty("closeButton").objectReferenceValue = null;
            smSerialized.FindProperty("closeXButton").objectReferenceValue = closeXGo.GetComponent<Button>();
            smSerialized.FindProperty("pauseGameWhileOpen").boolValue = true;

            smSerialized.FindProperty("btnEnglish").objectReferenceValue = btnEnGo.GetComponent<Button>();
            smSerialized.FindProperty("imgEnglishBg").objectReferenceValue = btnEnGo.GetComponent<Image>();
            smSerialized.FindProperty("txtEnglish").objectReferenceValue = txtEn;

            smSerialized.FindProperty("btnTurkish").objectReferenceValue = btnTrGo.GetComponent<Button>();
            smSerialized.FindProperty("imgTurkishBg").objectReferenceValue = btnTrGo.GetComponent<Image>();
            smSerialized.FindProperty("txtTurkish").objectReferenceValue = txtTr;

            smSerialized.FindProperty("btnPortuguese").objectReferenceValue = btnPtGo.GetComponent<Button>();
            smSerialized.FindProperty("imgPortugueseBg").objectReferenceValue = btnPtGo.GetComponent<Image>();
            smSerialized.FindProperty("txtPortuguese").objectReferenceValue = txtPt;

            smSerialized.FindProperty("btnSfxToggle").objectReferenceValue = sfxBtn;
            smSerialized.FindProperty("txtSfxLabel").objectReferenceValue = sfxLabelTxt;
            smSerialized.FindProperty("txtSfxStatus").objectReferenceValue = sfxStatusTxt;

            smSerialized.FindProperty("btnMusicToggle").objectReferenceValue = musicBtn;
            smSerialized.FindProperty("txtMusicLabel").objectReferenceValue = musicLabelTxt;
            smSerialized.FindProperty("txtMusicStatus").objectReferenceValue = musicStatusTxt;

            smSerialized.FindProperty("btnMainMenu").objectReferenceValue = mainMenuBtnGo.GetComponent<Button>();
            smSerialized.FindProperty("txtMainMenu").objectReferenceValue = mainMenuText;

            smSerialized.FindProperty("btnInstagram").objectReferenceValue = igBtnGo.GetComponent<Button>();
            smSerialized.FindProperty("txtInstagram").objectReferenceValue = igText;
            smSerialized.FindProperty("btnYouTube").objectReferenceValue = ytBtnGo.GetComponent<Button>();
            smSerialized.FindProperty("txtYouTube").objectReferenceValue = ytText;

            smSerialized.ApplyModifiedProperties();

            // Wire closeX button as well
            closeXGo.GetComponent<Button>().onClick.AddListener(smUI.Close);

            // 5. Wire into GameHUD2D
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("settingsButton").objectReferenceValue = settingsBtnGo.GetComponent<Button>();
            hudSerialized.FindProperty("inGameSettingsModal").objectReferenceValue = smUI;
            hudSerialized.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene);
            return "SampleScene in-game settings successfully added and saved!";
        }

        private static GameObject CreateButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Sprite sprite, Color color)
        {
            var btnGo = new GameObject(name);
            btnGo.transform.SetParent(parent, false);
            var rect = btnGo.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = btnGo.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            return btnGo;
        }

        private static Text CreateButtonText(Transform parent, Font font, int fontSize, Color color, string initialText, string locKey = null)
        {
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(parent, false);
            var rect = textGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var txt = textGo.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = initialText;

            if (!string.IsNullOrEmpty(locKey))
            {
                var loc = textGo.AddComponent<LocalizedText2D>();
                loc.SetKey(locKey);
            }
            return txt;
        }

        private static GameObject CreateAudioRow(Transform parent, string name, Vector2 pos, Font font, Sprite sprite, string label, string locKey, out Button btn, out Text statusTxt, out Text labelTxt)
        {
            var rowGo = new GameObject(name);
            rowGo.transform.SetParent(parent, false);
            var rect = rowGo.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(580f, 75f);

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(rect, false);
            var lRect = lblGo.AddComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0f, 0f);
            lRect.anchorMax = new Vector2(0.65f, 1f);
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = Vector2.zero;
            labelTxt = lblGo.AddComponent<Text>();
            labelTxt.font = font;
            labelTxt.fontSize = 24;
            labelTxt.fontStyle = FontStyle.Bold;
            labelTxt.alignment = TextAnchor.MiddleLeft;
            labelTxt.color = new Color(0.85f, 0.82f, 0.94f, 1f);
            labelTxt.text = label;
            var loc = lblGo.AddComponent<LocalizedText2D>();
            loc.SetKey(locKey);

            var toggleGo = CreateButton(rect, "Button_Toggle", new Vector2(200f, 0f), new Vector2(170f, 65f), sprite, new Color(0.24f, 0.20f, 0.32f, 1f));
            btn = toggleGo.GetComponent<Button>();
            statusTxt = CreateButtonText(toggleGo.transform, font, 24, new Color(0.48f, 0.78f, 0.52f, 1f), "ON");

            return rowGo;
        }
    }
}

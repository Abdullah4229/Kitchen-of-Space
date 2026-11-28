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
    public static class HowToPlaySceneBuilder
    {
        private const string GuideFolder = "Assets/Sprites/Oyun Tanıtım/";

        [MenuItem("Tools/Space Kitchen/Build HowToPlay Scene")]
        public static string BuildScene()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Roboto-Bold.ttf");
            var boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_RoundedBox.png");
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/ArkaPlan.jpg");

            Sprite sprKitchenEN = LoadGuideSprite(GuideFolder + "English_Kitchen.png");
            Sprite sprServiceEN = LoadGuideSprite(GuideFolder + "English_service.png");
            Sprite sprSettingEN = LoadGuideSprite(GuideFolder + "English_Setting.png");

            Sprite sprKitchenTR = LoadGuideSprite(GuideFolder + "Turkish_Kitchen.png");
            Sprite sprServiceTR = LoadGuideSprite(GuideFolder + "Turkish_service.png");
            Sprite sprSettingTR = LoadGuideSprite(GuideFolder + "Turkish_Setting.png");

            Sprite sprKitchenPT = LoadGuideSprite(GuideFolder + "Portuguese_Kitchen.png");
            Sprite sprServicePT = LoadGuideSprite(GuideFolder + "Portuguese_service.png");
            Sprite sprSettingPT = LoadGuideSprite(GuideFolder + "Portuguese_Setting.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.08f, 0.14f, 1f);
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem
            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            // 3. UI Canvas
            var canvasGo = new GameObject("UI_HowToPlayCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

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
                bgImg.color = new Color(0.35f, 0.34f, 0.42f, 1f);
                bgImg.raycastTarget = false;
            }

            // 4. SafeAreaContainer
            var safeAreaGo = new GameObject("SafeAreaContainer");
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            var safeRect = safeAreaGo.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaGo.AddComponent<SafeAreaHelper2D>();

            // 5. Header Bar (Top)
            var headerGo = new GameObject("Header_Bar");
            headerGo.transform.SetParent(safeRect, false);
            var headerRect = headerGo.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.5f, 0.94f);
            headerRect.anchorMax = new Vector2(0.5f, 0.94f);
            headerRect.sizeDelta = new Vector2(1000f, 96f);

            var backMenuBtnGo = CreateButton(headerRect, "Button_BackMenu", new Vector2(-390f, 0f), new Vector2(210f, 74f), boxSprite, new Color(0.28f, 0.24f, 0.38f, 0.98f));
            var backMenuTxt = CreateButtonText(backMenuBtnGo.transform, font, 24, new Color(0.92f, 0.90f, 0.98f, 1f), "[<-] MENU", "guide.back_menu");

            var titleGo = new GameObject("Text_HeaderTitle");
            titleGo.transform.SetParent(headerRect, false);
            var titleRect = titleGo.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.23f, 0f);
            titleRect.anchorMax = new Vector2(0.71f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            var headerTitleTxt = titleGo.AddComponent<Text>();
            headerTitleTxt.font = font;
            headerTitleTxt.fontSize = 34;
            headerTitleTxt.fontStyle = FontStyle.Bold;
            headerTitleTxt.alignment = TextAnchor.MiddleCenter;
            headerTitleTxt.color = new Color(0.98f, 0.85f, 0.45f, 1f);
            headerTitleTxt.text = "RESTAURANT GUIDE";

            var skipBtnGo = CreateButton(headerRect, "Button_Skip", new Vector2(365f, 0f), new Vector2(260f, 74f), boxSprite, new Color(0.32f, 0.68f, 0.55f, 1f));
            var skipTxt = CreateButtonText(skipBtnGo.transform, font, 24, Color.white, "START GAME [->]", "guide.skip");

            // 6. Presentation Card (Center)
            var cardGo = new GameObject("Guide_Card");
            cardGo.transform.SetParent(safeRect, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.505f);
            cardRect.anchorMax = new Vector2(0.5f, 0.505f);
            cardRect.sizeDelta = new Vector2(1010f, 1420f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.13f, 0.11f, 0.19f, 0.98f);

            var cardOutline = cardGo.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.96f, 0.82f, 0.44f, 0.45f);
            cardOutline.effectDistance = new Vector2(3f, -3f);

            // Step Badge (e.g. "AŞAMA 1 / 4")
            var badgeGo = new GameObject("Text_Badge");
            badgeGo.transform.SetParent(cardRect, false);
            var badgeRect = badgeGo.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.5f, 0.955f);
            badgeRect.anchorMax = new Vector2(0.5f, 0.955f);
            badgeRect.sizeDelta = new Vector2(450f, 44f);
            var badgeTxt = badgeGo.AddComponent<Text>();
            badgeTxt.font = font;
            badgeTxt.fontSize = 24;
            badgeTxt.fontStyle = FontStyle.Bold;
            badgeTxt.alignment = TextAnchor.MiddleCenter;
            badgeTxt.color = new Color(0.96f, 0.82f, 0.44f, 1f);
            badgeTxt.text = "STEP 1 / 4";

            // Slide Title
            var stGo = new GameObject("Text_SlideTitle");
            stGo.transform.SetParent(cardRect, false);
            var stRect = stGo.AddComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.5f, 0.90f);
            stRect.anchorMax = new Vector2(0.5f, 0.90f);
            stRect.sizeDelta = new Vector2(950f, 64f);
            var slideTitleTxt = stGo.AddComponent<Text>();
            slideTitleTxt.font = font;
            slideTitleTxt.fontSize = 33;
            slideTitleTxt.fontStyle = FontStyle.Bold;
            slideTitleTxt.alignment = TextAnchor.MiddleCenter;
            slideTitleTxt.color = new Color(0.95f, 0.93f, 1.0f, 1f);
            slideTitleTxt.text = "1. ÜST BUTONLAR, TARİF DEFTERİ & BARLAR";

            // Divider Line
            var divGo = new GameObject("Divider");
            divGo.transform.SetParent(cardRect, false);
            var divRect = divGo.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0.5f, 0.86f);
            divRect.anchorMax = new Vector2(0.5f, 0.86f);
            divRect.sizeDelta = new Vector2(950f, 4f);
            var divImg = divGo.AddComponent<Image>();
            divImg.color = new Color(0.32f, 0.28f, 0.44f, 1f);

            // Left Side: Framed Localized Screenshot Showcase
            var frameGo = new GameObject("Screenshot_Frame");
            frameGo.transform.SetParent(cardRect, false);
            var frameRect = frameGo.AddComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.025f, 0.085f);
            frameRect.anchorMax = new Vector2(0.455f, 0.84f);
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = boxSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.08f, 0.07f, 0.12f, 1f);

            var frameOutline = frameGo.AddComponent<Outline>();
            frameOutline.effectColor = new Color(0.96f, 0.82f, 0.44f, 0.80f);
            frameOutline.effectDistance = new Vector2(3f, -3f);

            var screenGo = new GameObject("Image_Screenshot");
            screenGo.transform.SetParent(frameRect, false);
            var screenRect = screenGo.AddComponent<RectTransform>();
            screenRect.anchorMin = new Vector2(0.025f, 0.015f);
            screenRect.anchorMax = new Vector2(0.975f, 0.985f);
            screenRect.offsetMin = Vector2.zero;
            screenRect.offsetMax = Vector2.zero;
            var screenImg = screenGo.AddComponent<Image>();
            screenImg.sprite = sprKitchenTR != null ? sprKitchenTR : sprKitchenEN;
            screenImg.preserveAspect = true;
            screenImg.raycastTarget = false;

            // Right Side: Detailed Explanation Body Text
            var sbGo = new GameObject("Text_SlideBody");
            sbGo.transform.SetParent(cardRect, false);
            var sbRect = sbGo.AddComponent<RectTransform>();
            sbRect.anchorMin = new Vector2(0.475f, 0.085f);
            sbRect.anchorMax = new Vector2(0.975f, 0.84f);
            sbRect.offsetMin = Vector2.zero;
            sbRect.offsetMax = Vector2.zero;
            var slideBodyTxt = sbGo.AddComponent<Text>();
            slideBodyTxt.font = font;
            slideBodyTxt.fontSize = 23;
            slideBodyTxt.fontStyle = FontStyle.Bold;
            slideBodyTxt.alignment = TextAnchor.MiddleLeft;
            slideBodyTxt.lineSpacing = 1.18f;
            slideBodyTxt.color = new Color(0.90f, 0.88f, 0.97f, 1f);
            slideBodyTxt.text = "Slide instructions here...";

            // Dots Indicator
            var dotsGo = new GameObject("Text_Dots");
            dotsGo.transform.SetParent(cardRect, false);
            var dotsRect = dotsGo.AddComponent<RectTransform>();
            dotsRect.anchorMin = new Vector2(0.5f, 0.035f);
            dotsRect.anchorMax = new Vector2(0.5f, 0.035f);
            dotsRect.sizeDelta = new Vector2(400f, 44f);
            var dotsTxt = dotsGo.AddComponent<Text>();
            dotsTxt.font = font;
            dotsTxt.fontSize = 32;
            dotsTxt.fontStyle = FontStyle.Bold;
            dotsTxt.alignment = TextAnchor.MiddleCenter;
            dotsTxt.color = new Color(0.96f, 0.82f, 0.44f, 1f);
            dotsTxt.text = "●   ○   ○   ○";

            // 7. Navigation Buttons (Bottom)
            var navContainerGo = new GameObject("Nav_Buttons");
            navContainerGo.transform.SetParent(safeRect, false);
            var navRect = navContainerGo.AddComponent<RectTransform>();
            navRect.anchorMin = new Vector2(0.5f, 0.065f);
            navRect.anchorMax = new Vector2(0.5f, 0.065f);
            navRect.sizeDelta = new Vector2(960f, 100f);

            var prevBtnGo = CreateButton(navRect, "Button_Prev", new Vector2(-250f, 0f), new Vector2(380f, 88f), boxSprite, new Color(0.28f, 0.24f, 0.38f, 1f));
            var prevTxt = CreateButtonText(prevBtnGo.transform, font, 28, new Color(0.88f, 0.85f, 0.95f, 1f), "[<-] GERİ", "guide.prev");

            var nextBtnGo = CreateButton(navRect, "Button_Next", new Vector2(250f, 0f), new Vector2(380f, 88f), boxSprite, new Color(0.96f, 0.80f, 0.38f, 1f));
            var nextTxt = CreateButtonText(nextBtnGo.transform, font, 28, new Color(0.18f, 0.12f, 0.08f, 1f), "İLERİ [->]", "guide.next");

            // 8. Attach and Wire HowToPlayController2D
            var ctrl = canvasGo.AddComponent<HowToPlayController2D>();
            var serialized = new SerializedObject(ctrl);
            serialized.FindProperty("gameSceneName").stringValue = "SampleScene";
            serialized.FindProperty("mainMenuSceneName").stringValue = "MainMenuScene";
            serialized.FindProperty("btnBackMenu").objectReferenceValue = backMenuBtnGo.GetComponent<Button>();
            serialized.FindProperty("txtBackMenu").objectReferenceValue = backMenuTxt;
            serialized.FindProperty("txtHeaderTitle").objectReferenceValue = headerTitleTxt;
            serialized.FindProperty("btnSkip").objectReferenceValue = skipBtnGo.GetComponent<Button>();
            serialized.FindProperty("txtSkip").objectReferenceValue = skipTxt;

            serialized.FindProperty("txtSlideBadge").objectReferenceValue = badgeTxt;
            serialized.FindProperty("txtSlideTitle").objectReferenceValue = slideTitleTxt;
            serialized.FindProperty("imgSlideScreenshot").objectReferenceValue = screenImg;
            serialized.FindProperty("txtSlideBody").objectReferenceValue = slideBodyTxt;
            serialized.FindProperty("txtDots").objectReferenceValue = dotsTxt;

            serialized.FindProperty("sprKitchenEN").objectReferenceValue = sprKitchenEN;
            serialized.FindProperty("sprServiceEN").objectReferenceValue = sprServiceEN;
            serialized.FindProperty("sprSettingEN").objectReferenceValue = sprSettingEN;

            serialized.FindProperty("sprKitchenTR").objectReferenceValue = sprKitchenTR;
            serialized.FindProperty("sprServiceTR").objectReferenceValue = sprServiceTR;
            serialized.FindProperty("sprSettingTR").objectReferenceValue = sprSettingTR;

            serialized.FindProperty("sprKitchenPT").objectReferenceValue = sprKitchenPT;
            serialized.FindProperty("sprServicePT").objectReferenceValue = sprServicePT;
            serialized.FindProperty("sprSettingPT").objectReferenceValue = sprSettingPT;

            serialized.FindProperty("btnPrev").objectReferenceValue = prevBtnGo.GetComponent<Button>();
            serialized.FindProperty("txtPrev").objectReferenceValue = prevTxt;
            serialized.FindProperty("btnNext").objectReferenceValue = nextBtnGo.GetComponent<Button>();
            serialized.FindProperty("txtNext").objectReferenceValue = nextTxt;
            serialized.ApplyModifiedProperties();

            // Save Scene
            string scenePath = "Assets/Scenes/HowToPlayScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            return "HowToPlayScene successfully built with localized screenshots and saved!";
        }

        private static Sprite LoadGuideSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;

            // Load sub-assets in case SpriteMode is Multiple (e.g. Turkish_Kitchen_0)
            var allAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (allAssets != null)
            {
                foreach (var asset in allAssets)
                {
                    if (asset is Sprite s)
                    {
                        return s;
                    }
                }
            }
            return null;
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
    }
}

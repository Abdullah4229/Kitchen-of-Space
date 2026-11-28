#if UNITY_EDITOR
using SpaceKitchen.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

namespace SpaceKitchen.Editor
{
    /// <summary>
    /// Ensures portrait intro cinematics use mobile-friendly H.264 transcoding and reduced bitrate/resolution
    /// so APK/AAB size stays small on Android/iOS without manually editing .meta YAML.
    /// Also ensures any open MainMenuScene keeps introHeroClip and introRestaurantClip serialized cleanly.
    /// </summary>
    [InitializeOnLoad]
    public static class IntroVideoOptimizerEditor2D
    {
        private static readonly string[] IntroVideoPaths =
        {
            "Assets/Sprites/Giris/hero_flyby.mp4",
            "Assets/Sprites/Giris/restoran_animasyon.mp4",
            "Assets/Sprites/Giris/planet_1_to_2.mp4",
            "Assets/Sprites/Giris/planet_2_to_1.mp4",
            "Assets/Resources/Transitions/planet_1_to_2.mp4",
            "Assets/Resources/Transitions/planet_2_to_1.mp4"
        };

        static IntroVideoOptimizerEditor2D()
        {
            EditorApplication.delayCall += EnsureIntroVideosOptimized;
        }

        [MenuItem("KitchenOfSpace/Optimize Intro Videos")]
        public static void EnsureIntroVideosOptimized()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            bool assetsChanged = false;
            for (int i = 0; i < IntroVideoPaths.Length; i++)
            {
                if (OptimizeSingleClip(IntroVideoPaths[i]))
                {
                    assetsChanged = true;
                }
            }

            bool sceneChanged = EnsureMainMenuClipsAssignedInOpenScene();

            if (sceneChanged)
            {
                EditorSceneManager.SaveOpenScenes();
            }

            if (assetsChanged || sceneChanged)
            {
                AssetDatabase.SaveAssets();
            }
        }

        private static bool EnsureMainMenuClipsAssignedInOpenScene()
        {
            var mainMenu = Object.FindAnyObjectByType<MainMenuController2D>(FindObjectsInactive.Include);
            if (mainMenu == null)
            {
                return false;
            }

            var heroClip = AssetDatabase.LoadAssetAtPath<VideoClip>(IntroVideoPaths[0]);
            var restaurantClip = AssetDatabase.LoadAssetAtPath<VideoClip>(IntroVideoPaths[1]);
            var companyLogo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/logo.png");
            if (heroClip == null && restaurantClip == null && companyLogo == null)
            {
                return false;
            }

            var serialized = new SerializedObject(mainMenu);
            var heroProp = serialized.FindProperty("introHeroClip");
            var restaurantProp = serialized.FindProperty("introRestaurantClip");
            var logoProp = serialized.FindProperty("companyLogoSprite");

            bool modified = false;
            if (heroProp != null && heroProp.objectReferenceValue == null && heroClip != null)
            {
                heroProp.objectReferenceValue = heroClip;
                modified = true;
            }

            if (restaurantProp != null && restaurantProp.objectReferenceValue == null && restaurantClip != null)
            {
                restaurantProp.objectReferenceValue = restaurantClip;
                modified = true;
            }

            if (logoProp != null && logoProp.objectReferenceValue != companyLogo && companyLogo != null)
            {
                logoProp.objectReferenceValue = companyLogo;
                modified = true;
            }

            Transform logoTr = mainMenu.transform.Find("SafeAreaContainer/Header_Container/Image_Logo");
            if (logoTr != null && companyLogo != null && logoTr.TryGetComponent<UnityEngine.UI.Image>(out var logoImg))
            {
                if (logoImg.sprite != companyLogo)
                {
                    logoImg.sprite = companyLogo;
                    EditorUtility.SetDirty(logoImg);
                    modified = true;
                }
            }

            if (!modified)
            {
                return false;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mainMenu);
            EditorSceneManager.MarkSceneDirty(mainMenu.gameObject.scene);
            return true;
        }

        private static bool OptimizeSingleClip(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as VideoClipImporter;
            if (importer == null)
            {
                return false;
            }

            VideoImporterTargetSettings currentDefault = importer.defaultTargetSettings;
            VideoImporterTargetSettings currentAndroid = importer.GetTargetSettings("Android");
            if (currentDefault != null &&
                currentDefault.enableTranscoding &&
                currentDefault.bitrateMode == VideoBitrateMode.High &&
                currentDefault.spatialQuality == VideoSpatialQuality.HighSpatialQuality &&
                currentDefault.resizeMode == VideoResizeMode.OriginalSize &&
                currentAndroid != null &&
                currentAndroid.enableTranscoding &&
                currentAndroid.bitrateMode == VideoBitrateMode.High &&
                currentAndroid.spatialQuality == VideoSpatialQuality.HighSpatialQuality &&
                currentAndroid.resizeMode == VideoResizeMode.OriginalSize)
            {
                return false;
            }

            VideoImporterTargetSettings defaultSettings = currentDefault ?? new VideoImporterTargetSettings();
            ApplyHighQualityMobileSettings(defaultSettings);
            importer.defaultTargetSettings = defaultSettings;

            VideoImporterTargetSettings androidSettings = currentAndroid ?? new VideoImporterTargetSettings();
            ApplyHighQualityMobileSettings(androidSettings);
            importer.SetTargetSettings("Android", androidSettings);

            importer.SaveAndReimport();
            Debug.Log($"[IntroVideoOptimizerEditor2D] Upgraded intro video import settings to High Quality Original Resolution: {assetPath}");
            return true;
        }

        private static void ApplyHighQualityMobileSettings(VideoImporterTargetSettings settings)
        {
            settings.enableTranscoding = true;
            settings.codec = VideoCodec.H264;
            settings.bitrateMode = VideoBitrateMode.High;
            settings.spatialQuality = VideoSpatialQuality.HighSpatialQuality;
            settings.resizeMode = VideoResizeMode.OriginalSize;
        }
    }
}
#endif

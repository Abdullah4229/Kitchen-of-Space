using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using SpaceKitchen.UI;

namespace SpaceKitchen.Editor
{
    public static class EnvironmentSceneBuilder
    {
        private static readonly Color DimmedBackgroundColor = new Color(0.50f, 0.50f, 0.55f, 1f);

        [MenuItem("Tools/Space Kitchen/Dim Background Further")]
        public static string DimBackgroundFurther()
        {
            string scenePath = "Assets/Scenes/SampleScene.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var kitchenBg = GameObject.Find("Kitchen_Background");
            if (kitchenBg != null)
            {
                var sr = kitchenBg.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = DimmedBackgroundColor;
                    EditorUtility.SetDirty(sr);
                }
            }

            var serviceBg = GameObject.Find("Service_Background");
            if (serviceBg != null)
            {
                var sr = serviceBg.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = DimmedBackgroundColor;
                    EditorUtility.SetDirty(sr);
                }
            }

            EditorSceneManager.SaveScene(scene);
            return "Backgrounds dimmed to " + DimmedBackgroundColor;
        }

        [MenuItem("Tools/Space Kitchen/Clean Up Podiums And Set Black Checkmark")]
        public static string CleanUpPodiumsAndSetBlackCheckmark()
        {
            // 1. Open SampleScene
            string scenePath = "Assets/Scenes/SampleScene.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // 2. Remove any old podium/shadow child objects
            string[] names = {
                "Station_CuttingBoard", "Station_StewPot", "Station_BurgerCounter",
                "Station_TrashRecycler", "Station_ServicePass_Kitchen",
                "Customer_Table_01", "Customer_Table_02", "Customer_Table_03", "Customer_Table_04",
                "Waiter_AstroBot"
            };

            for (int i = 0; i < names.Length; i++)
            {
                var go = GameObject.Find(names[i]);
                if (go == null) continue;

                var podiumChild = go.transform.Find("_StationPodium");
                if (podiumChild != null)
                {
                    UnityEngine.Object.DestroyImmediate(podiumChild.gameObject);
                }

                var shadowChild = go.transform.Find("_CosmicDropShadow");
                if (shadowChild != null)
                {
                    UnityEngine.Object.DestroyImmediate(shadowChild.gameObject);
                }

                EditorUtility.SetDirty(go);
            }

            // 3. Serialize RecipeChecklistUI2D fields in SampleScene
            var checklist = UnityEngine.Object.FindAnyObjectByType<RecipeChecklistUI2D>();
            if (checklist != null)
            {
                var so = new SerializedObject(checklist);
                so.FindProperty("pendingTextColor").colorValue = new Color(0.10f, 0.10f, 0.12f, 1f);
                so.FindProperty("completedTextColor").colorValue = new Color(0.08f, 0.65f, 0.22f, 1f);
                so.FindProperty("pendingIconColor").colorValue = new Color(0.10f, 0.10f, 0.12f, 0.20f);
                so.FindProperty("completedIconColor").colorValue = new Color(0.10f, 0.10f, 0.12f, 1f);
                so.FindProperty("headerIdleColor").colorValue = new Color(0.12f, 0.12f, 0.14f, 1f);
                so.FindProperty("headerActiveOrderColor").colorValue = new Color(0.85f, 0.12f, 0.12f, 1f);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(checklist);
            }

            // 4. Update all checkmark Icons in Notebook_Paper to faint black by default
            var paperGo = GameObject.Find("Notebook_Paper");
            if (paperGo != null)
            {
                var images = paperGo.GetComponentsInChildren<Image>(true);
                for (int i = 0; i < images.Length; i++)
                {
                    if (images[i].gameObject.name == "Icon")
                    {
                        images[i].color = new Color(0.10f, 0.10f, 0.12f, 0.20f);
                        EditorUtility.SetDirty(images[i]);
                    }
                }
            }

            // 5. Ensure notebook ruled lines are 2.8px bold
            ApplyRecipeNotebookLines();

            EditorSceneManager.SaveScene(scene);
            return "Podiums cleaned up and black checkmarks configured!";
        }

        public static void ApplyRecipeNotebookLines()
        {
            var paperGo = GameObject.Find("Notebook_Paper");
            if (paperGo == null) return;

            var lineColor = new Color(0.10f, 0.10f, 0.12f, 0.65f);

            for (int c = 0; c < 3; c++)
            {
                var col = paperGo.transform.Find($"Col_{c}");
                if (col == null) continue;

                var headerTf = col.Find("Header");
                if (headerTf != null)
                {
                    var headerText = headerTf.GetComponent<Text>();
                    if (headerText != null && headerText.color == Color.white)
                    {
                        headerText.color = new Color(0.12f, 0.12f, 0.14f, 1f);
                        EditorUtility.SetDirty(headerText);
                    }
                }

                var headerLineTf = col.Find("HeaderLine");
                if (headerLineTf != null)
                {
                    var headerLineImg = headerLineTf.GetComponent<Image>();
                    if (headerLineImg != null)
                    {
                        headerLineImg.color = new Color(0.10f, 0.10f, 0.12f, 0.85f);
                        EditorUtility.SetDirty(headerLineImg);
                    }
                }

                for (int r = 0; r < 5; r++)
                {
                    var rowTf = col.Find($"Row_{r}");
                    if (rowTf == null) continue;

                    var labelTf = rowTf.Find("Label");
                    if (labelTf != null)
                    {
                        var labelText = labelTf.GetComponent<Text>();
                        if (labelText != null && labelText.color == Color.white)
                        {
                            labelText.color = new Color(0.10f, 0.10f, 0.12f, 1f);
                            EditorUtility.SetDirty(labelText);
                        }
                    }

                    var lineTf = rowTf.Find("Line_Ruled");
                    GameObject lineGo = lineTf != null ? lineTf.gameObject : null;
                    if (lineGo == null)
                    {
                        lineGo = new GameObject("Line_Ruled");
                        lineGo.transform.SetParent(rowTf, false);
                        var rect = lineGo.AddComponent<RectTransform>();
                        rect.anchorMin = new Vector2(0f, 0f);
                        rect.anchorMax = new Vector2(1f, 0f);
                        rect.pivot = new Vector2(0.5f, 0f);
                        rect.anchoredPosition = new Vector2(0f, 0f);
                        rect.sizeDelta = new Vector2(0f, 2.8f);

                        var img = lineGo.AddComponent<Image>();
                        img.color = lineColor;
                        img.raycastTarget = false;
                        EditorUtility.SetDirty(lineGo);
                    }
                    else
                    {
                        var rect = lineGo.GetComponent<RectTransform>();
                        if (rect != null)
                        {
                            rect.sizeDelta = new Vector2(0f, 2.8f);
                            EditorUtility.SetDirty(rect);
                        }
                        var img = lineGo.GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = lineColor;
                            EditorUtility.SetDirty(img);
                        }
                    }
                }
            }
        }

        public static void FixCheckmarkSpriteOrientation()
        {
            string path = "Assets/Sprites/Sprite_Checkmark.png";
            if (!File.Exists(path)) return;

            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2);
            tex.LoadImage(bytes);
            int w = tex.width;
            int h = tex.height;

            var flipped = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    flipped.SetPixel(x, h - 1 - y, tex.GetPixel(x, y));
                }
            }
            flipped.Apply();
            byte[] outBytes = flipped.EncodeToPNG();
            File.WriteAllBytes(path, outBytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        [MenuItem("Tools/Space Kitchen/Apply User Backgrounds")]
        public static string ApplyUserBackgrounds()
        {
            ConfigureBackgroundImporter("Assets/Sprites/ArkaPlan.jpg");
            ConfigureBackgroundImporter("Assets/Sprites/Servis arka plan.jpg");

            var kitchenSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/ArkaPlan.jpg");
            var serviceSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Servis arka plan.jpg");

            if (kitchenSprite == null || serviceSprite == null)
            {
                return "Failed to load background sprites.";
            }

            string scenePath = "Assets/Scenes/SampleScene.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var kitchenEnv = GameObject.Find("[Environment_PlayArea_Kitchen]");
            if (kitchenEnv != null)
            {
                var oldRoot = kitchenEnv.transform.Find("Kitchen_Environment_Root");
                if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);
                var oldBg = kitchenEnv.transform.Find("Kitchen_Background");
                if (oldBg != null) UnityEngine.Object.DestroyImmediate(oldBg.gameObject);

                var bgGo = new GameObject("Kitchen_Background");
                bgGo.transform.SetParent(kitchenEnv.transform, false);
                bgGo.transform.position = new Vector3(0f, 0f, 0f);
                bgGo.transform.localScale = new Vector3(1.58f, 1.58f, 1f);

                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = kitchenSprite;
                sr.sortingOrder = -10;
                sr.color = DimmedBackgroundColor;
            }

            var serviceEnv = GameObject.Find("[Environment_PlayArea_Service]");
            if (serviceEnv != null)
            {
                var oldRoot = serviceEnv.transform.Find("Service_Environment_Root");
                if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);
                var oldDoor = serviceEnv.transform.Find("Airlock_Entrance");
                if (oldDoor != null) UnityEngine.Object.DestroyImmediate(oldDoor.gameObject);
                var oldBg = serviceEnv.transform.Find("Service_Background");
                if (oldBg != null) UnityEngine.Object.DestroyImmediate(oldBg.gameObject);

                var looseDoor = GameObject.Find("Airlock_Entrance");
                if (looseDoor != null) UnityEngine.Object.DestroyImmediate(looseDoor);

                var bgGo = new GameObject("Service_Background");
                bgGo.transform.SetParent(serviceEnv.transform, false);
                bgGo.transform.position = new Vector3(24f, 0f, 0f);
                bgGo.transform.localScale = new Vector3(1.58f, 1.58f, 1f);

                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = serviceSprite;
                sr.sortingOrder = -10;
                sr.color = DimmedBackgroundColor;
            }

            EditorSceneManager.SaveScene(scene);
            return "User backgrounds successfully applied!";
        }

        private static void ConfigureBackgroundImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool modified = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    modified = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    modified = true;
                }
                if (importer.spritePivot != new Vector2(0.5f, 0.5f))
                {
                    importer.spritePivot = new Vector2(0.5f, 0.5f);
                    modified = true;
                }
                if (modified)
                {
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
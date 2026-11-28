using UnityEngine;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Automatically applies a cozy pastel pink-violet cosmic dessert ambiance and updates world station labels
    /// when running inside SweetPlanetScene (Planet 2), without ever altering any world transform.localScale.
    /// </summary>
    [DisallowMultipleComponent]
    public class SweetPlanetAtmosphere2D : MonoBehaviour
    {
        public static SweetPlanetAtmosphere2D Instance { get; private set; }

        public static void EnsureIfSweetPlanet()
        {
            if (!GameManager2D.IsSweetPlanetActive) return;
            if (Instance != null) return;

            var go = new GameObject("SweetPlanetAtmosphere2D");
            Instance = go.AddComponent<SweetPlanetAtmosphere2D>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Start()
        {
            ApplySweetPlanetVisualTheme();
            RefreshSweetStationLabels();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshSweetStationLabels();
        }

        private void ApplySweetPlanetVisualTheme()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.16f, 0.08f, 0.24f, 1f);
            }
        }

        public void RefreshSweetStationLabels()
        {
            if (!GameManager2D.IsSweetPlanetActive) return;

            var burgerStation = FindAnyObjectByType<Stations.BurgerAssemblyStation2D>();
            if (burgerStation != null)
            {
                SetChildTmpText(burgerStation.transform, LocalizationManager2D.Get("station.waffle"));
            }

            var boardStation = FindAnyObjectByType<Stations.StationBase2D>();
            if (boardStation != null)
            {
                SetChildTmpText(boardStation.transform, LocalizationManager2D.Get("station.sweet_chop"));
            }

            var pots = FindObjectsByType<Stations.CookingPotStation2D>(FindObjectsInactive.Include);
            for (int i = 0; i < pots.Length; i++)
            {
                var p = pots[i];
                if (p == null) continue;
                bool isSundae = p.PrimaryDishType == Entities.IngredientType.StarSundae;
                SetChildTmpText(p.transform, LocalizationManager2D.Get(isSundae ? "station.sundae" : "station.souffle"));
            }
        }

        private static void SetChildTmpText(Transform stationRoot, string label)
        {
            if (stationRoot == null) return;
            var tmps = stationRoot.GetComponentsInChildren<TMPro.TextMeshPro>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                var t = tmps[i];
                if (t == null) continue;
                // SkipStationLockSign text which has its own dynamic lock pricing
                if (t.transform.parent != null && t.transform.parent.name == "StationLockSign") continue;
                t.text = label;
            }
        }
    }
}

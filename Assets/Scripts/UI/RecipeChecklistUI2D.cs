using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceKitchen.Entities;
using SpaceKitchen.Stations;
using SpaceKitchen.Localization;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Notebook-style horizontal recipe panel that opens to the right of the Recipe button,
    /// displaying all 3 recipes (Space Menemen, Cosmic Burger, Galactic Stew) side by side
    /// with live ingredient checkmarks AND live customer order counts for each dish.
    /// </summary>
    [DisallowMultipleComponent]
    public class RecipeChecklistUI2D : MonoBehaviour
    {
        [Serializable]
        public struct ChecklistRowUI
        {
            public GameObject rowObject;
            public Image checkmarkIcon;
            public Text labelText;
        }

        [Serializable]
        public struct RecipeIngredientItem
        {
            public IngredientType type;
            public string displayName;

            public RecipeIngredientItem(IngredientType type, string displayName)
            {
                this.type = type;
                this.displayName = displayName;
            }
        }

        [Header("Station References")]
        [SerializeField] private CookingPotStation2D targetPot;
        [SerializeField] private BurgerAssemblyStation2D targetBurgerStation;
        [SerializeField] private CookingPotStation2D targetStewPot;

        [Header("UI Panels")]
        [SerializeField] private GameObject recipePanelContent;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text toggleButtonText;
        [SerializeField] private Text recipeTitleText;
        [SerializeField] private Button prevRecipeButton;
        [SerializeField] private Button nextRecipeButton;

        [Header("Notebook 3-Column Headers (Live Order Demand)")]
        [SerializeField] private Text menemenHeaderText;
        [SerializeField] private Text burgerHeaderText;
        [SerializeField] private Text stewHeaderText;

        [Header("Notebook 3-Column Rows")]
        [SerializeField] private ChecklistRowUI[] menemenRows;
        [SerializeField] private ChecklistRowUI[] burgerRows;
        [SerializeField] private ChecklistRowUI[] stewRows;

        [Header("Legacy Fallback Rows")]
        [SerializeField] private ChecklistRowUI[] rows;

        [Header("Notebook Colors")]
        [SerializeField] private Color pendingTextColor = new Color(0.10f, 0.10f, 0.12f, 1f);
        [SerializeField] private Color completedTextColor = new Color(0.08f, 0.65f, 0.22f, 1f);
        [SerializeField] private Color pendingIconColor = new Color(0.10f, 0.10f, 0.12f, 0.20f);
        [SerializeField] private Color completedIconColor = new Color(0.10f, 0.10f, 0.12f, 1f);
        [SerializeField] private Color headerIdleColor = new Color(0.12f, 0.12f, 0.14f, 1f);
        [SerializeField] private Color headerActiveOrderColor = new Color(0.85f, 0.12f, 0.12f, 1f);

        private readonly List<RecipeIngredientItem> menemenRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.SlicedTomato, "Tomato"),
            new RecipeIngredientItem(IngredientType.ChoppedPepper, "Pepper"),
            new RecipeIngredientItem(IngredientType.ChoppedOnion, "Onion"),
            new RecipeIngredientItem(IngredientType.Egg, "Egg")
        };

        private readonly List<RecipeIngredientItem> burgerRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.BurgerBun, "Bun"),
            new RecipeIngredientItem(IngredientType.BurgerPatty, "Meat"),
            new RecipeIngredientItem(IngredientType.SlicedTomato, "Tomato")
        };

        private readonly List<RecipeIngredientItem> stewRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.BurgerPatty, "Meat"),
            new RecipeIngredientItem(IngredientType.ChoppedPotato, "Potato"),
            new RecipeIngredientItem(IngredientType.ChoppedOnion, "Onion"),
            new RecipeIngredientItem(IngredientType.ChoppedPepper, "Pepper"),
            new RecipeIngredientItem(IngredientType.SlicedTomato, "Tomato")
        };

        // Planet 2 (Sweet Planet) 3 Dessert Columns: Waffle | Soufflé | Sundae
        private readonly List<RecipeIngredientItem> waffleRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.WaffleBatter, "Batter"),
            new RecipeIngredientItem(IngredientType.SlicedStrawberry, "Strawberry"),
            new RecipeIngredientItem(IngredientType.StarCream, "Star Cream")
        };

        private readonly List<RecipeIngredientItem> souffleRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.WaffleBatter, "Batter"),
            new RecipeIngredientItem(IngredientType.CrushedCocoa, "Cocoa"),
            new RecipeIngredientItem(IngredientType.SlicedBanana, "Banana"),
            new RecipeIngredientItem(IngredientType.StarCream, "Star Cream")
        };

        private readonly List<RecipeIngredientItem> sundaeRecipe = new List<RecipeIngredientItem>
        {
            new RecipeIngredientItem(IngredientType.SlicedStrawberry, "Strawberry"),
            new RecipeIngredientItem(IngredientType.SlicedBanana, "Banana"),
            new RecipeIngredientItem(IngredientType.CrushedCocoa, "Cocoa"),
            new RecipeIngredientItem(IngredientType.StarCream, "Star Cream")
        };

        private Customer2D[] cachedCustomers;
        private bool isOpen = true;

        private void Awake()
        {
            pendingTextColor = new Color(0.10f, 0.10f, 0.12f, 1f);
            completedTextColor = new Color(0.08f, 0.65f, 0.22f, 1f);
            pendingIconColor = new Color(0.10f, 0.10f, 0.12f, 0.20f);
            completedIconColor = new Color(0.10f, 0.10f, 0.12f, 1f);
            headerIdleColor = new Color(0.12f, 0.12f, 0.14f, 1f);
            headerActiveOrderColor = new Color(0.85f, 0.12f, 0.12f, 1f);
        }

        private void OnEnable()
        {
            Customer2D.OnAnyCustomerStateChanged += RefreshDisplay;
            Customer2D.OnAnyCustomerArrived += HandleCustomerArrived;
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            Customer2D.OnAnyCustomerStateChanged -= RefreshDisplay;
            Customer2D.OnAnyCustomerArrived -= HandleCustomerArrived;
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshDisplay();
            UpdateToggleButtonLabel();
        }

        private void Start()
        {
            cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            AutoResolveStations();
            SubscribeStations();

            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnDishUnlocked += HandleDishUnlocked;
            }

            if (toggleButton != null)
            {
                toggleButton.onClick.RemoveAllListeners();
                toggleButton.onClick.AddListener(TogglePanel);
            }

            if (recipePanelContent != null)
            {
                isOpen = recipePanelContent.activeSelf;
            }

            RefreshDisplay();
            UpdateToggleButtonLabel();
            EnsureNotebookRuledLines();
            StartCoroutine(CoDeferredInitialRefresh());
        }

        private void HandleDishUnlocked(IngredientType dishType)
        {
            RefreshDisplay();
        }

        private void EnsureNotebookRuledLines()
        {
            var allRows = new List<ChecklistRowUI>();
            if (menemenRows != null) allRows.AddRange(menemenRows);
            if (burgerRows != null) allRows.AddRange(burgerRows);
            if (stewRows != null) allRows.AddRange(stewRows);

            for (int i = 0; i < allRows.Count; i++)
            {
                var rowGo = allRows[i].rowObject;
                if (rowGo == null) continue;

                var lineTf = rowGo.transform.Find("Line_Ruled");
                GameObject lineGo = lineTf != null ? lineTf.gameObject : null;
                if (lineGo == null)
                {
                    lineGo = new GameObject("Line_Ruled");
                    lineGo.transform.SetParent(rowGo.transform, false);
                    var rect = lineGo.AddComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 0f);
                    rect.anchoredPosition = new Vector2(0f, 0f);
                    rect.sizeDelta = new Vector2(0f, 2.8f);

                    var img = lineGo.AddComponent<Image>();
                    img.color = new Color(0.10f, 0.10f, 0.12f, 0.65f);
                    img.raycastTarget = false;
                }
                else
                {
                    var rect = lineGo.GetComponent<RectTransform>();
                    if (rect != null) rect.sizeDelta = new Vector2(0f, 2.8f);
                    var img = lineGo.GetComponent<Image>();
                    if (img != null) img.color = new Color(0.10f, 0.10f, 0.12f, 0.65f);
                }
            }

            if (recipeTitleText != null)
            {
                recipeTitleText.color = new Color(0.10f, 0.10f, 0.12f, 1f);
            }

            // Enforce left-to-right column order: 1. Hamburger (Col_1), 2. Menemen (Col_0), 3. Stew (Col_2)
            if (recipePanelContent != null)
            {
                var paper = recipePanelContent.transform.Find("Notebook_Paper");
                if (paper != null)
                {
                    var colMenemen = paper.Find("Col_0") as RectTransform;
                    var colBurger = paper.Find("Col_1") as RectTransform;
                    var colStew = paper.Find("Col_2") as RectTransform;

                    if (colBurger != null)
                    {
                        colBurger.anchorMin = new Vector2(0.00f, 0.00f);
                        colBurger.anchorMax = new Vector2(0.33f, 1.00f);
                    }
                    if (colMenemen != null)
                    {
                        colMenemen.anchorMin = new Vector2(0.33f, 0.00f);
                        colMenemen.anchorMax = new Vector2(0.67f, 1.00f);
                    }
                    if (colStew != null)
                    {
                        colStew.anchorMin = new Vector2(0.67f, 0.00f);
                        colStew.anchorMax = new Vector2(1.00f, 1.00f);
                    }
                }
            }
        }

        private System.Collections.IEnumerator CoDeferredInitialRefresh()
        {
            yield return new WaitForEndOfFrame();
            RefreshDisplay();
        }

        private void HandleCustomerArrived(Customer2D customer)
        {
            RefreshDisplay();
        }

        private void AutoResolveStations()
        {
            if (targetPot == null || targetStewPot == null)
            {
                var pots = FindObjectsByType<CookingPotStation2D>(FindObjectsInactive.Include);
                for (int i = 0; i < pots.Length; i++)
                {
                    if (pots[i] == null) continue;
                    if (pots[i].gameObject.name.IndexOf("Stew", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        pots[i].gameObject.name.IndexOf("Sundae", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (targetStewPot == null) targetStewPot = pots[i];
                    }
                    else
                    {
                        if (targetPot == null) targetPot = pots[i];
                    }
                }
            }

            if (targetBurgerStation == null)
            {
                targetBurgerStation = FindAnyObjectByType<BurgerAssemblyStation2D>();
            }

            if (recipePanelContent != null)
            {
                var paper = recipePanelContent.transform.Find("Notebook_Paper");
                if (paper != null)
                {
                    if (menemenHeaderText == null)
                    {
                        var h0 = paper.Find("Col_0/Header");
                        if (h0 != null) menemenHeaderText = h0.GetComponent<Text>();
                    }
                    if (burgerHeaderText == null)
                    {
                        var h1 = paper.Find("Col_1/Header");
                        if (h1 != null) burgerHeaderText = h1.GetComponent<Text>();
                    }
                    if (stewHeaderText == null)
                    {
                        var h2 = paper.Find("Col_2/Header");
                        if (h2 != null) stewHeaderText = h2.GetComponent<Text>();
                    }
                }
            }
        }

        private void SubscribeStations()
        {
            if (targetPot != null)
            {
                targetPot.OnIngredientAdded -= HandleAnyStationChanged;
                targetPot.OnPotReset -= RefreshDisplay;
                targetPot.OnIngredientAdded += HandleAnyStationChanged;
                targetPot.OnPotReset += RefreshDisplay;
            }

            if (targetStewPot != null && targetStewPot != targetPot)
            {
                targetStewPot.OnIngredientAdded -= HandleAnyStationChanged;
                targetStewPot.OnPotReset -= RefreshDisplay;
                targetStewPot.OnIngredientAdded += HandleAnyStationChanged;
                targetStewPot.OnPotReset += RefreshDisplay;
            }

            if (targetBurgerStation != null)
            {
                targetBurgerStation.OnIngredientAdded -= HandleAnyStationChanged;
                targetBurgerStation.OnStationReset -= RefreshDisplay;
                targetBurgerStation.OnIngredientAdded += HandleAnyStationChanged;
                targetBurgerStation.OnStationReset += RefreshDisplay;
            }
        }

        private void OnDestroy()
        {
            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnDishUnlocked -= HandleDishUnlocked;
            }

            if (targetPot != null)
            {
                targetPot.OnIngredientAdded -= HandleAnyStationChanged;
                targetPot.OnPotReset -= RefreshDisplay;
            }

            if (targetStewPot != null)
            {
                targetStewPot.OnIngredientAdded -= HandleAnyStationChanged;
                targetStewPot.OnPotReset -= RefreshDisplay;
            }

            if (targetBurgerStation != null)
            {
                targetBurgerStation.OnIngredientAdded -= HandleAnyStationChanged;
                targetBurgerStation.OnStationReset -= RefreshDisplay;
            }
        }

        public void TogglePanel()
        {
            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayButtonClick();
            }

            isOpen = !isOpen;
            if (recipePanelContent != null)
            {
                recipePanelContent.SetActive(isOpen);
            }
            UpdateToggleButtonLabel();
        }

        private void UpdateToggleButtonLabel()
        {
            if (toggleButtonText != null)
            {
                toggleButtonText.text = LocalizationManager2D.Get(isOpen ? "hud.recipe_open" : "hud.recipe_closed");
            }
        }

        private void HandleAnyStationChanged(IngredientType type)
        {
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            UpdateOrderDemandHeaders();

            bool sweetPlanet = Managers.GameManager2D.IsSweetPlanetActive;
            var midRecipe = sweetPlanet ? souffleRecipe : menemenRecipe;
            var leftRecipe = sweetPlanet ? waffleRecipe : burgerRecipe;
            var rightRecipe = sweetPlanet ? sundaeRecipe : stewRecipe;

            RefreshColumn(menemenRows, midRecipe, itemType => targetPot != null && targetPot.HasAdded(itemType));
            RefreshColumn(burgerRows, leftRecipe, itemType => targetBurgerStation != null && targetBurgerStation.HasAdded(itemType));

            var stewSource = targetStewPot != null ? targetStewPot : targetPot;
            RefreshColumn(stewRows, rightRecipe, itemType => stewSource != null && stewSource.HasAdded(itemType));
        }

        private void UpdateOrderDemandHeaders()
        {
            if (cachedCustomers == null || cachedCustomers.Length == 0)
            {
                cachedCustomers = FindObjectsByType<Customer2D>(FindObjectsInactive.Include);
            }

            bool sweetPlanet = Managers.GameManager2D.IsSweetPlanetActive;
            IngredientType leftDish = sweetPlanet ? IngredientType.CosmicWaffle : IngredientType.SpaceBurger;
            IngredientType midDish = sweetPlanet ? IngredientType.GalacticSouffle : IngredientType.SpaceMenemen;
            IngredientType rightDish = sweetPlanet ? IngredientType.StarSundae : IngredientType.CosmicStew;

            int midOrders = 0;
            int leftOrders = 0;
            int rightOrders = 0;

            if (cachedCustomers != null)
            {
                for (int i = 0; i < cachedCustomers.Length; i++)
                {
                    var c = cachedCustomers[i];
                    if (c != null && c.gameObject.activeInHierarchy && c.IsWaitingForFood)
                    {
                        if (c.DesiredDish == midDish) midOrders++;
                        else if (c.DesiredDish == leftDish) leftOrders++;
                        else if (c.DesiredDish == rightDish) rightOrders++;
                    }
                }
            }

            ApplyHeaderLabel(menemenHeaderText, midDish, LocalizationManager2D.GetDishShortName(midDish), midOrders);
            ApplyHeaderLabel(burgerHeaderText, leftDish, LocalizationManager2D.GetDishShortName(leftDish), leftOrders);
            ApplyHeaderLabel(stewHeaderText, rightDish, LocalizationManager2D.GetDishShortName(rightDish), rightOrders);
        }

        private void ApplyHeaderLabel(Text headerText, IngredientType dishType, string baseTitle, int orderCount)
        {
            if (headerText == null) return;

            bool isUnlocked = Managers.GameManager2D.Instance == null || Managers.GameManager2D.Instance.IsDishUnlocked(dishType);
            if (!isUnlocked)
            {
                int cost = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.GetDishUnlockCost(dishType) : 600;
                headerText.text = $"{baseTitle} [🔒{cost}]";
                headerText.color = new Color(0.45f, 0.35f, 0.55f, 0.95f);
                headerText.SetAllDirty();
                return;
            }

            if (orderCount > 0)
            {
                headerText.text = $"{baseTitle} [{orderCount}x]";
                headerText.color = headerActiveOrderColor;
            }
            else
            {
                headerText.text = $"{baseTitle} (0)";
                headerText.color = headerIdleColor;
            }
            headerText.SetAllDirty();
        }

        private void RefreshColumn(ChecklistRowUI[] columnRows, List<RecipeIngredientItem> items, Func<IngredientType, bool> isAddedCheck)
        {
            if (columnRows == null || columnRows.Length == 0) return;

            for (int i = 0; i < columnRows.Length; i++)
            {
                var row = columnRows[i];
                if (i < items.Count)
                {
                    var item = items[i];
                    if (row.rowObject != null) row.rowObject.SetActive(true);

                    bool isAdded = isAddedCheck != null && isAddedCheck(item.type);

                    if (row.checkmarkIcon != null)
                    {
                        row.checkmarkIcon.color = isAdded ? completedIconColor : pendingIconColor;
                    }

                    if (row.labelText != null)
                    {
                        row.labelText.text = LocalizationManager2D.GetIngredientName(item.type);
                        row.labelText.color = isAdded ? completedTextColor : pendingTextColor;
                        row.labelText.SetVerticesDirty();
                        row.labelText.SetLayoutDirty();
                    }
                }
                else
                {
                    if (row.rowObject != null) row.rowObject.SetActive(false);
                }
            }
        }
    }
}

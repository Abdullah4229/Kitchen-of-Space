using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Multi-ingredient and multi-recipe cosmic cooking pot station.
    /// Can cook traditional Space Menemen, Cosmic Burger, or Galactic Stew based on
    /// the combination of ingredients placed inside.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class CookingPotStation2D : MonoBehaviour
    {
        public enum PotState
        {
            WaitingForIngredients = 0,
            Cooking = 1,
            Completed = 2
        }

        [Serializable]
        public class PotRecipe
        {
            public string recipeName = "Space Menemen";
            public IngredientType dishType = IngredientType.SpaceMenemen;
            public GameObject dishPrefab;
            public Sprite outputDishSprite;
            public float cookingDuration = 3.0f;
            public List<IngredientType> ingredients = new List<IngredientType>();
        }

        [Header("Recipes Configuration")]
        [SerializeField] private List<PotRecipe> recipes = new List<PotRecipe>();

        [Header("Legacy Fallback (If recipes empty)")]
        [SerializeField] private List<IngredientType> defaultRequiredIngredients = new List<IngredientType>
        {
            IngredientType.SlicedTomato,
            IngredientType.ChoppedPepper,
            IngredientType.ChoppedOnion,
            IngredientType.Egg
        };
        [SerializeField] private IngredientType defaultDishType = IngredientType.SpaceMenemen;
        [SerializeField] private GameObject defaultDishPrefab;
        [SerializeField] private Sprite defaultDishSprite;
        [SerializeField] private float defaultCookingDuration = 3.0f;

        [Header("Visual Feedback & Indicators")]
        [SerializeField] private Transform dishSpawnPoint;
        [SerializeField] private StationProgressBar2D progressBar;
        [SerializeField] private SquashAndStretch2D squashFeedback;
        [SerializeField] private SpriteRenderer[] ingredientSlotIcons;

        [Header("Cooking Animation")]
        [SerializeField] private float cookingBoilIntensity = 0.05f;

        [Header("Dish Unlock Settings (Package 4.2)")]
        [SerializeField] private GameObject stationLockSignRoot;
        [SerializeField] private SpriteRenderer stationLockSignBg;
        [SerializeField] private TMPro.TextMeshPro stationLockSignText;

        private PotState currentState = PotState.WaitingForIngredients;
        private readonly List<IngredientType> addedIngredients = new List<IngredientType>();
        private readonly List<GameObject> absorbedObjects = new List<GameObject>();
        private PotRecipe activeCookingRecipe;
        private GameObject currentCompletedDish;
        private float cookTimer;
        private float completedTimer;
        private float sizzleParticleTimer;
        private float lastRejectPopupTime = -999f;
        private Vector3 initialPosition;
        private bool hasInitializedPosition;
        private ParticleSystem steamParticles;
        private SpriteRenderer stationRenderer;

        public PotState State => currentState;
        public int IngredientsCount => addedIngredients.Count;
        public IReadOnlyList<PotRecipe> Recipes => recipes;
        public PotRecipe ActiveCookingRecipe => activeCookingRecipe;

        public IngredientType PrimaryDishType
        {
            get
            {
                bool isSecondPot = gameObject.name.IndexOf("Stew", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   gameObject.name.IndexOf("Sundae", StringComparison.OrdinalIgnoreCase) >= 0;

                if (Managers.GameManager2D.IsSweetPlanetActive)
                {
                    return isSecondPot ? IngredientType.StarSundae : IngredientType.GalacticSouffle;
                }

                if (isSecondPot)
                {
                    return IngredientType.CosmicStew;
                }
                if (recipes != null && recipes.Count == 1)
                {
                    return recipes[0].dishType;
                }
                return IngredientType.SpaceMenemen;
            }
        }

        public bool IsStationUnlocked => Managers.GameManager2D.Instance == null || Managers.GameManager2D.Instance.IsDishUnlocked(PrimaryDishType);
        public int UnlockCost => Managers.GameManager2D.Instance != null
            ? Managers.GameManager2D.Instance.GetDishUnlockCost(PrimaryDishType)
            : (PrimaryDishType == IngredientType.CosmicStew ? 600 : 200);

        public event Action<IngredientType> OnIngredientAdded;
        public event Action OnPotReset;
        public event Action<PotRecipe> OnCookingStarted;
        public event Action<PotRecipe> OnCookingCompleted;
        public static event Action<CookingPotStation2D, PotRecipe> OnAnyCookingCompleted;

        public bool HasAdded(IngredientType type)
        {
            return addedIngredients.Contains(type);
        }

        private void Awake()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;
            stationRenderer = GetComponent<SpriteRenderer>();
            if (dishSpawnPoint == null)
            {
                dishSpawnPoint = transform;
            }

            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            EnsureDefaultRecipes();
            EnsureSteamParticles();
            EnsureStationLockSign();
            UpdateSlotIcons();
            OnPotReset?.Invoke();
        }

        private void EnsureDefaultRecipes()
        {
            if (Managers.GameManager2D.IsSweetPlanetActive)
            {
                ConfigureForSweetPlanet();
                return;
            }

            if (recipes == null || recipes.Count == 0)
            {
                recipes = new List<PotRecipe>
                {
                    // 1. Space Menemen (4 ingredients)
                    new PotRecipe
                    {
                        recipeName = "Space Menemen",
                        dishType = IngredientType.SpaceMenemen,
                        dishPrefab = defaultDishPrefab,
                        outputDishSprite = defaultDishSprite,
                        cookingDuration = 3.0f,
                        ingredients = new List<IngredientType>
                        {
                            IngredientType.SlicedTomato,
                            IngredientType.ChoppedPepper,
                            IngredientType.ChoppedOnion,
                            IngredientType.Egg
                        }
                    },
                    // 2. Galactic Stew (5 ingredients including ChoppedPepper)
                    new PotRecipe
                    {
                        recipeName = "Galactic Stew",
                        dishType = IngredientType.CosmicStew,
                        cookingDuration = 3.5f,
                        ingredients = new List<IngredientType>
                        {
                            IngredientType.BurgerPatty,
                            IngredientType.ChoppedPotato,
                            IngredientType.ChoppedOnion,
                            IngredientType.ChoppedPepper,
                            IngredientType.SlicedTomato
                        }
                    }
                };
            }
        }

        public void ConfigureForSweetPlanet()
        {
            bool isSundaePot = PrimaryDishType == IngredientType.StarSundae;
            if (isSundaePot)
            {
                defaultDishType = IngredientType.StarSundae;
                defaultDishSprite = UI.SweetPlanetSprites2D.GetOrCreateSprite(IngredientType.StarSundae);
                defaultCookingDuration = 3.2f;
                recipes = new List<PotRecipe>
                {
                    new PotRecipe
                    {
                        recipeName = "Star Sundae",
                        dishType = IngredientType.StarSundae,
                        outputDishSprite = defaultDishSprite,
                        cookingDuration = 3.2f,
                        ingredients = new List<IngredientType>
                        {
                            IngredientType.SlicedStrawberry,
                            IngredientType.SlicedBanana,
                            IngredientType.CrushedCocoa,
                            IngredientType.StarCream
                        }
                    }
                };
            }
            else
            {
                defaultDishType = IngredientType.GalacticSouffle;
                defaultDishSprite = UI.SweetPlanetSprites2D.GetOrCreateSprite(IngredientType.GalacticSouffle);
                defaultCookingDuration = 2.8f;
                recipes = new List<PotRecipe>
                {
                    new PotRecipe
                    {
                        recipeName = "Galactic Souffle",
                        dishType = IngredientType.GalacticSouffle,
                        outputDishSprite = defaultDishSprite,
                        cookingDuration = 2.8f,
                        ingredients = new List<IngredientType>
                        {
                            IngredientType.WaffleBatter,
                            IngredientType.CrushedCocoa,
                            IngredientType.SlicedBanana,
                            IngredientType.StarCream
                        }
                    }
                };
            }
        }

        private void EnsureSteamParticles()
        {
            Transform existing = transform.Find("PotSteamParticles");
            if (existing != null)
            {
                steamParticles = existing.GetComponent<ParticleSystem>();
                if (steamParticles != null)
                {
                    steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    return;
                }
            }

            GameObject go = new GameObject("PotSteamParticles");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            steamParticles = go.AddComponent<ParticleSystem>();
            steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = steamParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.96f, 0.88f, 0.45f),
                new Color(0.85f, 0.75f, 1f, 0.3f)
            );
            main.gravityModifier = -0.15f;
            main.maxParticles = 20;

            var emission = steamParticles.emission;
            emission.enabled = true;
            emission.rateOverTime = 10f;

            var shape = steamParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    renderer.sharedMaterial = new Material(shader);
                }
                renderer.sortingOrder = 25;
            }
        }

        private void Start()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;

            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnCreditsChanged += HandleCreditsChanged;
                Managers.GameManager2D.Instance.OnDishUnlocked += HandleDishUnlocked;
            }
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;

            ApplyStationLockVisuals();
        }

        private void OnDestroy()
        {
            if (Managers.GameManager2D.Instance != null)
            {
                Managers.GameManager2D.Instance.OnCreditsChanged -= HandleCreditsChanged;
                Managers.GameManager2D.Instance.OnDishUnlocked -= HandleDishUnlocked;
            }
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleCreditsChanged(int totalCredits, int delta)
        {
            if (!IsStationUnlocked)
            {
                RefreshStationLockSign(totalCredits);
            }
        }

        private void HandleDishUnlocked(IngredientType dish)
        {
            ApplyStationLockVisuals();
            UpdateSlotIcons();
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            if (!IsStationUnlocked)
            {
                int cr = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.TotalCredits : 0;
                RefreshStationLockSign(cr);
            }
        }

        private void EnsureStationLockSign()
        {
            if (stationLockSignRoot == null)
            {
                Transform existing = transform.Find("StationLockSign");
                if (existing != null)
                {
                    stationLockSignRoot = existing.gameObject;
                    var bgTr = existing.Find("SignBg");
                    if (bgTr != null)
                    {
                        stationLockSignBg = bgTr.GetComponent<SpriteRenderer>();
                        bgTr.localScale = new Vector3(1.4f, 0.78f, 1f);
                    }
                    var txtTr = existing.Find("SignText");
                    if (txtTr != null) stationLockSignText = txtTr.GetComponent<TMPro.TextMeshPro>();
                }
                else
                {
                    stationLockSignRoot = new GameObject("StationLockSign");
                    stationLockSignRoot.transform.SetParent(transform, false);
                    stationLockSignRoot.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    stationLockSignRoot.transform.localScale = Vector3.one;

                    GameObject bgGo = new GameObject("SignBg");
                    bgGo.transform.SetParent(stationLockSignRoot.transform, false);
                    bgGo.transform.localScale = new Vector3(1.4f, 0.78f, 1f);
                    stationLockSignBg = bgGo.AddComponent<SpriteRenderer>();
                    stationLockSignBg.sprite = CreateLockPillSprite();
                    stationLockSignBg.sortingOrder = 26;

                    GameObject txtGo = new GameObject("SignText");
                    txtGo.transform.SetParent(stationLockSignRoot.transform, false);
                    stationLockSignText = txtGo.AddComponent<TMPro.TextMeshPro>();
                    stationLockSignText.fontSize = 1.70f;
                    stationLockSignText.fontStyle = TMPro.FontStyles.Bold;
                    stationLockSignText.alignment = TMPro.TextAlignmentOptions.Center;
                    stationLockSignText.sortingOrder = 27;
                    stationLockSignText.rectTransform.sizeDelta = new Vector2(2.1f, 0.85f);
                }
            }

            if (stationLockSignRoot != null)
            {
                Transform coinTr = stationLockSignRoot.transform.Find("CoinIcon");
                SpriteRenderer sr;
                if (coinTr != null)
                {
                    sr = coinTr.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject coinGo = new GameObject("CoinIcon");
                    coinGo.transform.SetParent(stationLockSignRoot.transform, false);
                    coinTr = coinGo.transform;
                    sr = coinGo.AddComponent<SpriteRenderer>();
                }
                coinTr.localPosition = new Vector3(0.60f, -0.18f, 0f);
                coinTr.localScale = new Vector3(0.38f, 0.38f, 1f);
                sr.sprite = UI.FloatingText2D.GetOrCreateStarGoldCoinSprite();
                sr.sortingOrder = 28;
            }
        }

        private static Sprite cachedLockPill;
        private static Sprite CreateLockPillSprite()
        {
            if (cachedLockPill != null) return cachedLockPill;
            int w = 64, h = 28;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = h * 0.45f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, r, w - r);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, h * 0.5f));
                    float a = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            cachedLockPill = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return cachedLockPill;
        }

        private void ApplyStationLockVisuals()
        {
            bool unlocked = IsStationUnlocked;
            if (stationRenderer == null) stationRenderer = GetComponent<SpriteRenderer>();
            if (stationRenderer != null)
            {
                stationRenderer.color = unlocked
                    ? Color.white
                    : new Color(0.52f, 0.48f, 0.65f, 0.72f);
            }

            EnsureStationLockSign();
            if (stationLockSignRoot != null)
            {
                stationLockSignRoot.SetActive(!unlocked);
            }

            if (!unlocked)
            {
                int cr = Managers.GameManager2D.Instance != null ? Managers.GameManager2D.Instance.TotalCredits : 0;
                RefreshStationLockSign(cr);
            }

            UpdateSlotIcons();
        }

        private void RefreshStationLockSign(int currentCredits)
        {
            if (stationLockSignRoot == null) return;

            int cost = UnlockCost;
            bool canAfford = currentCredits >= cost;
            string dishShort = LocalizationManager2D.GetDishShortName(PrimaryDishType);

            if (stationLockSignBg != null)
            {
                stationLockSignBg.color = canAfford
                    ? new Color(0.16f, 0.48f, 0.28f, 0.96f)
                    : new Color(0.18f, 0.14f, 0.28f, 0.94f);
            }

            if (stationLockSignText != null)
            {
                stationLockSignText.text = canAfford
                    ? LocalizationManager2D.Format("sign.dish_buy", dishShort, cost)
                    : LocalizationManager2D.Format("sign.dish_locked", dishShort, cost);
                stationLockSignText.color = canAfford
                    ? new Color(0.65f, 1f, 0.78f, 1f)
                    : new Color(0.95f, 0.88f, 0.72f, 0.96f);
            }
        }

        public bool TryUnlockStation()
        {
            if (IsStationUnlocked) return false;
            if (Managers.GameManager2D.Instance == null) return false;

            int cost = UnlockCost;
            if (!Managers.GameManager2D.Instance.TryUnlockDish(PrimaryDishType))
            {
                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotReject();
                }

                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 0.65f, 0f),
                    LocalizationManager2D.Format("fx.need_cr", cost),
                    new Color(1f, 0.42f, 0.42f, 1f),
                    2.2f
                );
                return false;
            }

            ApplyStationLockVisuals();

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.1f);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCookComplete();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayCookCompleteBurst(transform.position);
            }

            string dishName = LocalizationManager2D.GetDishShortName(PrimaryDishType);
            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 0.75f, 0f),
                LocalizationManager2D.Format("fx.dish_unlocked", dishName),
                new Color(0.38f, 1f, 0.62f, 1f),
                3.0f
            );

            return true;
        }

        private Vector3 GetSpawnPosition()
        {
            return dishSpawnPoint != null ? dishSpawnPoint.position : transform.position;
        }

        private void Update()
        {
            if (!IsStationUnlocked)
            {
                if (stationLockSignRoot != null && Managers.GameManager2D.Instance != null)
                {
                    if (Managers.GameManager2D.Instance.TotalCredits >= UnlockCost)
                    {
                        float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
                        stationLockSignRoot.transform.localScale = new Vector3(pulse, pulse, 1f);
                    }
                    else
                    {
                        stationLockSignRoot.transform.localScale = Vector3.one;
                    }
                }
                return;
            }

            switch (currentState)
            {
                case PotState.Cooking:
                    UpdateCooking();
                    break;

                case PotState.Completed:
                    MonitorCompletedDishPickup();
                    break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleIngredientTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleIngredientTrigger(other);
        }

        private void HandleIngredientTrigger(Collider2D other)
        {
            if (!IsStationUnlocked)
            {
                if (other.TryGetComponent<IngredientItem2D>(out var lockedIng) &&
                    lockedIng.Draggable != null && !lockedIng.Draggable.IsBeingDragged && lockedIng.Draggable.CanDockIntoStation)
                {
                    lockedIng.Draggable.ConsumeStationDock();
                    if (lockedIng.Rigidbody != null)
                    {
                        Vector2 rejectDir = (lockedIng.transform.position - transform.position).normalized;
                        if (rejectDir.sqrMagnitude < 0.01f) rejectDir = Vector2.up;
                        lockedIng.Rigidbody.linearVelocity = rejectDir * 2.4f;
                    }
                    if (Time.time - lastRejectPopupTime >= 0.9f)
                    {
                        lastRejectPopupTime = Time.time;
                        UI.FloatingText2D.Spawn(
                            transform.position + new Vector3(0f, 0.7f, 0f),
                            LocalizationManager2D.Format("fx.need_cr", UnlockCost),
                            new Color(1f, 0.45f, 0.45f, 1f),
                            2.0f
                        );
                    }
                }
                return;
            }

            if (currentState == PotState.Cooking) return;

            if (other.TryGetComponent<IngredientItem2D>(out var ingredient))
            {
                // Only process when the player explicitly released the item near this station
                if (ingredient.Draggable == null || (!ingredient.Draggable.IsBeingDragged && ingredient.Draggable.CanDockIntoStation))
                {
                    if (currentState == PotState.Completed)
                    {
                        ResetPot();
                    }

                    if (currentState == PotState.WaitingForIngredients)
                    {
                        TryAbsorbIngredient(ingredient);
                    }
                }
            }
        }

        private bool CanFormRecipe(List<IngredientType> current, List<IngredientType> target)
        {
            var targetCopy = new List<IngredientType>(target);
            for (int i = 0; i < current.Count; i++)
            {
                if (!targetCopy.Remove(current[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private PotRecipe GetExactCompletedRecipe(List<IngredientType> current)
        {
            for (int r = 0; r < recipes.Count; r++)
            {
                var recipe = recipes[r];
                if (recipe.ingredients.Count == current.Count && CanFormRecipe(current, recipe.ingredients))
                {
                    return recipe;
                }
            }
            return null;
        }

        private void TryAbsorbIngredient(IngredientItem2D ingredient)
        {
            IngredientType type = ingredient.Type;

            var testList = new List<IngredientType>(addedIngredients);
            testList.Add(type);

            PotRecipe candidateRecipe = null;
            bool canFormAnyRecipe = false;

            for (int r = 0; r < recipes.Count; r++)
            {
                var recipe = recipes[r];
                if (CanFormRecipe(testList, recipe.ingredients))
                {
                    canFormAnyRecipe = true;
                    candidateRecipe = recipe;
                    break;
                }
            }

            if (canFormAnyRecipe)
            {
                if (ingredient.Draggable != null)
                {
                    ingredient.Draggable.ConsumeStationDock();
                }

                addedIngredients.Add(type);
                if (Managers.ObjectPoolManager2D.Instance != null)
                {
                    Managers.ObjectPoolManager2D.Instance.Despawn(ingredient);
                }
                else
                {
                    absorbedObjects.Add(ingredient.gameObject);
                    ingredient.gameObject.SetActive(false);
                }

                if (squashFeedback != null)
                {
                    squashFeedback.TriggerSquash(0.6f);
                }

                UpdateSlotIcons();
                OnIngredientAdded?.Invoke(type);

                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotDrop();
                }

                if (Managers.VFXManager2D.Instance != null)
                {
                    Managers.VFXManager2D.Instance.PlayPotSplash(GetSpawnPosition());
                }

                PotRecipe completedRecipe = GetExactCompletedRecipe(addedIngredients);
                if (completedRecipe != null)
                {
                    activeCookingRecipe = completedRecipe;
                    string dishName = LocalizationManager2D.GetDishShortName(completedRecipe.dishType);
                    UI.FloatingText2D.Spawn(
                        transform.position + new Vector3(0f, 0.7f, 0f),
                        LocalizationManager2D.Format("fx.cooking", dishName),
                        new Color(0.45f, 0.95f, 0.6f, 1f),
                        2.5f
                    );
                    StartCooking(completedRecipe);
                }
                else
                {
                    string candidateName = candidateRecipe != null
                        ? LocalizationManager2D.GetDishShortName(candidateRecipe.dishType)
                        : LocalizationManager2D.Get("dish.recipe");
                    int neededCount = candidateRecipe != null ? candidateRecipe.ingredients.Count : 4;
                    UI.FloatingText2D.Spawn(
                        transform.position + new Vector3(0f, 0.7f, 0f),
                        LocalizationManager2D.Format("fx.progress", addedIngredients.Count, neededCount, candidateName),
                        new Color(0.55f, 0.95f, 1f, 1f),
                        2.5f
                    );
                }
            }
            else
            {
                if (ingredient.Draggable != null)
                {
                    ingredient.Draggable.ConsumeStationDock();
                }

                if (Managers.SoundManager2D.Instance != null)
                {
                    Managers.SoundManager2D.Instance.PlayPotReject();
                }

                // Gently bounce unneeded or wrong ingredient away so it leaves the trigger immediately
                if (ingredient.Rigidbody != null)
                {
                    Vector2 rejectDir = (ingredient.transform.position - transform.position).normalized;
                    if (rejectDir.sqrMagnitude < 0.01f) rejectDir = Vector2.up;
                    ingredient.Rigidbody.linearVelocity = rejectDir * 2.4f;
                }

                if (Time.time - lastRejectPopupTime >= 0.9f)
                {
                    lastRejectPopupTime = Time.time;
                    UI.FloatingText2D.Spawn(
                        transform.position + new Vector3(0f, 0.7f, 0f),
                        LocalizationManager2D.Get("fx.wrong_ingredient"),
                        new Color(1f, 0.45f, 0.45f, 1f),
                        2.0f
                    );
                }
            }
        }

        private void StartCooking(PotRecipe recipe)
        {
            currentState = PotState.Cooking;
            activeCookingRecipe = recipe;
            cookTimer = 0f;
            sizzleParticleTimer = 0f;

            if (steamParticles != null)
            {
                steamParticles.Play();
            }

            if (progressBar != null)
            {
                progressBar.Show();
                progressBar.SetProgress(0f);
            }

            OnCookingStarted?.Invoke(recipe);
        }

        private void UpdateCooking()
        {
            cookTimer += Time.deltaTime;
            float baseDuration = activeCookingRecipe != null ? activeCookingRecipe.cookingDuration : defaultCookingDuration;
            float duration = baseDuration * Managers.ChefExperienceManager2D.ActiveCookingDurationMultiplier;
            float progress = cookTimer / Mathf.Max(0.1f, duration);

            if (progressBar != null)
            {
                progressBar.SetProgress(progress);
            }

            sizzleParticleTimer += Time.deltaTime;
            if (sizzleParticleTimer >= 0.42f)
            {
                sizzleParticleTimer = 0f;
                if (Managers.VFXManager2D.Instance != null)
                {
                    Managers.VFXManager2D.Instance.PlayCookingSizzleTick(GetSpawnPosition());
                }
            }

            // Boiling wobble effect
            if (!hasInitializedPosition)
            {
                initialPosition = transform.position;
                hasInitializedPosition = true;
            }
            float boilX = Mathf.Sin(Time.time * 30f) * cookingBoilIntensity;
            float boilY = Mathf.Abs(Mathf.Cos(Time.time * 25f)) * (cookingBoilIntensity * 0.75f);
            transform.position = initialPosition + new Vector3(boilX, boilY, 0f);

            if (cookTimer >= duration)
            {
                FinishCooking();
            }
        }

        private void FinishCooking()
        {
            currentState = PotState.Completed;
            completedTimer = 0f;
            if (steamParticles != null)
            {
                steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }

            var finishedRecipe = activeCookingRecipe;
            addedIngredients.Clear();
            UpdateSlotIcons();

            // Spawn or transform the finished dish
            SpawnFinishedDish(finishedRecipe);

            if (progressBar != null)
            {
                progressBar.SetCompletedState();
            }

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.0f);
            }

            Vector3 fxPos = GetSpawnPosition();
            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayCookComplete();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayCookCompleteBurst(fxPos);
            }

            if (Managers.RoomNavigationManager2D.Instance != null)
            {
                Managers.RoomNavigationManager2D.Instance.TriggerCameraShake(0.10f, 0.18f);
            }

            string dishName = finishedRecipe != null
                ? LocalizationManager2D.GetDishShortName(finishedRecipe.dishType)
                : LocalizationManager2D.Get("dish.generic");
            UI.FloatingText2D.Spawn(
                fxPos + new Vector3(0f, 0.75f, 0f),
                LocalizationManager2D.Format("fx.dish_ready", dishName),
                new Color(1f, 0.88f, 0.3f, 1f),
                3.0f
            );

            OnCookingCompleted?.Invoke(finishedRecipe);
            OnAnyCookingCompleted?.Invoke(this, finishedRecipe);
        }

        private void SpawnFinishedDish(PotRecipe recipe)
        {
            Vector3 spawnPos = GetSpawnPosition();
            currentCompletedDish = null;

            IngredientType targetType = recipe != null ? recipe.dishType : defaultDishType;
            GameObject targetPrefab = recipe != null && recipe.dishPrefab != null ? recipe.dishPrefab : defaultDishPrefab;
            Sprite targetSprite = recipe != null && recipe.outputDishSprite != null ? recipe.outputDishSprite : defaultDishSprite;

            if (Managers.ObjectPoolManager2D.Instance != null)
            {
                var spawned = Managers.ObjectPoolManager2D.Instance.Spawn(targetType, spawnPos, Quaternion.identity);
                if (spawned != null)
                {
                    currentCompletedDish = spawned.gameObject;
                }
            }
            
            if (currentCompletedDish == null && targetPrefab != null)
            {
                currentCompletedDish = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
            }

            if (currentCompletedDish != null && currentCompletedDish.TryGetComponent<Rigidbody2D>(out var rbDish))
            {
                rbDish.linearVelocity = new Vector2(0f, 1.2f); // Gentle pop upward
            }
        }

        private void MonitorCompletedDishPickup()
        {
            completedTimer += Time.deltaTime;
            if (completedTimer >= 0.45f || currentCompletedDish == null || !currentCompletedDish.activeInHierarchy)
            {
                ResetPot();
                return;
            }

            if (currentCompletedDish.TryGetComponent<Interaction.DraggableItem2D>(out var draggable))
            {
                Vector3 spawnPos = GetSpawnPosition();
                if (draggable.IsBeingDragged || 
                    Vector2.Distance(currentCompletedDish.transform.position, spawnPos) > 0.4f)
                {
                    ResetPot();
                }
            }
        }

        public void ResetPot()
        {
            currentState = PotState.WaitingForIngredients;
            activeCookingRecipe = null;
            currentCompletedDish = null;
            cookTimer = 0f;
            completedTimer = 0f;
            sizzleParticleTimer = 0f;
            if (steamParticles != null)
            {
                steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }
            addedIngredients.Clear();
            absorbedObjects.Clear();

            if (progressBar != null)
            {
                progressBar.Hide();
            }

            UpdateSlotIcons();
            OnPotReset?.Invoke();
        }

        private int GetActiveRecipeSlotCount()
        {
            if (activeCookingRecipe != null && activeCookingRecipe.ingredients != null && activeCookingRecipe.ingredients.Count > 0)
            {
                return activeCookingRecipe.ingredients.Count;
            }

            if (recipes != null && recipes.Count > 0)
            {
                int maxCount = 0;
                for (int r = 0; r < recipes.Count; r++)
                {
                    if (recipes[r] != null && recipes[r].ingredients != null)
                    {
                        if (recipes[r].ingredients.Count > maxCount)
                        {
                            maxCount = recipes[r].ingredients.Count;
                        }
                    }
                }
                if (maxCount > 0) return maxCount;
            }

            return defaultRequiredIngredients != null && defaultRequiredIngredients.Count > 0
                ? defaultRequiredIngredients.Count
                : 4;
        }

        private void UpdateSlotIcons()
        {
            if (ingredientSlotIcons == null || ingredientSlotIcons.Length == 0) return;

            bool unlocked = IsStationUnlocked;
            int requiredSlots = GetActiveRecipeSlotCount();
            for (int i = 0; i < ingredientSlotIcons.Length; i++)
            {
                if (ingredientSlotIcons[i] == null) continue;
                bool showSlot = unlocked && i < requiredSlots;
                ingredientSlotIcons[i].gameObject.SetActive(showSlot);
                if (!showSlot) continue;
                bool isSlotFilled = i < addedIngredients.Count;
                ingredientSlotIcons[i].color = isSlotFilled 
                    ? new Color(0.2f, 0.95f, 0.42f, 1f) 
                    : new Color(0.32f, 0.38f, 0.45f, 0.65f);
            }
        }
    }
}
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Managers;
using SpaceKitchen.Physics;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Automatic greenhouse pneumatic launcher with smart balanced and order-driven spawning.
    /// Tracks active ingredient counts and customer order demands to prevent kitchen saturation
    /// while prioritizing ingredients the player currently needs for pending orders.
    /// </summary>
    [DisallowMultipleComponent]
    public class GreenhouseSpawner2D : MonoBehaviour
    {
        [Header("Spawn Configuration")]
        [SerializeField] private List<IngredientType> spawnableIngredients = new List<IngredientType>
        {
            IngredientType.RawTomato,
            IngredientType.RawPepper,
            IngredientType.Egg,
            IngredientType.RawOnion,
            IngredientType.BurgerBun,
            IngredientType.BurgerPatty,
            IngredientType.RawPotato
        };

        [Tooltip("Seconds between automatic ingredient launches.")]
        [SerializeField] private float spawnInterval = 3.2f;

        [Tooltip("Maximum allowed total floating ingredients before the greenhouse pauses.")]
        [SerializeField] private int maxFloatingCapacity = 7;

        [Tooltip("Maximum allowed active instances of the same ingredient type.")]
        [SerializeField] private int maxPerIngredientType = 2;

        [Tooltip("Credits deducted each time the greenhouse launches a fresh raw ingredient.")]
        [SerializeField] private int supplyCost = 2;

        [Header("Launch Physics")]
        [Tooltip("Ejection point where ingredients emerge.")]
        [SerializeField] private Transform launchMuzzle;

        [Tooltip("Direction vector in which ingredients are shot into the kitchen.")]
        [SerializeField] private Vector2 launchDirection = new Vector2(0.95f, 0.20f);

        [Tooltip("Impulse force magnitude.")]
        [SerializeField] private float launchForceMin = 1.8f;
        [SerializeField] private float launchForceMax = 3.2f;

        [Header("Visual Feedback")]
        [SerializeField] private SquashAndStretch2D pipeRecoilFeedback;

        private float timer;

        private void Awake()
        {
            if (launchMuzzle == null)
            {
                launchMuzzle = transform;
            }

            if (pipeRecoilFeedback == null)
            {
                pipeRecoilFeedback = GetComponent<SquashAndStretch2D>();
            }

            launchDirection = launchDirection.normalized;

            if (GameManager2D.IsSweetPlanetActive)
            {
                ConfigureForSweetPlanet();
            }
        }

        public void ConfigureForSweetPlanet()
        {
            spawnableIngredients = new List<IngredientType>
            {
                IngredientType.WaffleBatter,
                IngredientType.RawStrawberry,
                IngredientType.StarCream,
                IngredientType.RawBanana,
                IngredientType.RawCocoa
            };
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f ||
                (GameManager2D.Instance != null && GameManager2D.Instance.State != GamePlayState.Playing))
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer >= spawnInterval)
            {
                timer = 0f;
                TryLaunchBalancedIngredient();
            }
        }

        /// <summary>
        /// Base capacity (7) increases by +2 for each newly unlocked dish on the active planet (7 -> 9 -> 11).
        /// </summary>
        public int GetEffectiveMaxFloatingCapacity()
        {
            int unlockedCount = 1;
            if (GameManager2D.Instance != null)
            {
                var unlocked = GameManager2D.Instance.GetUnlockedDishes();
                if (unlocked != null && unlocked.Count > 0)
                {
                    unlockedCount = unlocked.Count;
                }
            }
            return maxFloatingCapacity + Mathf.Max(0, unlockedCount - 1) * 2;
        }

        /// <summary>
        /// Selects an ingredient based on active order demand and lowest room count to prevent bottlenecks.
        /// </summary>
        public bool TryLaunchBalancedIngredient()
        {
            if (ObjectPoolManager2D.Instance == null) return false;

            if (ObjectPoolManager2D.Instance.TotalActiveCount >= GetEffectiveMaxFloatingCapacity())
            {
                return false;
            }

            if (spawnableIngredients == null || spawnableIngredients.Count == 0)
            {
                return false;
            }

            // Filter spawnable ingredients to only those used by currently unlocked dishes
            bool sweetPlanet = GameManager2D.IsSweetPlanetActive;
            bool secondDishOpen = GameManager2D.Instance == null ||
                GameManager2D.Instance.IsDishUnlocked(sweetPlanet ? IngredientType.GalacticSouffle : IngredientType.SpaceMenemen);
            bool thirdDishOpen = GameManager2D.Instance == null ||
                GameManager2D.Instance.IsDishUnlocked(sweetPlanet ? IngredientType.StarSundae : IngredientType.CosmicStew);

            var unlockedSpawnables = new List<IngredientType>(spawnableIngredients.Count);
            for (int i = 0; i < spawnableIngredients.Count; i++)
            {
                var t = spawnableIngredients[i];
                if (IsIngredientUsedByUnlockedDishes(t, sweetPlanet, secondDishOpen, thirdDishOpen))
                {
                    unlockedSpawnables.Add(t);
                }
            }
            if (unlockedSpawnables.Count == 0)
            {
                unlockedSpawnables = spawnableIngredients;
            }

            // 1. Determine candidate pool (prioritize active customer order needs if any)
            List<IngredientType> candidatePool = unlockedSpawnables;
            if (ServiceOrderManager2D.Instance != null)
            {
                var needed = ServiceOrderManager2D.Instance.GetActiveNeededRawIngredients();
                if (needed != null && needed.Count > 0)
                {
                    var validNeeded = new List<IngredientType>();
                    for (int i = 0; i < needed.Count; i++)
                    {
                        if (unlockedSpawnables.Contains(needed[i]))
                        {
                            validNeeded.Add(needed[i]);
                        }
                    }
                    if (validNeeded.Count > 0)
                    {
                        candidatePool = validNeeded;
                    }
                }
            }

            int lowestCount = int.MaxValue;
            var lowestCandidates = new List<IngredientType>();

            for (int i = 0; i < candidatePool.Count; i++)
            {
                IngredientType type = candidatePool[i];
                int activeCount = ObjectPoolManager2D.Instance.GetActiveCountForType(type);

                // Also count processed forms so cutting doesn't cause over-spawning
                if (type == IngredientType.RawTomato)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.SlicedTomato);
                else if (type == IngredientType.RawPepper)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.ChoppedPepper);
                else if (type == IngredientType.RawOnion)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.ChoppedOnion);
                else if (type == IngredientType.RawPotato)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.ChoppedPotato);
                else if (type == IngredientType.RawStrawberry)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.SlicedStrawberry);
                else if (type == IngredientType.RawBanana)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.SlicedBanana);
                else if (type == IngredientType.RawCocoa)
                    activeCount += ObjectPoolManager2D.Instance.GetActiveCountForType(IngredientType.CrushedCocoa);

                // If this ingredient is below its per-type limit
                if (activeCount < maxPerIngredientType)
                {
                    if (activeCount < lowestCount)
                    {
                        lowestCount = activeCount;
                        lowestCandidates.Clear();
                        lowestCandidates.Add(type);
                    }
                    else if (activeCount == lowestCount && !lowestCandidates.Contains(type))
                    {
                        lowestCandidates.Add(type);
                    }
                }
            }

            // Fallback to unlocked spawnables if needed items are saturated
            if (lowestCandidates.Count == 0 && candidatePool != unlockedSpawnables)
            {
                for (int i = 0; i < unlockedSpawnables.Count; i++)
                {
                    IngredientType type = unlockedSpawnables[i];
                    int activeCount = ObjectPoolManager2D.Instance.GetActiveCountForType(type);
                    if (activeCount < maxPerIngredientType)
                    {
                        lowestCandidates.Add(type);
                    }
                }
            }

            if (lowestCandidates.Count > 0)
            {
                IngredientType chosenType = lowestCandidates[Random.Range(0, lowestCandidates.Count)];
                return LaunchIngredient(chosenType);
            }

            return false;
        }

        private static bool IsIngredientUsedByUnlockedDishes(IngredientType type, bool sweetPlanet, bool secondDishOpen, bool thirdDishOpen)
        {
            if (sweetPlanet)
            {
                switch (type)
                {
                    case IngredientType.RawBanana:
                    case IngredientType.SlicedBanana:
                    case IngredientType.RawCocoa:
                    case IngredientType.CrushedCocoa:
                        return secondDishOpen || thirdDishOpen; // Used by GalacticSouffle (250) and StarSundae (650)
                    default:
                        // WaffleBatter, RawStrawberry, StarCream are used by CosmicWaffle (unlocked from start)
                        return true;
                }
            }

            switch (type)
            {
                case IngredientType.Egg:
                    return secondDishOpen;
                case IngredientType.RawPotato:
                case IngredientType.ChoppedPotato:
                    return thirdDishOpen;
                case IngredientType.RawPepper:
                case IngredientType.ChoppedPepper:
                case IngredientType.RawOnion:
                case IngredientType.ChoppedOnion:
                    return secondDishOpen || thirdDishOpen;
                default:
                    // RawTomato, BurgerBun, BurgerPatty are used by Cosmic Hamburger (unlocked from start)
                    return true;
            }
        }

        /// <summary>
        /// Spawns a specific ingredient and propels it into the kitchen.
        /// </summary>
        public bool LaunchIngredient(IngredientType type)
        {
            if (ObjectPoolManager2D.Instance == null) return false;

            // Never allow greenhouse to spawn pre-processed / sliced items or finished dishes
            if (type == IngredientType.SlicedTomato) type = IngredientType.RawTomato;
            else if (type == IngredientType.ChoppedPepper) type = IngredientType.RawPepper;
            else if (type == IngredientType.ChoppedOnion) type = IngredientType.RawOnion;
            else if (type == IngredientType.ChoppedPotato) type = IngredientType.RawPotato;
            else if (type == IngredientType.SlicedStrawberry) type = IngredientType.RawStrawberry;
            else if (type == IngredientType.SlicedBanana) type = IngredientType.RawBanana;
            else if (type == IngredientType.CrushedCocoa) type = IngredientType.RawCocoa;
            else if (type == IngredientType.SpaceMenemen || type == IngredientType.SpaceBurger || type == IngredientType.CosmicStew)
                type = IngredientType.RawTomato;
            else if (type == IngredientType.CosmicWaffle || type == IngredientType.GalacticSouffle || type == IngredientType.StarSundae)
                type = IngredientType.RawStrawberry;

            Vector2 spawnPos = launchMuzzle.position;
            var item = ObjectPoolManager2D.Instance.Spawn(type, spawnPos, Quaternion.identity);

            if (item != null)
            {
                item.ResetToInitialState();
                if (item.Draggable != null)
                {
                    item.Draggable.ConsumeStationDock();
                }

                if (GameManager2D.Instance != null && supplyCost > 0)
                {
                    GameManager2D.Instance.ChargeGreenhouseSupply(supplyCost, spawnPos);
                }

                if (pipeRecoilFeedback != null)
                {
                    pipeRecoilFeedback.TriggerSquash(0.7f);
                }

                if (item.Rigidbody != null)
                {
                    float force = Random.Range(launchForceMin, launchForceMax);
                    float angleJitter = Random.Range(-15f, 15f);
                    Vector2 dir = Quaternion.Euler(0, 0, angleJitter) * launchDirection;
                    item.Rigidbody.linearVelocity = dir * force;
                    item.Rigidbody.angularVelocity = Random.Range(-180f, 180f);
                }

                if (SoundManager2D.Instance != null)
                {
                    SoundManager2D.Instance.PlayRelease();
                }

                if (VFXManager2D.Instance != null)
                {
                    VFXManager2D.Instance.PlayRecycleBurst(spawnPos);
                }

                return true;
            }

            return false;
        }
    }
}
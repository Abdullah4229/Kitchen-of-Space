using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Coordinates the two-stage delivery pipeline between Kitchen and Dining Room.
    /// Tracks dishes stored in the Service Box (ready for delivery) and dishes served to customers.
    /// Supports multiple dishes: SpaceMenemen, SpaceBurger, and CosmicStew.
    /// </summary>
    [DisallowMultipleComponent]
    public class ServiceOrderManager2D : MonoBehaviour
    {
        public static ServiceOrderManager2D Instance { get; private set; }

        [Header("State")]
        [SerializeField] private List<IngredientType> readyDishes = new List<IngredientType>();
        [SerializeField] private int servedCount;

        [Header("Dining Delivery Spawning")]
        [SerializeField] private Vector3 diningSpawnPosition = new Vector3(20f, 1.2f, 0f);

        public int ReadyCount => readyDishes.Count;
        public int ServedCount => servedCount;
        public IReadOnlyList<IngredientType> ReadyDishes => readyDishes;

        public event Action<int, int> OnCountsChanged; // (ready, served)

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            servedCount = PlayerPrefs.GetInt("SpaceKitchen_ServedCount", servedCount);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            OnCountsChanged?.Invoke(ReadyCount, servedCount);
        }

        /// <summary>
        /// Called when player drops a cooked dish into the Kitchen Service Box.
        /// </summary>
        public void AddReadyDish(IngredientType dishType = IngredientType.SpaceMenemen)
        {
            readyDishes.Add(dishType);
            OnCountsChanged?.Invoke(ReadyCount, servedCount);
        }

        /// <summary>
        /// Checks if a specific dish type is waiting in the Service Box.
        /// </summary>
        public bool HasReadyDish(IngredientType dishType)
        {
            return readyDishes.Contains(dishType);
        }

        /// <summary>
        /// Returns the first ready dish type, or None if empty.
        /// </summary>
        public IngredientType GetFirstReadyDishType()
        {
            return readyDishes.Count > 0 ? readyDishes[0] : IngredientType.None;
        }

        /// <summary>
        /// Atomically claims a ready dish for the Robot Waiter BEFORE it starts walking to a table.
        /// Prevents duplicate delivery / race condition with the player:
        /// - If the player is currently dragging the only available physical dish in the dining room, returns false.
        /// - Otherwise immediately despawns the physical dish in the dining room and removes it from readyDishes.
        /// </summary>
        public bool TryClaimDishForWaiter(IngredientType dishType)
        {
            if (!readyDishes.Contains(dishType))
            {
                return false;
            }

            if (ObjectPoolManager2D.Instance != null)
            {
                var existing = FindObjectsByType<IngredientItem2D>(FindObjectsInactive.Exclude);
                int totalPhysicalOfType = 0;
                IngredientItem2D freePhysicalDish = null;

                for (int i = 0; i < existing.Length; i++)
                {
                    var item = existing[i];
                    if (item != null && item.transform.position.x > 12f && item.Type == dishType)
                    {
                        totalPhysicalOfType++;
                        bool isDragged = item.Draggable != null && item.Draggable.IsBeingDragged;
                        if (!isDragged && freePhysicalDish == null)
                        {
                            freePhysicalDish = item;
                        }
                    }
                }

                // If physical dishes of this type are spawned in the dining room,
                // we must be able to claim an undragged one (never steal from the player's finger!).
                if (totalPhysicalOfType > 0)
                {
                    if (freePhysicalDish == null)
                    {
                        return false;
                    }

                    ObjectPoolManager2D.Instance.Despawn(freePhysicalDish);
                }
            }

            readyDishes.Remove(dishType);
            OnCountsChanged?.Invoke(ReadyCount, servedCount);
            return true;
        }

        /// <summary>
        /// Returns a waiter-claimed dish back to the ready queue if the target customer left angry
        /// before the Waiter reached the table.
        /// </summary>
        public void ReturnClaimedDishFromWaiter(IngredientType dishType)
        {
            if (dishType == IngredientType.None) return;

            readyDishes.Add(dishType);
            OnCountsChanged?.Invoke(ReadyCount, servedCount);

            if (RoomNavigationManager2D.Instance != null &&
                RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
            {
                EnsureDishesAvailableInDiningRoom();
            }
        }

        /// <summary>
        /// Increments the served counter when a Waiter completes delivery of an already-claimed dish.
        /// </summary>
        public void RecordWaiterServed()
        {
            servedCount++;
            PlayerPrefs.SetInt(SaveDataManager2D.KeyServedCount, servedCount);
            PlayerPrefs.Save();
            OnCountsChanged?.Invoke(ReadyCount, servedCount);
        }

        /// <summary>
        /// Called when an alien customer is served directly by the player in the dining room.
        /// Decrements ready count for that specific dish and increments served count.
        /// </summary>
        public void CustomerServed(IngredientType dishType, int rewardCredits = 30)
        {
            if (readyDishes.Contains(dishType))
            {
                readyDishes.Remove(dishType);
            }
            else if (readyDishes.Count > 0)
            {
                readyDishes.RemoveAt(0);
            }

            servedCount++;
            PlayerPrefs.SetInt(SaveDataManager2D.KeyServedCount, servedCount);
            PlayerPrefs.Save();
            OnCountsChanged?.Invoke(ReadyCount, servedCount);
        }

        /// <summary>
        /// Backward-compatible overload.
        /// </summary>
        public void CustomerServed(int rewardCredits = 30)
        {
            CustomerServed(IngredientType.SpaceMenemen, rewardCredits);
        }

        /// <summary>
        /// When player enters the dining room, ensures physical dishes match the ready list.
        /// </summary>
        public void EnsureDishesAvailableInDiningRoom()
        {
            if (readyDishes.Count <= 0 || ObjectPoolManager2D.Instance == null) return;

            // Count existing dishes in dining room (x > 12)
            var existing = FindObjectsByType<IngredientItem2D>(FindObjectsInactive.Exclude);
            var existingCounts = new Dictionary<IngredientType, int>();

            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].transform.position.x > 12f)
                {
                    IngredientType t = existing[i].Type;
                    if (!existingCounts.ContainsKey(t)) existingCounts[t] = 0;
                    existingCounts[t]++;
                }
            }

            // Count required ready dishes
            var requiredCounts = new Dictionary<IngredientType, int>();
            for (int i = 0; i < readyDishes.Count; i++)
            {
                IngredientType t = readyDishes[i];
                if (!requiredCounts.ContainsKey(t)) requiredCounts[t] = 0;
                requiredCounts[t]++;
            }

            // Spawn missing dishes for each dish type
            int spawnIndex = 0;
            foreach (var kvp in requiredCounts)
            {
                IngredientType type = kvp.Key;
                int existingCount = existingCounts.ContainsKey(type) ? existingCounts[type] : 0;
                int toSpawn = kvp.Value - existingCount;

                for (int s = 0; s < toSpawn; s++)
                {
                    Vector3 spawnPos = diningSpawnPosition + new Vector3((spawnIndex % 4) * 0.85f, (spawnIndex / 4) * 0.6f, 0f);
                    spawnIndex++;
                    var dish = ObjectPoolManager2D.Instance.Spawn(type, spawnPos, Quaternion.identity);
                    if (dish != null && dish.Rigidbody != null)
                    {
                        dish.Rigidbody.linearVelocity = new Vector2(0f, -0.3f);
                    }
                }
            }
        }

        /// <summary>
        /// Despawns one physical dish in the dining room if the hired Waiter serves a dish from ReadyCount.
        /// </summary>
        public void DespawnOnePhysicalDishInDiningRoom(IngredientType dishType = IngredientType.None)
        {
            if (ObjectPoolManager2D.Instance == null) return;

            var existing = FindObjectsByType<IngredientItem2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null &&
                    existing[i].transform.position.x > 12f &&
                    (dishType == IngredientType.None || existing[i].Type == dishType) &&
                    (existing[i].Draggable == null || !existing[i].Draggable.IsBeingDragged))
                {
                    ObjectPoolManager2D.Instance.Despawn(existing[i]);
                    return;
                }
            }
        }

        /// <summary>
        /// Returns raw ingredients currently demanded by waiting customers in the dining room.
        /// Used by Smart Greenhouse Spawner.
        /// </summary>
        public List<IngredientType> GetActiveNeededRawIngredients()
        {
            var needed = new List<IngredientType>();
            var customers = FindObjectsByType<Customer2D>(FindObjectsInactive.Exclude);

            for (int i = 0; i < customers.Length; i++)
            {
                var c = customers[i];
                if (c != null && c.IsWaitingForFood)
                {
                    switch (c.DesiredDish)
                    {
                        case IngredientType.SpaceMenemen:
                            needed.Add(IngredientType.RawTomato);
                            needed.Add(IngredientType.RawPepper);
                            needed.Add(IngredientType.RawOnion);
                            needed.Add(IngredientType.Egg);
                            break;

                        case IngredientType.SpaceBurger:
                            needed.Add(IngredientType.BurgerBun);
                            needed.Add(IngredientType.BurgerPatty);
                            needed.Add(IngredientType.RawTomato);
                            break;

                        case IngredientType.CosmicStew:
                            needed.Add(IngredientType.BurgerPatty);
                            needed.Add(IngredientType.RawPotato);
                            needed.Add(IngredientType.RawOnion);
                            needed.Add(IngredientType.RawPepper);
                            needed.Add(IngredientType.RawTomato);
                            break;

                        case IngredientType.CosmicWaffle:
                            needed.Add(IngredientType.WaffleBatter);
                            needed.Add(IngredientType.RawStrawberry);
                            needed.Add(IngredientType.StarCream);
                            break;

                        case IngredientType.GalacticSouffle:
                            needed.Add(IngredientType.WaffleBatter);
                            needed.Add(IngredientType.RawCocoa);
                            needed.Add(IngredientType.RawBanana);
                            needed.Add(IngredientType.StarCream);
                            break;

                        case IngredientType.StarSundae:
                            needed.Add(IngredientType.RawStrawberry);
                            needed.Add(IngredientType.RawBanana);
                            needed.Add(IngredientType.RawCocoa);
                            needed.Add(IngredientType.StarCream);
                            break;
                    }
                }
            }

            return needed;
        }
    }
}
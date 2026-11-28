using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.UI;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// High-performance object pool for ingredients and dishes.
    /// Eliminates runtime Instantiate and Destroy calls to prevent Garbage Collection pauses on mobile.
    /// </summary>
    [DisallowMultipleComponent]
    public class ObjectPoolManager2D : MonoBehaviour
    {
        public static ObjectPoolManager2D Instance { get; private set; }

        [Serializable]
        public struct PoolConfiguration
        {
            public IngredientType ingredientType;
            public GameObject prefab;
            public int initialCapacity;
        }

        [Header("Pool Configurations")]
        [SerializeField] private List<PoolConfiguration> poolConfigs = new List<PoolConfiguration>();

        private readonly Dictionary<IngredientType, Queue<IngredientItem2D>> poolDictionary 
            = new Dictionary<IngredientType, Queue<IngredientItem2D>>();

        private readonly Dictionary<IngredientType, GameObject> prefabDictionary 
            = new Dictionary<IngredientType, GameObject>();

        private readonly List<IngredientItem2D> activeSpawnedItems = new List<IngredientItem2D>();
        private Transform poolContainer;

        public int TotalActiveCount => activeSpawnedItems.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            InitializePools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializePools()
        {
            var containerGO = new GameObject("[Pool_Storage]");
            containerGO.transform.SetParent(transform, false);
            poolContainer = containerGO.transform;

            for (int i = 0; i < poolConfigs.Count; i++)
            {
                var config = poolConfigs[i];
                if (config.prefab == null) continue;

                prefabDictionary[config.ingredientType] = config.prefab;
                var queue = new Queue<IngredientItem2D>();

                int capacity = config.initialCapacity > 0 ? config.initialCapacity : 4;
                for (int c = 0; c < capacity; c++)
                {
                    var instance = CreateNewInstance(config.ingredientType, config.prefab);
                    queue.Enqueue(instance);
                }

                poolDictionary[config.ingredientType] = queue;
            }
        }

        private IngredientItem2D CreateNewInstance(IngredientType type, GameObject prefab)
        {
            var go = Instantiate(prefab, poolContainer);
            go.SetActive(false);

            if (!go.TryGetComponent<IngredientItem2D>(out var item))
            {
                item = go.AddComponent<IngredientItem2D>();
            }

            if (SweetPlanetSprites2D.IsSweetPlanetIngredientOrDish(type))
            {
                Sprite sweetSprite = SweetPlanetSprites2D.GetOrCreateSprite(type);
                item.ConfigureRuntimeIdentity(type, sweetSprite);
            }

            return item;
        }

        private GameObject ResolveDynamicTemplatePrefab(IngredientType type)
        {
            if (prefabDictionary.TryGetValue(type, out var exact) && exact != null)
            {
                return exact;
            }

            bool isDish = SweetPlanetSprites2D.IsSweetPlanetDish(type) ||
                          type == IngredientType.SpaceBurger ||
                          type == IngredientType.SpaceMenemen ||
                          type == IngredientType.CosmicStew;

            if (isDish)
            {
                if (prefabDictionary.TryGetValue(IngredientType.SpaceBurger, out var b) && b != null) return b;
                if (prefabDictionary.TryGetValue(IngredientType.SpaceMenemen, out var m) && m != null) return m;
                if (prefabDictionary.TryGetValue(IngredientType.CosmicStew, out var s) && s != null) return s;
            }
            else
            {
                if (prefabDictionary.TryGetValue(IngredientType.RawTomato, out var t) && t != null) return t;
                if (prefabDictionary.TryGetValue(IngredientType.Egg, out var e) && e != null) return e;
            }

            foreach (var kvp in prefabDictionary)
            {
                if (kvp.Value != null) return kvp.Value;
            }
            return null;
        }

        /// <summary>
        /// Retrieves an ingredient from the pool and activates it at the given world position.
        /// </summary>
        public IngredientItem2D Spawn(IngredientType type, Vector2 position, Quaternion rotation)
        {
            IngredientItem2D item = null;

            if (poolDictionary.TryGetValue(type, out var queue))
            {
                if (queue.Count > 0)
                {
                    item = queue.Dequeue();
                }
                else
                {
                    var fallbackPrefab = ResolveDynamicTemplatePrefab(type);
                    if (fallbackPrefab != null)
                    {
                        item = CreateNewInstance(type, fallbackPrefab);
                    }
                }
            }
            else
            {
                var fallbackPrefab = ResolveDynamicTemplatePrefab(type);
                if (fallbackPrefab != null)
                {
                    queue = new Queue<IngredientItem2D>();
                    poolDictionary[type] = queue;
                    item = CreateNewInstance(type, fallbackPrefab);
                }
            }

            if (item != null)
            {
                item.transform.SetParent(null);
                item.transform.position = position;
                item.transform.rotation = rotation;
                item.ResetToInitialState();
                if (item.Draggable != null)
                {
                    item.Draggable.ConsumeStationDock();
                }
                item.gameObject.SetActive(true);
                item.SetDockedState(false);

                activeSpawnedItems.Add(item);
            }

            return item;
        }

        /// <summary>
        /// Returns an active ingredient back to the pool, disabling it with zero garbage allocation.
        /// </summary>
        public void Despawn(IngredientItem2D item)
        {
            if (item == null) return;

            activeSpawnedItems.Remove(item);

            item.SetDockedState(false);
            item.ResetToInitialState();
            item.transform.SetParent(poolContainer);
            item.gameObject.SetActive(false);

            IngredientType type = item.Type;
            if (!poolDictionary.TryGetValue(type, out var queue))
            {
                queue = new Queue<IngredientItem2D>();
                poolDictionary[type] = queue;
            }

            queue.Enqueue(item);
        }

        /// <summary>
        /// Counts how many items of a specific type are currently active in the room.
        /// </summary>
        public int GetActiveCountForType(IngredientType type)
        {
            int count = 0;
            for (int i = 0; i < activeSpawnedItems.Count; i++)
            {
                if (activeSpawnedItems[i] != null && activeSpawnedItems[i].Type == type)
                {
                    count++;
                }
            }
            return count;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Dedicated assembly and grill station for the Cosmic Burger.
    /// Gathers BurgerBun + BurgerPatty + SlicedTomato, sizzles and stacks them,
    /// and yields the completed hot Cosmic Hamburger.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class BurgerAssemblyStation2D : MonoBehaviour
    {
        public enum StationState
        {
            WaitingForIngredients = 0,
            Assembling = 1,
            Completed = 2
        }

        [Header("Recipe Configuration")]
        [SerializeField] private List<IngredientType> requiredIngredients = new List<IngredientType>
        {
            IngredientType.BurgerBun,
            IngredientType.BurgerPatty,
            IngredientType.SlicedTomato
        };

        [SerializeField] private IngredientType outputDishType = IngredientType.SpaceBurger;
        [SerializeField] private GameObject dishPrefab;
        [SerializeField] private Sprite outputDishSprite;
        [SerializeField] private float assemblyDuration = 1.8f;

        [Header("Visual Feedback & Indicators")]
        [SerializeField] private Transform dishSpawnPoint;
        [SerializeField] private StationProgressBar2D progressBar;
        [SerializeField] private SquashAndStretch2D squashFeedback;
        [SerializeField] private SpriteRenderer[] ingredientSlotIcons;

        [Header("Animation Feedback")]
        [SerializeField] private float sizzleVibrationIntensity = 0.04f;

        private StationState currentState = StationState.WaitingForIngredients;
        private readonly List<IngredientType> addedIngredients = new List<IngredientType>();
        private GameObject currentCompletedDish;
        private float processTimer;
        private float completedTimer;
        private float sizzleParticleTimer;
        private float lastRejectPopupTime = -999f;
        private Vector3 initialPosition;
        private bool hasInitializedPosition;

        public StationState State => currentState;
        public int IngredientsCount => addedIngredients.Count;
        public int RequiredCount => requiredIngredients.Count;

        public event Action<IngredientType> OnIngredientAdded;
        public event Action OnStationReset;
        public event Action OnAssemblyCompleted;
        public static event Action<BurgerAssemblyStation2D, IngredientType> OnAnyBurgerCompleted;

        public bool HasAdded(IngredientType type)
        {
            return addedIngredients.Contains(type);
        }

        private void Awake()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;
            if (dishSpawnPoint == null)
            {
                dishSpawnPoint = transform;
            }

            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            if (Managers.GameManager2D.IsSweetPlanetActive)
            {
                ConfigureForSweetPlanetWaffle();
            }

            UpdateSlotIcons();
            OnStationReset?.Invoke();
        }

        public void ConfigureForSweetPlanetWaffle()
        {
            outputDishType = IngredientType.CosmicWaffle;
            outputDishSprite = UI.SweetPlanetSprites2D.GetOrCreateSprite(IngredientType.CosmicWaffle);
            assemblyDuration = 1.9f;
            requiredIngredients = new List<IngredientType>
            {
                IngredientType.WaffleBatter,
                IngredientType.SlicedStrawberry,
                IngredientType.StarCream
            };
        }

        private void Start()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;
        }

        private Vector3 GetSpawnPosition()
        {
            return dishSpawnPoint != null ? dishSpawnPoint.position : transform.position;
        }

        private void Update()
        {
            switch (currentState)
            {
                case StationState.Assembling:
                    UpdateAssembling();
                    break;

                case StationState.Completed:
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
            if (currentState == StationState.Assembling) return;

            if (other.TryGetComponent<IngredientItem2D>(out var ingredient))
            {
                // Accept only when player explicitly released the item near the station
                if (ingredient.Draggable == null || (!ingredient.Draggable.IsBeingDragged && ingredient.Draggable.CanDockIntoStation))
                {
                    if (currentState == StationState.Completed)
                    {
                        ResetStation();
                    }

                    if (currentState == StationState.WaitingForIngredients)
                    {
                        TryAbsorbIngredient(ingredient);
                    }
                }
            }
        }

        private void TryAbsorbIngredient(IngredientItem2D ingredient)
        {
            IngredientType type = ingredient.Type;

            // Check if this ingredient is required and not yet added
            if (requiredIngredients.Contains(type) && !addedIngredients.Contains(type))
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
                    Destroy(ingredient.gameObject);
                }

                if (squashFeedback != null)
                {
                    squashFeedback.TriggerSquash(0.65f);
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

                UI.FloatingText2D.Spawn(
                    transform.position + new Vector3(0f, 0.7f, 0f),
                    LocalizationManager2D.Format("fx.progress", addedIngredients.Count, requiredIngredients.Count, LocalizationManager2D.GetDishShortName(outputDishType)),
                    new Color(0.98f, 0.75f, 0.35f, 1f),
                    2.5f
                );

                if (addedIngredients.Count >= requiredIngredients.Count)
                {
                    StartAssembling();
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

                if (ingredient.Rigidbody != null)
                {
                    Vector2 rejectDir = (ingredient.transform.position - transform.position).normalized;
                    if (rejectDir.sqrMagnitude < 0.01f) rejectDir = Vector2.up;
                    ingredient.Rigidbody.linearVelocity = rejectDir * 2.4f;
                }

                if (Time.time - lastRejectPopupTime >= 0.9f)
                {
                    lastRejectPopupTime = Time.time;
                    string notForKey = outputDishType == IngredientType.CosmicWaffle ? "fx.not_for_waffle" : "fx.not_for_burger";
                    string msg = !requiredIngredients.Contains(type) ? LocalizationManager2D.Get(notForKey) : LocalizationManager2D.Get("fx.already_added");
                    UI.FloatingText2D.Spawn(
                        transform.position + new Vector3(0f, 0.7f, 0f),
                        msg,
                        new Color(1f, 0.45f, 0.45f, 1f),
                        2.0f
                    );
                }
            }
        }

        private void StartAssembling()
        {
            currentState = StationState.Assembling;
            processTimer = 0f;
            sizzleParticleTimer = 0f;

            if (progressBar != null)
            {
                progressBar.Show();
                progressBar.SetProgress(0f);
            }
        }

        private void UpdateAssembling()
        {
            processTimer += Time.deltaTime;
            float effectiveDuration = assemblyDuration * Managers.ChefExperienceManager2D.ActiveCookingDurationMultiplier;
            float progress = processTimer / Mathf.Max(0.1f, effectiveDuration);

            if (progressBar != null)
            {
                progressBar.SetProgress(progress);
            }

            sizzleParticleTimer += Time.deltaTime;
            if (sizzleParticleTimer >= 0.38f)
            {
                sizzleParticleTimer = 0f;
                if (Managers.VFXManager2D.Instance != null)
                {
                    Managers.VFXManager2D.Instance.PlayCookingSizzleTick(GetSpawnPosition());
                }
            }

            // Sizzle vibration
            if (!hasInitializedPosition)
            {
                initialPosition = transform.position;
                hasInitializedPosition = true;
            }
            float sizzleX = Mathf.Sin(Time.time * 35f) * sizzleVibrationIntensity;
            float sizzleY = Mathf.Abs(Mathf.Cos(Time.time * 28f)) * (sizzleVibrationIntensity * 0.7f);
            transform.position = initialPosition + new Vector3(sizzleX, sizzleY, 0f);

            if (processTimer >= effectiveDuration)
            {
                FinishAssembly();
            }
        }

        private void FinishAssembly()
        {
            currentState = StationState.Completed;
            completedTimer = 0f;

            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }

            addedIngredients.Clear();
            UpdateSlotIcons();

            SpawnFinishedBurger();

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
                Managers.RoomNavigationManager2D.Instance.TriggerCameraShake(0.09f, 0.16f);
            }

            UI.FloatingText2D.Spawn(
                fxPos + new Vector3(0f, 0.75f, 0f),
                LocalizationManager2D.Format("fx.dish_ready", LocalizationManager2D.GetDishShortName(outputDishType)),
                new Color(1f, 0.85f, 0.3f, 1f),
                3.0f
            );

            OnAssemblyCompleted?.Invoke();
            OnAnyBurgerCompleted?.Invoke(this, outputDishType);
        }

        private void SpawnFinishedBurger()
        {
            Vector3 spawnPos = GetSpawnPosition();
            currentCompletedDish = null;

            if (Managers.ObjectPoolManager2D.Instance != null)
            {
                var spawned = Managers.ObjectPoolManager2D.Instance.Spawn(outputDishType, spawnPos, Quaternion.identity);
                if (spawned != null)
                {
                    currentCompletedDish = spawned.gameObject;
                }
            }

            if (currentCompletedDish == null && dishPrefab != null)
            {
                currentCompletedDish = Instantiate(dishPrefab, spawnPos, Quaternion.identity);
            }

            if (currentCompletedDish != null && currentCompletedDish.TryGetComponent<Rigidbody2D>(out var rbDish))
            {
                rbDish.linearVelocity = new Vector2(0f, 1.2f);
            }
        }

        private void MonitorCompletedDishPickup()
        {
            completedTimer += Time.deltaTime;
            if (completedTimer >= 0.45f || currentCompletedDish == null || !currentCompletedDish.activeInHierarchy)
            {
                ResetStation();
                return;
            }

            if (currentCompletedDish.TryGetComponent<Interaction.DraggableItem2D>(out var draggable))
            {
                Vector3 spawnPos = GetSpawnPosition();
                if (draggable.IsBeingDragged ||
                    Vector2.Distance(currentCompletedDish.transform.position, spawnPos) > 0.4f)
                {
                    ResetStation();
                }
            }
        }

        public void ResetStation()
        {
            currentState = StationState.WaitingForIngredients;
            currentCompletedDish = null;
            processTimer = 0f;
            completedTimer = 0f;
            sizzleParticleTimer = 0f;

            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }

            addedIngredients.Clear();

            if (progressBar != null)
            {
                progressBar.Hide();
            }

            UpdateSlotIcons();
            OnStationReset?.Invoke();
        }

        private void UpdateSlotIcons()
        {
            if (ingredientSlotIcons == null || ingredientSlotIcons.Length == 0) return;

            for (int i = 0; i < ingredientSlotIcons.Length; i++)
            {
                if (ingredientSlotIcons[i] == null) continue;
                bool isSlotFilled = i < addedIngredients.Count;
                ingredientSlotIcons[i].color = isSlotFilled
                    ? new Color(0.2f, 0.9f, 0.4f, 1f)
                    : new Color(0.3f, 0.35f, 0.4f, 0.5f);
            }
        }
    }
}
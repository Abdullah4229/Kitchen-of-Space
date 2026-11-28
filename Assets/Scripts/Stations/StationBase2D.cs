using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Base class for 1-to-1 food processing stations (Cutting Board, Blender).
    /// Supports single or multiple conversion recipes (e.g. Tomato -> Sliced, Pepper -> Chopped).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class StationBase2D : MonoBehaviour
    {
        [Serializable]
        public struct ProcessingRecipe
        {
            public IngredientType input;
            public IngredientType output;
            public Sprite outputSprite;
            public float duration;
        }

        [Header("Station Configuration")]
        [SerializeField] private StationType stationType = StationType.CuttingBoard;
        [SerializeField] private List<ProcessingRecipe> recipes = new List<ProcessingRecipe>();

        [Header("Default Fallback Recipe")]
        [SerializeField] private IngredientType defaultAcceptedInput = IngredientType.RawTomato;
        [SerializeField] private IngredientType defaultOutputProduct = IngredientType.SlicedTomato;
        [SerializeField] private Sprite defaultOutputSprite;
        [SerializeField] private float defaultProcessDuration = 2.0f;

        [Header("Anchors & Feedback")]
        [Tooltip("Transform where the ingredient sits while being processed.")]
        [SerializeField] private Transform snapPoint;
        [SerializeField] private StationProgressBar2D progressBar;
        [SerializeField] private SquashAndStretch2D squashFeedback;

        [Header("Vibration Feedback")]
        [Tooltip("Subtle vibration intensity while processing.")]
        [SerializeField] private float vibrationIntensity = 0.04f;

        private StationState currentState = StationState.Idle;
        private IngredientItem2D currentIngredient;
        private ProcessingRecipe activeRecipe;
        private float processTimer;
        private float completedTimer;
        private float chopParticleTimer;
        private Vector3 initialPosition;
        private bool hasInitializedPosition;

        public StationState State => currentState;
        public StationType Type => stationType;

        public static event Action<StationBase2D, IngredientType> OnAnyItemProcessed;
        public event Action<IngredientType> OnItemProcessed;

        private void Awake()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;
            if (snapPoint == null)
            {
                var child = transform.Find("SnapPoint");
                if (child == null)
                {
                    var go = new GameObject("SnapPoint");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = Vector3.zero;
                    snapPoint = go.transform;
                }
                else
                {
                    snapPoint = child;
                }
            }

            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            if (stationType == StationType.CuttingBoard)
            {
                EnsureSweetPlanetCuttingRecipes();
            }
        }

        private void EnsureSweetPlanetCuttingRecipes()
        {
            EnsureSingleRecipe(IngredientType.RawStrawberry, IngredientType.SlicedStrawberry, 1.7f);
            EnsureSingleRecipe(IngredientType.RawBanana, IngredientType.SlicedBanana, 1.6f);
            EnsureSingleRecipe(IngredientType.RawCocoa, IngredientType.CrushedCocoa, 1.9f);
        }

        private void EnsureSingleRecipe(IngredientType input, IngredientType output, float duration)
        {
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].input == input) return;
            }

            recipes.Add(new ProcessingRecipe
            {
                input = input,
                output = output,
                outputSprite = UI.SweetPlanetSprites2D.GetOrCreateSprite(output),
                duration = duration
            });
        }

        private void Start()
        {
            initialPosition = transform.position;
            hasInitializedPosition = true;
        }

        private void Update()
        {
            switch (currentState)
            {
                case StationState.Processing:
                    UpdateProcessing();
                    break;

                case StationState.Completed:
                    MonitorCompletedItemPickup();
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
            if (currentState == StationState.Processing) return;

            if (other.TryGetComponent<IngredientItem2D>(out var ingredient))
            {
                // Accept only when player explicitly released the item near the cutting board
                if (ingredient.Draggable == null || (!ingredient.Draggable.IsBeingDragged && ingredient.Draggable.CanDockIntoStation))
                {
                    if (TryFindRecipe(ingredient.Type, out var matchedRecipe))
                    {
                        if (ingredient.Draggable != null)
                        {
                            ingredient.Draggable.ConsumeStationDock();
                        }
                        if (currentState == StationState.Completed)
                        {
                            ResetStation();
                        }
                        DockIngredient(ingredient, matchedRecipe);
                    }
                }
            }
        }

        private bool TryFindRecipe(IngredientType inputType, out ProcessingRecipe matchedRecipe)
        {
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].input == inputType)
                {
                    matchedRecipe = recipes[i];
                    return true;
                }
            }

            if (inputType == defaultAcceptedInput)
            {
                matchedRecipe = new ProcessingRecipe
                {
                    input = defaultAcceptedInput,
                    output = defaultOutputProduct,
                    outputSprite = defaultOutputSprite,
                    duration = defaultProcessDuration
                };
                return true;
            }

            matchedRecipe = default;
            return false;
        }

        private void DockIngredient(IngredientItem2D ingredient, ProcessingRecipe recipe)
        {
            currentIngredient = ingredient;
            activeRecipe = recipe;
            currentState = StationState.Processing;
            processTimer = 0f;
            chopParticleTimer = 0f;

            ingredient.SetDockedState(true);
            Vector3 dockPos = snapPoint != null ? snapPoint.position : transform.position;
            ingredient.transform.position = dockPos;

            if (progressBar != null)
            {
                progressBar.Show();
                progressBar.SetProgress(0f);
            }

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.6f);
            }
        }

        private void UpdateProcessing()
        {
            processTimer += Time.deltaTime;
            float duration = activeRecipe.duration > 0f ? activeRecipe.duration : defaultProcessDuration;
            float progress = processTimer / duration;

            if (progressBar != null)
            {
                progressBar.SetProgress(progress);
            }

            chopParticleTimer += Time.deltaTime;
            if (chopParticleTimer >= 0.32f)
            {
                chopParticleTimer = 0f;
                if (Managers.VFXManager2D.Instance != null)
                {
                    Vector3 chopPos = snapPoint != null ? snapPoint.position : initialPosition;
                    Managers.VFXManager2D.Instance.PlayChopProgressTick(chopPos, GetChopColor(activeRecipe.output));
                }
            }

            // Subtle rhythmic vibration while chopping/cooking
            if (!hasInitializedPosition)
            {
                initialPosition = transform.position;
                hasInitializedPosition = true;
            }
            float shakeX = Mathf.Sin(Time.time * 40f) * vibrationIntensity;
            transform.position = initialPosition + new Vector3(shakeX, 0f, 0f);

            if (processTimer >= duration)
            {
                CompleteProcessing();
            }
        }

        private void CompleteProcessing()
        {
            currentState = StationState.Completed;
            completedTimer = 0f;
            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }

            if (currentIngredient != null)
            {
                currentIngredient.TransformInto(activeRecipe.output, activeRecipe.outputSprite);
                currentIngredient.SetDockedState(false);
                if (currentIngredient.Draggable != null)
                {
                    currentIngredient.Draggable.ConsumeStationDock();
                }

                // Give completed dish a slight upward floating pop
                if (currentIngredient.Rigidbody != null)
                {
                    currentIngredient.Rigidbody.linearVelocity = new Vector2(0f, 1.2f);
                }
            }

            if (progressBar != null)
            {
                progressBar.SetCompletedState();
            }

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.9f);
            }

            Vector3 fxPos = snapPoint != null ? snapPoint.position : transform.position;
            Color burstColor = GetChopColor(activeRecipe.output);

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayChopComplete();
            }

            if (Managers.VFXManager2D.Instance != null)
            {
                Managers.VFXManager2D.Instance.PlayChopBurst(fxPos, burstColor);
            }

            if (Managers.RoomNavigationManager2D.Instance != null)
            {
                Managers.RoomNavigationManager2D.Instance.TriggerCameraShake(0.06f, 0.12f);
            }

            UI.FloatingText2D.Spawn(
                fxPos + new Vector3(0f, 0.65f, 0f),
                LocalizationManager2D.Get("fx.sliced"),
                new Color(0.35f, 0.95f, 0.55f, 1f), // Canlı ferah yeşil renk
                2.8f
            );

            OnItemProcessed?.Invoke(activeRecipe.output);
            OnAnyItemProcessed?.Invoke(this, activeRecipe.output);
        }

        private void MonitorCompletedItemPickup()
        {
            completedTimer += Time.deltaTime;
            if (completedTimer >= 0.35f || currentIngredient == null || !currentIngredient.gameObject.activeInHierarchy)
            {
                ResetStation();
                return;
            }

            // Once the player grabs the finished product or it floats away from the board
            if (currentIngredient.Draggable != null)
            {
                Vector3 snapPos = snapPoint != null ? snapPoint.position : transform.position;
                if (currentIngredient.Draggable.IsBeingDragged || 
                    Vector2.Distance(currentIngredient.transform.position, snapPos) > 0.35f)
                {
                    ResetStation();
                }
            }
            else
            {
                ResetStation();
            }
        }

        private void ResetStation()
        {
            currentState = StationState.Idle;
            currentIngredient = null;
            processTimer = 0f;
            completedTimer = 0f;
            chopParticleTimer = 0f;
            if (hasInitializedPosition)
            {
                transform.position = initialPosition;
            }

            if (progressBar != null)
            {
                progressBar.Hide();
            }
        }

        public void AddRecipe(ProcessingRecipe recipe)
        {
            recipes.Add(recipe);
        }

        private static Color GetChopColor(IngredientType outputType)
        {
            switch (outputType)
            {
                case IngredientType.ChoppedPepper:
                    return new Color(0.32f, 0.94f, 0.45f, 1f);
                case IngredientType.ChoppedOnion:
                    return new Color(0.92f, 0.80f, 0.98f, 1f);
                case IngredientType.ChoppedPotato:
                    return new Color(0.98f, 0.84f, 0.32f, 1f);
                case IngredientType.SlicedStrawberry:
                    return new Color(1.0f, 0.28f, 0.50f, 1f);
                case IngredientType.SlicedBanana:
                    return new Color(1.0f, 0.92f, 0.38f, 1f);
                case IngredientType.CrushedCocoa:
                    return new Color(0.56f, 0.30f, 0.16f, 1f);
                default:
                    return new Color(1.0f, 0.34f, 0.34f, 1f);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using SpaceKitchen.Managers;
using SpaceKitchen.Localization;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Displays Ready (in service box) and Served (delivered to customer) meal counts on the HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public class DeliveredCounterUI2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Text countText;

        [Header("Pop Feedback")]
        [SerializeField] private float popScaleMultiplier = 1.25f;
        [SerializeField] private float popRecoverySpeed = 6f;

        private Vector3 normalScale;
        private bool isPopping;
        private int currentReady;
        private int currentServed;

        private void Awake()
        {
            EnsureValidScale();
        }

        private void EnsureValidScale()
        {
            if (countText != null)
            {
                if (countText.transform.localScale.sqrMagnitude < 0.01f)
                {
                    countText.transform.localScale = Vector3.one;
                }

                if (normalScale.sqrMagnitude < 0.01f)
                {
                    normalScale = countText.transform.localScale;
                }
            }
        }

        private void Start()
        {
            EnsureValidScale();

            if (ServiceOrderManager2D.Instance != null)
            {
                ServiceOrderManager2D.Instance.OnCountsChanged += HandleCountsChanged;
                currentReady = ServiceOrderManager2D.Instance.ReadyCount;
                currentServed = ServiceOrderManager2D.Instance.ServedCount;
            }

            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
            RefreshLabel();
        }

        private void OnDestroy()
        {
            if (ServiceOrderManager2D.Instance != null)
            {
                ServiceOrderManager2D.Instance.OnCountsChanged -= HandleCountsChanged;
            }
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshLabel();
        }

        private void Update()
        {
            if (isPopping && countText != null)
            {
                countText.transform.localScale = Vector3.Lerp(countText.transform.localScale, normalScale, Time.deltaTime * popRecoverySpeed);
                if (Vector3.Distance(countText.transform.localScale, normalScale) < 0.01f)
                {
                    countText.transform.localScale = normalScale;
                    isPopping = false;
                }
            }
        }

        private void HandleCountsChanged(int ready, int served)
        {
            currentReady = ready;
            currentServed = served;
            RefreshLabel();
            TriggerPop();
        }

        public void UpdateDisplay(int count)
        {
            currentServed = count;
            RefreshLabel();
            TriggerPop();
        }

        private void RefreshLabel()
        {
            if (countText != null)
            {
                EnsureValidScale();
                countText.text = LocalizationManager2D.Format("hud.ready_served", currentReady, currentServed);
            }
        }

        private void TriggerPop()
        {
            if (countText != null)
            {
                EnsureValidScale();
                countText.transform.localScale = normalScale * popScaleMultiplier;
                isPopping = true;
            }
        }
    }
}


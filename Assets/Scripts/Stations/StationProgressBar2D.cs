using UnityEngine;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Displays a 2D world-space progress bar above an active station.
    /// Operates without UI Canvas overhead for mobile optimization.
    /// </summary>
    [DisallowMultipleComponent]
    public class StationProgressBar2D : MonoBehaviour
    {
        [Header("Visual Components")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer fillRenderer;

        [Header("Settings")]
        [SerializeField] private Vector2 fullBarSize = new Vector2(1.2f, 0.16f);
        [SerializeField] private Color processingColor = new Color(0.2f, 0.85f, 0.4f, 1f);
        [SerializeField] private Color completedColor = new Color(0.3f, 0.7f, 1.0f, 1f);

        private bool isVisible;
        private Vector3 fillBaseScale = Vector3.one;

        private void Awake()
        {
            if (fillRenderer != null)
            {
                if (fillRenderer.transform.localScale.x > 0.001f)
                {
                    fillBaseScale = fillRenderer.transform.localScale;
                }
                else if (backgroundRenderer != null && backgroundRenderer.transform.localScale.x > 0.001f)
                {
                    fillBaseScale = backgroundRenderer.transform.localScale;
                }
                else
                {
                    fillBaseScale = new Vector3(7f, 1f, 1f);
                }
                fillRenderer.color = processingColor;
            }
            Hide();
        }

        /// <summary>
        /// Updates the fill amount between 0.0 and 1.0.
        /// </summary>
        public void SetProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);

            if (!isVisible && progress > 0f)
            {
                Show();
            }

            if (fillRenderer != null)
            {
                fillRenderer.transform.localScale = new Vector3(
                    fillBaseScale.x * progress,
                    fillBaseScale.y,
                    fillBaseScale.z
                );
            }
        }

        public void SetCompletedState()
        {
            if (fillRenderer != null)
            {
                fillRenderer.color = completedColor;
                fillRenderer.transform.localScale = fillBaseScale;
            }
        }

        public void Show()
        {
            isVisible = true;
            if (backgroundRenderer != null) backgroundRenderer.enabled = true;
            if (fillRenderer != null)
            {
                fillRenderer.enabled = true;
                fillRenderer.color = processingColor;
            }
        }

        public void Hide()
        {
            isVisible = false;
            if (backgroundRenderer != null) backgroundRenderer.enabled = false;
            if (fillRenderer != null) fillRenderer.enabled = false;
        }
    }
}

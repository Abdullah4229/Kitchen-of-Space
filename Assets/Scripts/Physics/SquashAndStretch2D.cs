using UnityEngine;

namespace SpaceKitchen.Physics
{
    /// <summary>
    /// Adds procedural squash and stretch deformation upon physical collisions.
    /// Operates without allocations (zero-GC) for mobile optimization.
    /// </summary>
    [DisallowMultipleComponent]
    public class SquashAndStretch2D : MonoBehaviour
    {
        [Header("Squash and Stretch Settings")]
        [Tooltip("Maximum deformation multiplier on strong impact.")]
        [SerializeField] private float maxDeformation = 0.25f;

        [Tooltip("Impact speed required to trigger maximum deformation.")]
        [SerializeField] private float impactVelocityThreshold = 4.0f;

        [Tooltip("Minimum impact speed to trigger any squash.")]
        [SerializeField] private float minImpactThreshold = 0.5f;

        [Tooltip("Speed at which the shape returns to its normal scale.")]
        [SerializeField] private float recoverySpeed = 15f;

        [Tooltip("Frequency of the elastic bounce oscillation.")]
        [SerializeField] private float oscillationFrequency = 25f;

        private Vector3 originalScale;
        private Vector3 currentDeformation = Vector3.zero;
        private float animationTimer;
        private bool isDeforming;

        private void Awake()
        {
            originalScale = transform.localScale;
        }

        private void Update()
        {
            if (!isDeforming) return;

            animationTimer += Time.deltaTime;
            float decay = Mathf.Exp(-recoverySpeed * animationTimer);
            float oscillation = Mathf.Cos(oscillationFrequency * animationTimer) * decay;

            if (decay < 0.01f)
            {
                isDeforming = false;
                transform.localScale = originalScale;
                return;
            }

            transform.localScale = originalScale + (currentDeformation * oscillation);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            float relativeSpeed = collision.relativeVelocity.magnitude;
            if (relativeSpeed < minImpactThreshold) return;

            float intensity = Mathf.Clamp01(relativeSpeed / impactVelocityThreshold);
            TriggerSquash(intensity);

            if (relativeSpeed >= 1.1f && Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayBounce(relativeSpeed);
            }
        }

        /// <summary>
        /// Triggers a procedural squash-and-stretch impulse.
        /// </summary>
        public void TriggerSquash(float intensity)
        {
            float squishAmount = maxDeformation * intensity;
            // X expands, Y squashes (or vice versa for zero-g elasticity)
            currentDeformation = new Vector3(squishAmount, -squishAmount, 0f);
            animationTimer = 0f;
            isDeforming = true;
        }

        /// <summary>
        /// Updates the base scale reference (e.g. when item is picked up or upgraded).
        /// </summary>
        public void SetBaseScale(Vector3 newBaseScale)
        {
            originalScale = newBaseScale;
            if (!isDeforming)
            {
                transform.localScale = originalScale;
            }
        }
    }
}

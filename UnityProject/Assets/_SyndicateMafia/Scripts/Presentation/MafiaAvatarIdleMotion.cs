using UnityEngine;

namespace SyndicateMafia.Presentation
{
    /// <summary>
    /// Subtle idle motion for seated mobster avatars. Does not alter network state.
    /// Put this on a visual child beneath the network player root.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MafiaAvatarIdleMotion : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float bobHeight = 0.025f;
        [SerializeField, Min(0f)] private float bobSpeed = 1.15f;
        [SerializeField, Min(0f)] private float swayDegrees = 1.8f;
        [SerializeField, Min(0f)] private float breathingScale = 0.008f;

        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 initialScale;
        private float phase;

        private void Awake()
        {
            initialPosition = transform.localPosition;
            initialRotation = transform.localRotation;
            initialScale = transform.localScale;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void OnEnable()
        {
            if (initialScale == Vector3.zero)
            {
                initialPosition = transform.localPosition;
                initialRotation = transform.localRotation;
                initialScale = transform.localScale;
            }
        }

        private void Update()
        {
            float wave = Time.time * bobSpeed + phase;
            float breathe = Mathf.Sin(wave * 0.65f);
            transform.localPosition = initialPosition + Vector3.up * (Mathf.Sin(wave) * bobHeight);
            transform.localRotation = initialRotation * Quaternion.Euler(0f, Mathf.Sin(wave * 0.5f) * swayDegrees, 0f);
            transform.localScale = initialScale * (1f + breathe * breathingScale);
        }

        private void OnDisable()
        {
            transform.localPosition = initialPosition;
            transform.localRotation = initialRotation;
            transform.localScale = initialScale;
        }
    }
}

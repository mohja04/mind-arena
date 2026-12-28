using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>Camera-facing, low-clutter nameplate for the procedural seat avatars.</summary>
    [DisallowMultipleComponent]
    public sealed class NoirNameplateUI : MonoBehaviour
    {
        [SerializeField] private TextMesh label;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Color normalColor = new Color(0.95f, 0.84f, 0.58f, 1f);
        [SerializeField] private Color speakingColor = new Color(1f, 0.72f, 0.24f, 1f);
        [SerializeField, Min(0.1f)] private float turnSpeed = 12f;
        private Vector3 baseScale;
        private bool speaking;
        private bool eliminated;

        private void Awake()
        {
            if (label == null) label = GetComponent<TextMesh>();
            if (visualRoot == null) visualRoot = transform;
            if (targetCamera == null) targetCamera = Camera.main;
            baseScale = visualRoot.localScale;
            if (label != null) label.color = normalColor;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                Vector3 direction = transform.position - targetCamera.transform.position;
                direction.y = Mathf.Clamp(direction.y, -0.25f, 0.25f);
                if (direction.sqrMagnitude > 0.0001f)
                {
                    Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
                }
            }
            float scale = speaking ? 1.12f : 1f;
            if (visualRoot != null) visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseScale * scale, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        public void SetSpeaking(bool value)
        {
            speaking = value && !eliminated;
            if (label != null) label.color = speaking ? speakingColor : normalColor;
        }

        public void SetEliminated(bool value)
        {
            eliminated = value;
            speaking = false;
            if (label != null)
            {
                Color c = normalColor;
                c.a = value ? 0.35f : 1f;
                label.color = c;
            }
        }

        public void SetText(string value)
        {
            if (label != null) label.text = value ?? string.Empty;
        }
    }
}
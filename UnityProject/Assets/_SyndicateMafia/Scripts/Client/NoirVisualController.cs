using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>Per-avatar procedural motion and allocation-free renderer color overrides.</summary>
    [DisallowMultipleComponent]
    public sealed class NoirVisualController : MonoBehaviour
    {
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField] private Renderer[] renderers;
        [SerializeField, Min(0f)] private float breathingAmplitude = 0.012f;
        [SerializeField, Min(0f)] private float breathingFrequency = 0.8f;
        [SerializeField, Min(0f)] private float headTurnDegrees = 3.5f;
        [SerializeField] private Light accusationLight;

        private Vector3 chestBaseScale;
        private Quaternion headBaseRotation;
        private MaterialPropertyBlock block;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private float phaseOffset;
        private bool eliminated;

        private void Awake()
        {
            if (chest == null) chest = transform.Find("Mobster_Body");
            if (head == null) head = transform.Find("Mobster_Head");
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true);
            if (chest != null) chestBaseScale = chest.localScale;
            if (head != null) headBaseRotation = head.localRotation;
            block = new MaterialPropertyBlock();
            phaseOffset = (GetInstanceID() & 1023) * 0.017f;
            if (accusationLight != null) accusationLight.enabled = false;
        }

        private void Update()
        {
            if (eliminated) return;
            float t = Time.time * breathingFrequency * Mathf.PI * 2f + phaseOffset;
            if (chest != null)
            {
                Vector3 scale = chestBaseScale;
                scale.y += Mathf.Sin(t) * breathingAmplitude;
                chest.localScale = scale;
            }
            if (head != null)
                head.localRotation = headBaseRotation * Quaternion.Euler(0f, Mathf.Sin(t * 0.31f) * headTurnDegrees, 0f);
        }

        public void SetSpeaking(bool speaking)
        {
            ApplyAccent(speaking, new Color(0.82f, 0.57f, 0.18f), speaking ? 1.1f : 0f);
        }

        public void SetAccused(bool accused)
        {
            if (accusationLight != null) accusationLight.enabled = accused && !eliminated;
            ApplyAccent(accused, new Color(0.55f, 0.035f, 0.035f), accused ? 0.8f : 0f);
        }

        public void SetEliminated(bool value)
        {
            eliminated = value;
            if (accusationLight != null) accusationLight.enabled = false;
            if (chest != null && value) chest.localRotation = Quaternion.Euler(12f, 0f, 0f);
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                Material shared = r.sharedMaterial;
                if (shared != null)
                {
                    Color dim = value ? new Color(0.28f, 0.28f, 0.32f, 1f) : Color.white;
                    if (shared.HasProperty(ColorId)) block.SetColor(ColorId, dim);
                    if (shared.HasProperty(BaseColorId)) block.SetColor(BaseColorId, dim);
                }
                r.SetPropertyBlock(block);
            }
        }

        private void ApplyAccent(bool enabled, Color color, float intensity)
        {
            if (renderers == null || block == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material shared = r.sharedMaterial;
                if (shared == null || !shared.HasProperty(EmissionId)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, enabled ? color * intensity : Color.black);
                r.SetPropertyBlock(block);
            }
        }
    }
}
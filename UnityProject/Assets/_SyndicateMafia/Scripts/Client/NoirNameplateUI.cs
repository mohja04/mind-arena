using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>Art-Deco framed, camera-facing player nameplate with speaker and accusation states.</summary>
    [DisallowMultipleComponent]
    public sealed class NoirNameplateUI : MonoBehaviour
    {
        [SerializeField] private TextMesh label;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Renderer backingPlateRenderer;
        [SerializeField] private Renderer borderFrameRenderer;
        [SerializeField] private Color normalColor = new Color(.96f,.85f,.56f,1f);
        [SerializeField] private Color speakingColor = new Color(1f,.78f,.25f,1f);
        [SerializeField] private Color accusedColor = new Color(.95f,.25f,.22f,1f);
        [SerializeField, Min(.1f)] private float turnSpeed = 14f;
        private Vector3 baseScale;
        private bool speaking, accused, eliminated;
        private MaterialPropertyBlock frameBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (label == null) label = GetComponentInChildren<TextMesh>(true);
            if (visualRoot == null) visualRoot = transform;
            if (targetCamera == null) targetCamera = Camera.main;
            if (backingPlateRenderer == null) {
                Transform bg = transform.Find("Nameplate_Backing");
                if (bg != null) backingPlateRenderer = bg.GetComponent<Renderer>();
            }
            if (borderFrameRenderer == null) {
                Transform frame = transform.Find("Nameplate_GoldFrame");
                if (frame != null) borderFrameRenderer = frame.GetComponent<Renderer>();
            }
            baseScale = visualRoot.localScale;
            if (baseScale == Vector3.zero) baseScale = Vector3.one;
            frameBlock = new MaterialPropertyBlock();
            if (label != null) label.color = normalColor;
            FitPlateToText();
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;
            Vector3 toCamera = transform.position - targetCamera.transform.position;
            float distance = toCamera.magnitude;
            toCamera.y = Mathf.Clamp(toCamera.y,-.30f,.30f);
            if (toCamera.sqrMagnitude > .0001f) {
                Quaternion target = Quaternion.LookRotation(toCamera.normalized,Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation,target,1f-Mathf.Exp(-turnSpeed*Time.deltaTime));
            }
            float distanceScale = Mathf.Clamp(distance/8.5f,.82f,1.18f);
            float stateScale = speaking ? 1.12f : (accused ? 1.07f : 1f);
            Vector3 desired = baseScale * distanceScale * stateScale;
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale,desired,1f-Mathf.Exp(-10f*Time.deltaTime));
        }

        public void SetSpeaking(bool value) { speaking = value && !eliminated; RefreshVisualState(); }
        public void SetAccused(bool value) { accused = value && !eliminated; RefreshVisualState(); }
        public void SetEliminated(bool value) {
            eliminated = value;
            if (value) { speaking = false; accused = false; }
            RefreshVisualState();
        }
        public void SetText(string value) {
            if (label != null) label.text = (value ?? string.Empty).ToUpperInvariant();
            FitPlateToText();
        }

        private void FitPlateToText()
        {
            if (label == null) return;
            float width = Mathf.Clamp(.24f + Mathf.Max(3,label.text.Length)*.068f,.42f,1.15f);
            if (backingPlateRenderer != null) {
                Vector3 s = backingPlateRenderer.transform.localScale; s.x = width;
                backingPlateRenderer.transform.localScale = s;
            }
            if (borderFrameRenderer != null) {
                Vector3 s = borderFrameRenderer.transform.localScale; s.x = width+.036f;
                borderFrameRenderer.transform.localScale = s;
            }
        }

        private void RefreshVisualState()
        {
            Color text = normalColor;
            Color glow = new Color(.22f,.16f,.05f,1f);
            if (eliminated) { text = new Color(.55f,.50f,.42f,.38f); glow = Color.black; }
            else if (accused) { text = accusedColor; glow = new Color(.75f,.10f,.08f,1f); }
            else if (speaking) { text = speakingColor; glow = new Color(.95f,.65f,.15f,1f); }
            if (label != null) label.color = text;
            if (borderFrameRenderer != null && borderFrameRenderer.sharedMaterial != null) {
                if (frameBlock == null) frameBlock = new MaterialPropertyBlock();
                frameBlock.Clear();
                if (borderFrameRenderer.sharedMaterial.HasProperty(EmissionColorId))
                    frameBlock.SetColor(EmissionColorId,glow);
                borderFrameRenderer.SetPropertyBlock(frameBlock);
            }
        }
    }
}
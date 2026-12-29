using System;
using UnityEngine;

namespace SyndicateMafia.Client
{
    [DisallowMultipleComponent]
    public sealed class MafiaSeatAvatar : MonoBehaviour
    {
        public static event Action<int> SeatSelected;

        [Min(0)] public int PlayerId;
        [Min(0)] public int SeatIndex;
        public string DisplayName = "Guest";
        [SerializeField] private GameObject selectionGlow;
        [SerializeField] private GameObject fedoraRoot;
        [SerializeField] private GameObject eliminatedHood;
        [SerializeField] private Renderer microphoneIndicator;
        public bool IsAlive { get; private set; } = true;
        public bool IsMicrophoneOpen { get; private set; }
        private MaterialPropertyBlock microphonePropertyBlock;
        private NoirVisualController noirVisual;
        private NoirNameplateUI noirNameplate;
        private GameObject avatarVisualRoot;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public void Configure(int playerId, int seatIndex, string displayName,
            GameObject glow, GameObject fedora, GameObject hood, Renderer micIndicator)
        {
            PlayerId = playerId;
            SeatIndex = seatIndex;
            DisplayName = displayName;
            Transform visual = transform.Find("MobsterAvatar");
            avatarVisualRoot = visual != null ? visual.gameObject : null;
            selectionGlow = glow;
            fedoraRoot = fedora;
            eliminatedHood = hood;
            microphoneIndicator = micIndicator;
            SetSelected(false);
            SetMicrophoneOpen(false);
            SetEliminated(false);
        }

        /// <summary>Hides only the current POV character on this client, never in the shared scene asset.</summary>
        public void SetLocalFirstPerson(bool hideAvatar)
        {
            if (avatarVisualRoot == null)
            {
                Transform visual = transform.Find("MobsterAvatar");
                if (visual != null) avatarVisualRoot = visual.gameObject;
            }
            if (avatarVisualRoot != null && avatarVisualRoot.activeSelf == hideAvatar)
                avatarVisualRoot.SetActive(!hideAvatar);
        }

        public void SetSelected(bool selected)
        {
            if (selectionGlow != null) selectionGlow.SetActive(selected);
        }

        public void SetMicrophoneOpen(bool isOpen)
        {
            IsMicrophoneOpen = isOpen && IsAlive;
            ResolveNoirPresentation();
            if (noirVisual != null) noirVisual.SetSpeaking(IsMicrophoneOpen);
            if (noirNameplate != null) noirNameplate.SetSpeaking(IsMicrophoneOpen);
            if (microphoneIndicator == null) return;
            // Per-renderer overrides avoid creating/leaking material instances in Edit Mode.
            if (microphonePropertyBlock == null)
                microphonePropertyBlock = new MaterialPropertyBlock();

            microphoneIndicator.GetPropertyBlock(microphonePropertyBlock);
            Color indicatorColor = IsMicrophoneOpen
                ? new Color(0.10f, 0.72f, 0.30f)
                : new Color(0.62f, 0.055f, 0.045f);

            Material shared = microphoneIndicator.sharedMaterial;
            if (shared != null)
            {
                if (shared.HasProperty(ColorId))
                    microphonePropertyBlock.SetColor(ColorId, indicatorColor);
                if (shared.HasProperty(BaseColorId))
                    microphonePropertyBlock.SetColor(BaseColorId, indicatorColor);
                if (shared.HasProperty(EmissionColorId))
                    microphonePropertyBlock.SetColor(EmissionColorId, indicatorColor * (IsMicrophoneOpen ? 1.5f : 0.35f));
            }
            microphoneIndicator.SetPropertyBlock(microphonePropertyBlock);
        }

        public void SetEliminated(bool eliminated)
        {
            IsAlive = !eliminated;
            ResolveNoirPresentation();
            if (noirVisual != null) noirVisual.SetEliminated(eliminated);
            if (noirNameplate != null) noirNameplate.SetEliminated(eliminated);
            if (fedoraRoot != null) fedoraRoot.SetActive(!eliminated);
            if (eliminatedHood != null) eliminatedHood.SetActive(eliminated);
            if (eliminated) SetMicrophoneOpen(false);
        }

        private void ResolveNoirPresentation()
        {
            if (noirVisual == null) noirVisual = GetComponentInChildren<NoirVisualController>(true);
            if (noirNameplate == null) noirNameplate = GetComponentInChildren<NoirNameplateUI>(true);
        }

        private void OnMouseDown()
        {
            SeatSelected?.Invoke(PlayerId);
        }
    }
}
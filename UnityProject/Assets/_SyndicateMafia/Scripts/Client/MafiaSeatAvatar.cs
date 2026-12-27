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

        public void Configure(int playerId, int seatIndex, string displayName,
            GameObject glow, GameObject fedora, GameObject hood, Renderer micIndicator)
        {
            PlayerId = playerId;
            SeatIndex = seatIndex;
            DisplayName = displayName;
            selectionGlow = glow;
            fedoraRoot = fedora;
            eliminatedHood = hood;
            microphoneIndicator = micIndicator;
            SetSelected(false);
            SetMicrophoneOpen(false);
            SetEliminated(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectionGlow != null) selectionGlow.SetActive(selected);
        }

        public void SetMicrophoneOpen(bool isOpen)
        {
            IsMicrophoneOpen = isOpen && IsAlive;
            if (microphoneIndicator == null) return;
            var material = microphoneIndicator.material;
            material.color = IsMicrophoneOpen
                ? new Color(0.10f, 0.72f, 0.30f)
                : new Color(0.62f, 0.055f, 0.045f);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.color * (IsMicrophoneOpen ? 1.5f : 0.35f));
            }
        }

        public void SetEliminated(bool eliminated)
        {
            IsAlive = !eliminated;
            if (fedoraRoot != null) fedoraRoot.SetActive(!eliminated);
            if (eliminatedHood != null) eliminatedHood.SetActive(eliminated);
            if (eliminated) SetMicrophoneOpen(false);
        }

        private void OnMouseDown()
        {
            SeatSelected?.Invoke(PlayerId);
        }
    }
}
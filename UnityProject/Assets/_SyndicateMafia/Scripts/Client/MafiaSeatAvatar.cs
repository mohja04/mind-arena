using System;
using UnityEngine;

namespace SyndicateMafia.Client
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MafiaSeatAvatar : MonoBehaviour
    {
        public static event Action<int> SeatSelected;

        [Min(0)] public int PlayerId;
        [Min(0)] public int SeatIndex;
        public string DisplayName = "Guest";
        [SerializeField] private GameObject selectionGlow;

        public void Configure(int playerId, int seatIndex, string displayName, GameObject glow)
        {
            PlayerId = playerId;
            SeatIndex = seatIndex;
            DisplayName = displayName;
            selectionGlow = glow;
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectionGlow != null) selectionGlow.SetActive(selected);
        }

        private void OnMouseDown()
        {
            SeatSelected?.Invoke(PlayerId);
        }

        private void OnDestroy()
        {
            SeatSelected = null;
        }
    }
}
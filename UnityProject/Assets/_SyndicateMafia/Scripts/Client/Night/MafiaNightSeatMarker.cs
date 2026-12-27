using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SyndicateMafia.Client.Night
{
    [RequireComponent(typeof(Collider))]
    public sealed class MafiaNightSeatMarker : MonoBehaviour,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private GameObject allyAura;
        [SerializeField] private GameObject targetReticle;
        [SerializeField] private GameObject doctorProtection;
        [SerializeField] private GameObject hoverGlow;

        public int PlayerId { get; private set; }
        public event Action<int> Selected;
        private Collider hitCollider;

        private void Awake()
        {
            hitCollider = GetComponent<Collider>();
            ResetMarker();
        }

        public void Bind(int playerId, string displayName)
        {
            PlayerId = playerId;
            if (nameLabel != null) nameLabel.text = displayName ?? string.Empty;
        }

        public void SetSelectable(bool value)
        {
            if (hitCollider != null) hitCollider.enabled = value;
            if (!value && hoverGlow != null) hoverGlow.SetActive(false);
        }

        public void SetAlly(bool value) { if (allyAura != null) allyAura.SetActive(value); }
        public void SetTargeted(bool value) { if (targetReticle != null) targetReticle.SetActive(value); }
        public void SetProtected(bool value) { if (doctorProtection != null) doctorProtection.SetActive(value); }

        public void ResetMarker()
        {
            SetSelectable(false);
            SetAlly(false);
            SetTargeted(false);
            SetProtected(false);
            if (hoverGlow != null) hoverGlow.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (hitCollider != null && hitCollider.enabled) Selected?.Invoke(PlayerId);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (hitCollider != null && hitCollider.enabled && hoverGlow != null)
                hoverGlow.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (hoverGlow != null) hoverGlow.SetActive(false);
        }
    }
}
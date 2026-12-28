using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SyndicateMafia.Presentation
{
    /// <summary>
    /// Lightweight animated role-card reveal for the local HUD.
    /// Assign the card face/back and labels in the Inspector, then call Reveal().
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MafiaRoleCardReveal : MonoBehaviour
    {
        [Header("Card")]
        [SerializeField] private RectTransform card;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject cardBack;
        [SerializeField] private GameObject cardFace;

        [Header("Role text")]
        [SerializeField] private Text roleTitle;
        [SerializeField] private Text roleDescription;

        [Header("Animation")]
        [SerializeField, Min(0.05f)] private float revealDuration = 0.9f;
        [SerializeField, Min(0f)] private float hideDuration = 0.25f;
        [SerializeField] private AnimationCurve flipCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Coroutine animationRoutine;

        private void Awake()
        {
            if (card == null) card = transform as RectTransform;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            SetFaceVisible(false);
            canvasGroup.alpha = 0f;
            if (card != null) card.localScale = new Vector3(0.001f, 1f, 1f);
        }

        /// <summary>Reveals a private role card. Call only for the owning player.</summary>
        public void Reveal(string title, string description)
        {
            if (roleTitle != null) roleTitle.text = title ?? string.Empty;
            if (roleDescription != null) roleDescription.text = description ?? string.Empty;
            StartAnimation(AnimateReveal());
        }

        public void Hide()
        {
            StartAnimation(AnimateHide());
        }

        private void StartAnimation(IEnumerator routine)
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(routine);
        }

        private IEnumerator AnimateReveal()
        {
            SetFaceVisible(false);
            canvasGroup.alpha = 1f;
            float elapsed = 0f;
            float half = revealDuration * 0.5f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                float eased = flipCurve.Evaluate(t);
                if (card != null) card.localScale = new Vector3(Mathf.Lerp(0.001f, 1f, eased), 1f, 1f);
                yield return null;
            }

            SetFaceVisible(true);
            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                float eased = flipCurve.Evaluate(t);
                if (card != null) card.localScale = new Vector3(Mathf.Lerp(0.001f, 1f, 1f - eased), 1f, 1f);
                yield return null;
            }

            if (card != null) card.localScale = Vector3.one;
            animationRoutine = null;
        }

        private IEnumerator AnimateHide()
        {
            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < hideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / hideDuration));
                yield return null;
            }
            canvasGroup.alpha = 0f;
            if (card != null) card.localScale = new Vector3(0.001f, 1f, 1f);
            SetFaceVisible(false);
            animationRoutine = null;
        }

        private void SetFaceVisible(bool showFace)
        {
            if (cardBack != null) cardBack.SetActive(!showFace);
            if (cardFace != null) cardFace.SetActive(showFace);
        }
    }
}

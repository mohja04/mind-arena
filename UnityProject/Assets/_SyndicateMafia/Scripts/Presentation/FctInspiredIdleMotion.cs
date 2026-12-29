using UnityEngine;

namespace SyndicateMafia.Presentation
{
    /// <summary>
    /// Subtle stylized idle motion for seated characters: restrained breathing and head movement.
    /// Attach to the MobsterAvatar root. Does not alter networked transforms.
    /// </summary>
    public sealed class FctInspiredIdleMotion : MonoBehaviour
    {
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField, Range(0f, 0.04f)] private float breathingAmount = 0.012f;
        [SerializeField, Range(0f, 4f)] private float breathingSpeed = 1.15f;
        [SerializeField, Range(0f, 5f)] private float headTurnAmount = 1.8f;
        [SerializeField, Range(0f, 3f)] private float headTurnSpeed = 0.42f;

        private Vector3 torsoBaseScale;
        private Quaternion headBaseRotation;
        private float phase;

        private void Awake()
        {
            if (torso == null) torso = transform.Find("Mobster_Body");
            if (head == null) head = transform.Find("Mobster_Head");
            if (torso != null) torsoBaseScale = torso.localScale;
            if (head != null) headBaseRotation = head.localRotation;
            phase = Mathf.Abs(GetInstanceID() % 1000) * 0.0137f;
        }

        private void LateUpdate()
        {
            float t = Time.time + phase;
            if (torso != null)
            {
                float breath = 1f + Mathf.Sin(t * breathingSpeed) * breathingAmount;
                torso.localScale = new Vector3(torsoBaseScale.x * breath, torsoBaseScale.y * (1f + (breath - 1f) * 0.55f), torsoBaseScale.z * breath);
            }
            if (head != null)
            {
                float yaw = Mathf.Sin(t * headTurnSpeed) * headTurnAmount;
                float nod = Mathf.Sin(t * headTurnSpeed * 0.63f + 1.2f) * 0.65f;
                head.localRotation = headBaseRotation * Quaternion.Euler(nod, yaw, 0f);
            }
        }

        private void OnDisable()
        {
            if (torso != null) torso.localScale = torsoBaseScale;
            if (head != null) head.localRotation = headBaseRotation;
        }
    }
}

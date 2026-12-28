using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>State-driven cinematic camera with smooth damping and restrained handheld motion.</summary>
    [DisallowMultipleComponent]
    public sealed class CinematicCameraDirector : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private Transform overviewAnchor;
        [SerializeField] private Transform nightAnchor;
        [SerializeField] private Transform[] seatAnchors;
        [SerializeField, Min(0.1f)] private float positionSmoothTime = 0.65f;
        [SerializeField, Min(0.1f)] private float rotationSpeed = 3.5f;
        [SerializeField, Min(0f)] private float handheldAmplitude = 0.018f;
        [SerializeField, Min(0f)] private float handheldFrequency = 0.22f;

        private Transform target;
        private Vector3 velocity;
        private float noiseSeed;
        private Vector3 baseTargetPosition;

        private void Awake()
        {
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (overviewAnchor == null) overviewAnchor = FindAnchor("CamAnchor_WideTable");
            if (nightAnchor == null) nightAnchor = FindAnchor("CamAnchor_NightCeiling");
            if (seatAnchors == null || seatAnchors.Length == 0)
            {
                Transform group = FindAnchor("SeatFPV_Anchors");
                if (group != null)
                {
                    seatAnchors = new Transform[group.childCount];
                    for (int i = 0; i < group.childCount; i++) seatAnchors[i] = group.GetChild(i);
                }
            }
            target = overviewAnchor;
            noiseSeed = (GetInstanceID() & 2047) * 0.13f;
            if (sceneCamera != null && target != null)
                sceneCamera.transform.SetPositionAndRotation(target.position, target.rotation);
        }

        public void ShowOverview() { SetTarget(overviewAnchor); }
        public void ShowNight() { SetTarget(nightAnchor != null ? nightAnchor : overviewAnchor); }

        public void FocusSeat(int seatIndex)
        {
            if (seatAnchors == null || seatIndex < 0 || seatIndex >= seatAnchors.Length) return;
            SetTarget(seatAnchors[seatIndex]);
        }

        private void SetTarget(Transform next)
        {
            if (next == null || next == target) return;
            target = next;
        }

        private void LateUpdate()
        {
            if (sceneCamera == null || target == null) return;
            Transform cameraTransform = sceneCamera.transform;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, target.position, ref velocity, positionSmoothTime);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, target.rotation, 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
            if (handheldAmplitude > 0f)
            {
                float t = Time.time * Mathf.Max(0.01f, handheldFrequency) + noiseSeed;
                float x = (Mathf.PerlinNoise(t, noiseSeed) - 0.5f) * 2f;
                float y = (Mathf.PerlinNoise(noiseSeed, t) - 0.5f) * 2f;
                cameraTransform.position += cameraTransform.right * (x * handheldAmplitude) + cameraTransform.up * (y * handheldAmplitude * 0.55f);
            }
        }

        private Transform FindAnchor(string anchorName)
        {
            GameObject found = GameObject.Find(anchorName);
            return found != null ? found.transform : null;
        }
    }
}
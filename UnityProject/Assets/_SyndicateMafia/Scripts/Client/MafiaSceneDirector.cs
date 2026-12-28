using SyndicateMafia.Core;
using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>Moves the scene camera between wide, night and speaking-seat anchors.</summary>
    [DisallowMultipleComponent]
    public sealed class MafiaSceneDirector : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private Transform wideTableAnchor;
        [SerializeField] private Transform nightCeilingAnchor;
        [SerializeField, Min(0.1f)] private float transitionSpeed = 3.5f;

        private Transform target;
        private CinematicCameraDirector cinematicDirector;
        private MafiaGamePhase lastPhase = (MafiaGamePhase)(-1);
        private int lastSpeaker = int.MinValue;
        private int lastLocalSeat = int.MinValue;

        private void Awake()
        {
            cinematicDirector = GetComponent<CinematicCameraDirector>();
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (wideTableAnchor == null)
            {
                var found = GameObject.Find("CamAnchor_WideTable");
                if (found != null) wideTableAnchor = found.transform;
            }
            if (nightCeilingAnchor == null)
            {
                var found = GameObject.Find("CamAnchor_NightCeiling");
                if (found != null) nightCeilingAnchor = found.transform;
            }
            target = wideTableAnchor;
            if (sceneCamera != null && target != null)
            {
                sceneCamera.transform.SetPositionAndRotation(target.position, target.rotation);
            }
        }

        public void SetPhase(MafiaGamePhase phase, int activeSpeakerPlayerId, int localSeatIndex,
            int activeSpeakerSeatIndex)
        {
            if (phase == lastPhase && activeSpeakerPlayerId == lastSpeaker && localSeatIndex == lastLocalSeat)
                return;

            lastPhase = phase;
            lastSpeaker = activeSpeakerPlayerId;
            lastLocalSeat = localSeatIndex;

            if (cinematicDirector != null)
            {
                if (phase == MafiaGamePhase.Night) cinematicDirector.ShowNight();
                else if ((phase == MafiaGamePhase.IndividualTurns || phase == MafiaGamePhase.RoleReveal) &&
                         (phase == MafiaGamePhase.RoleReveal ? localSeatIndex : activeSpeakerSeatIndex) >= 0)
                    cinematicDirector.FocusSeat(phase == MafiaGamePhase.RoleReveal ? localSeatIndex : activeSpeakerSeatIndex);
                else cinematicDirector.ShowOverview();
                return;
            }

            if (phase == MafiaGamePhase.Night)
            {
                target = nightCeilingAnchor != null ? nightCeilingAnchor : wideTableAnchor;
                return;
            }

            if (phase == MafiaGamePhase.IndividualTurns && activeSpeakerSeatIndex >= 0)
            {
                target = FindSeatAnchor(activeSpeakerSeatIndex);
                if (target != null) return;
            }

            if (phase == MafiaGamePhase.RoleReveal && localSeatIndex >= 0)
            {
                target = FindSeatAnchor(localSeatIndex);
                if (target != null) return;
            }

            target = wideTableAnchor;
        }

        private Transform FindSeatAnchor(int seatIndex)
        {
            var anchors = GameObject.Find("SeatFPV_Anchors");
            if (anchors == null) return null;
            string expected = "Seat_" + seatIndex.ToString("00") + "_FPV";
            Transform found = anchors.transform.Find(expected);
            return found;
        }

        private void LateUpdate()
        {
            if (cinematicDirector != null) return;
            if (sceneCamera == null || target == null) return;
            float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, target.position, blend);
            sceneCamera.transform.rotation = Quaternion.Slerp(sceneCamera.transform.rotation, target.rotation, blend);
        }
    }
}

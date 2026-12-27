using System.Collections.Generic;
using SyndicateMafia.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SyndicateMafia.Client.Night
{
    /// <summary>
    /// Presentation/controller layer only. It never stores the room's complete role roster.
    /// The local role must come from a targeted server role-reveal message.
    /// All selected actions are requests; the authoritative server validates them.
    /// </summary>
    public sealed class MafiaNightPhaseController : MonoBehaviour
    {
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private Image tint;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text instruction;
        [SerializeField] private List<MafiaNightSeatMarker> seats = new List<MafiaNightSeatMarker>();

        private readonly Dictionary<int, MafiaNightSeatMarker> byPlayer =
            new Dictionary<int, MafiaNightSeatMarker>();

        private int localPlayerId;
        private MafiaRole localRole;
        private bool hasPrivateRole;
        private bool detectiveUsed;
        private bool nightActive;

        // Connect this event to the Fusion client RPC request adapter.
        public event System.Action<MafiaNightAction> ActionRequested;

        private static readonly Color MafiaTint = new Color(0.38f, 0.015f, 0.025f, 0.26f);
        private static readonly Color DoctorTint = new Color(0.38f, 0.25f, 0.04f, 0.20f);
        private static readonly Color DetectiveTint = new Color(0.025f, 0.12f, 0.34f, 0.24f);
        private static readonly Color CitizenTint = new Color(0.005f, 0.012f, 0.03f, 0.58f);

        private void Awake()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
            foreach (var seat in seats)
            {
                if (seat == null) continue;
                seat.Selected += OnSeatSelected;
                byPlayer[seat.PlayerId] = seat;
            }
        }

        private void OnDestroy()
        {
            foreach (var seat in seats)
                if (seat != null) seat.Selected -= OnSeatSelected;
        }

        /// <summary>Call after receiving this client's targeted role reveal from State Authority.</summary>
        public void SetPrivateRole(int playerId, MafiaRole role)
        {
            localPlayerId = playerId;
            localRole = role;
            hasPrivateRole = true;
        }

        /// <summary>Bind public roster data only. Never pass other players' secret roles here.</summary>
        public void BindPublicSeat(int playerId, string displayName, int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= seats.Count || seats[seatIndex] == null) return;
            var marker = seats[seatIndex];
            marker.Bind(playerId, displayName);
            byPlayer[playerId] = marker;
        }

        public void EnterNight()
        {
            nightActive = true;
            detectiveUsed = false;
            if (overlayRoot != null) overlayRoot.SetActive(true);
            foreach (var seat in seats) if (seat != null) seat.ResetMarker();

            if (!hasPrivateRole)
            {
                SetPrompt(CitizenTint, "NIGHT PHASE", "Waiting for secure role assignment.");
                return;
            }

            switch (localRole)
            {
                case MafiaRole.Mafia:
                case MafiaRole.Godfather:
                    SetPrompt(MafiaTint, "SYNDICATE", "Choose a living non-ally target.");
                    break;
                case MafiaRole.Doctor:
                    SetPrompt(DoctorTint, "DOCTOR", "Choose one living player to protect.");
                    break;
                case MafiaRole.Detective:
                    SetPrompt(DetectiveTint, "INVESTIGATION", "Select one living suspect to investigate.");
                    break;
                default:
                    SetPrompt(CitizenTint, "THE CITY SLEEPS", "Wait for dawn.");
                    break;
            }
        }

        public void ExitNight()
        {
            nightActive = false;
            if (overlayRoot != null) overlayRoot.SetActive(false);
            foreach (var seat in seats) if (seat != null) seat.ResetMarker();
        }

        public void SetSelectablePlayers(int[] allowedPlayerIds)
        {
            var allowed = new HashSet<int>(allowedPlayerIds ?? new int[0]);
            foreach (var pair in byPlayer)
                pair.Value.SetSelectable(nightActive && allowed.Contains(pair.Key));
        }

        // Called only from the targeted Detective result RPC.
        public void ShowPrivateInvestigationResult(bool isSyndicate)
        {
            if (localRole != MafiaRole.Detective || !detectiveUsed) return;
            SetInstruction(isSyndicate ? "MATCH: SYNDICATE" : "CLEAR: INNOCENT");
        }

        // Public cosmetic outcomes may be shown to all clients after server resolution.
        public void ShowPublicProtection(int protectedPlayerId)
        {
            foreach (var pair in byPlayer) pair.Value.SetProtected(pair.Key == protectedPlayerId);
        }

        private void OnSeatSelected(int targetPlayerId)
        {
            if (!nightActive || !hasPrivateRole) return;

            NightActionType type;
            switch (localRole)
            {
                case MafiaRole.Mafia:
                case MafiaRole.Godfather: type = NightActionType.Assassinate; break;
                case MafiaRole.Doctor: type = NightActionType.Protect; break;
                case MafiaRole.Detective:
                    if (detectiveUsed) return;
                    detectiveUsed = true;
                    type = NightActionType.Investigate;
                    break;
                default: return;
            }

            if (targetPlayerId == localPlayerId && type == NightActionType.Investigate) return;
            ActionRequested?.Invoke(new MafiaNightAction(localPlayerId, targetPlayerId, type));
            if (type == NightActionType.Investigate)
                SetInstruction("Investigation submitted. Awaiting secure result...");
        }

        private void SetPrompt(Color color, string title, string body)
        {
            if (tint != null) tint.color = color;
            if (heading != null) heading.text = title;
            if (instruction != null) instruction.text = body;
        }

        private void SetInstruction(string value)
        {
            if (instruction != null) instruction.text = value;
        }
    }
}
#if PHOTON_FUSION
using System.Collections.Generic;
using Fusion;
using SyndicateMafia.Core;
using SyndicateMafia.Networking;
using UnityEngine;

namespace SyndicateMafia.Client
{
    /// <summary>Fusion-backed HUD. All actions are requests; State Authority validates them.</summary>
    public sealed class MafiaFusionHUD : MonoBehaviour
    {
        private MafiaFusionAuthority authority;
        private MafiaFusionRunnerBootstrap runnerBootstrap;
        private MafiaSceneDirector sceneDirector;
        private MafiaPlayerNetworkObject localPlayer;
        private MafiaPlayerNetworkObject[] networkPlayers = new MafiaPlayerNetworkObject[0];
        private MafiaSeatAvatar[] seatViews = new MafiaSeatAvatar[0];
        private readonly HashSet<int> syndicatePlayerIds = new HashSet<int>();
        private int selectedPlayerId = -1;
        private string privateInvestigationMessage = string.Empty;
        private float nextRosterRefresh;
        private float roleRevealStartedAt = -1f;
        private MafiaGamePhase previousPhase = MafiaGamePhase.Lobby;
        private GUIStyle panel, title, body, muted, action;
        private Texture2D panelTexture, actionTexture;
        private bool stylesReady;

        private void OnEnable()
        {
            MafiaSeatAvatar.SeatSelected += OnSeatSelected;
            RefreshObjects();
        }

        private void OnDisable()
        {
            MafiaSeatAvatar.SeatSelected -= OnSeatSelected;
            if (localPlayer != null)
            {
                localPlayer.InvestigationResultReceived -= OnInvestigationResult;
                localPlayer.MafiaTeamSelectionReceived -= OnMafiaTeamSelection;
                localPlayer.SyndicateTeammateReceived -= OnSyndicateTeammate;
            }
            localPlayer = null;
            syndicatePlayerIds.Clear();
        }

        private void Update()
        {
            if (Time.time >= nextRosterRefresh) RefreshObjects();
            if (authority != null && localPlayer != null)
            {
                SyncPublicSeatPresentation();
                if (sceneDirector != null)
                    sceneDirector.SetPhase(authority.CurrentPhase, authority.ActiveSpeakerPlayerId,
                        localPlayer.PublicSeatIndex, FindSeatIndexByPlayerId(authority.ActiveSpeakerPlayerId));
                if (authority.CurrentPhase != previousPhase)
                {
                    if (authority.CurrentPhase == MafiaGamePhase.RoleReveal)
                        roleRevealStartedAt = Time.time;
                    if (authority.CurrentPhase == MafiaGamePhase.Night)
                        privateInvestigationMessage = string.Empty;
                    previousPhase = authority.CurrentPhase;
                }
            }
        }

        private void RefreshObjects()
        {
            MafiaPlayerNetworkObject previousLocalPlayer = localPlayer;
            authority = FindObjectOfType<MafiaFusionAuthority>();
            runnerBootstrap = FindObjectOfType<MafiaFusionRunnerBootstrap>();
            sceneDirector = FindObjectOfType<MafiaSceneDirector>();
            networkPlayers = FindObjectsOfType<MafiaPlayerNetworkObject>();
            seatViews = FindObjectsOfType<MafiaSeatAvatar>();

            MafiaPlayerNetworkObject discoveredLocalPlayer = null;
            foreach (var player in networkPlayers)
            {
                if (player != null && player.HasInputAuthority)
                {
                    discoveredLocalPlayer = player;
                    break;
                }
            }

            // Do not clear private teammate identities on the periodic roster refresh.
            // The server sends those owner-only RPCs once when roles are assigned.
            if (discoveredLocalPlayer != previousLocalPlayer)
            {
                if (previousLocalPlayer != null)
                {
                    previousLocalPlayer.InvestigationResultReceived -= OnInvestigationResult;
                    previousLocalPlayer.MafiaTeamSelectionReceived -= OnMafiaTeamSelection;
                    previousLocalPlayer.SyndicateTeammateReceived -= OnSyndicateTeammate;
                }

                syndicatePlayerIds.Clear();
                localPlayer = discoveredLocalPlayer;
                if (localPlayer != null)
                {
                    localPlayer.InvestigationResultReceived += OnInvestigationResult;
                    localPlayer.MafiaTeamSelectionReceived += OnMafiaTeamSelection;
                    localPlayer.SyndicateTeammateReceived += OnSyndicateTeammate;
                }
            }
            else
            {
                localPlayer = discoveredLocalPlayer;
            }

            if (localPlayer != null && localPlayer.HasPrivateRole &&
                (localPlayer.PrivateRole == MafiaRole.Mafia || localPlayer.PrivateRole == MafiaRole.Godfather))
                syndicatePlayerIds.Add(localPlayer.PublicPlayerId);

            nextRosterRefresh = Time.time + 1f;
        }

        private void OnInvestigationResult(bool isSyndicate)
        {
            privateInvestigationMessage = isSyndicate ? "INVESTIGATION: SYNDICATE" : "INVESTIGATION: INNOCENT";
        }

        private void OnMafiaTeamSelection(int actorId, int targetId)
        {
            selectedPlayerId = targetId;
        }

        private void OnSyndicateTeammate(int playerId)
        {
            if (playerId > 0) syndicatePlayerIds.Add(playerId);
        }

        private void SyncPublicSeatPresentation()
        {
            foreach (var networkPlayer in networkPlayers)
            {
                if (networkPlayer == null) continue;
                MafiaSeatAvatar view = FindSeat(networkPlayer.PublicSeatIndex);
                if (view == null) continue;
                view.PlayerId = networkPlayer.PublicPlayerId;
                view.SetEliminated(!networkPlayer.IsAlive);
            }

            foreach (var view in seatViews)
            {
                if (view == null) continue;
                bool firstPersonSeat =
                    (authority.CurrentPhase == MafiaGamePhase.RoleReveal && view.SeatIndex == localPlayer.PublicSeatIndex) ||
                    (authority.CurrentPhase == MafiaGamePhase.IndividualTurns && view.PlayerId == authority.ActiveSpeakerPlayerId);
                view.SetLocalFirstPerson(firstPersonSeat);

                bool open = false;
                if (view.IsAlive)
                {
                    switch (authority.CurrentPhase)
                    {
                        case MafiaGamePhase.IndividualTurns:
                            open = view.PlayerId == authority.ActiveSpeakerPlayerId;
                            break;
                        case MafiaGamePhase.GroupDebate:
                            open = true;
                            break;
                        case MafiaGamePhase.Night:
                            // Syndicate identities are owner-targeted. Only Syndicate clients
                            // receive this set, so their night microphone lamps remain private.
                            open = syndicatePlayerIds.Contains(view.PlayerId);
                            break;
                    }
                }
                view.SetMicrophoneOpen(open);
            }
        }

        private int FindSeatIndexByPlayerId(int playerId)
        {
            if (playerId <= 0) return -1;
            foreach (var player in networkPlayers)
                if (player != null && player.PublicPlayerId == playerId)
                    return player.PublicSeatIndex;
            return -1;
        }

        private MafiaSeatAvatar FindSeat(int seatIndex)
        {
            foreach (var view in seatViews)
                if (view != null && view.SeatIndex == seatIndex) return view;
            return null;
        }

        private MafiaSeatAvatar FindSeatByPlayerId(int playerId)
        {
            foreach (var view in seatViews)
                if (view != null && view.PlayerId == playerId) return view;
            return null;
        }

        private void OnSeatSelected(int playerId)
        {
            selectedPlayerId = playerId;
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            panelTexture = MakeTexture(new Color(0.025f, 0.033f, 0.048f, 0.95f));
            actionTexture = MakeTexture(new Color(0.48f, 0.30f, 0.10f, 0.98f));
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(16, 16, 12, 12), normal = { background = panelTexture, textColor = Color.white } };
            title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.91f, 0.76f, 0.49f) } };
            body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, normal = { textColor = new Color(0.91f, 0.89f, 0.82f) } };
            muted = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.65f, 0.67f, 0.70f) } };
            action = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, fixedHeight = 38, normal = { background = actionTexture, textColor = Color.white }, hover = { background = actionTexture, textColor = Color.white } };
            stylesReady = true;
        }

        private static Texture2D MakeTexture(Color color)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, color);
            t.Apply();
            return t;
        }

        private void OnGUI()
        {
            // During Lobby the new UGUI dashboard replaces this legacy IMGUI panel.
            if (FindObjectOfType<MafiaOperationsDashboard>() != null &&
                (authority == null || authority.CurrentPhase == MafiaGamePhase.Lobby))
                return;

            EnsureStyles();
            float width = Mathf.Min(430f, Screen.width - 36f);
            float x = 18f;
            float y = Screen.height - 174f;
            GUI.Box(new Rect(x, y, width, 156f), GUIContent.none, panel);

            if (authority == null || localPlayer == null)
            {
                GUI.Label(new Rect(x + 18, y + 14, width - 36, 28), "THE SYNDICATE", title);
                GUI.Label(new Rect(x + 18, y + 50, width - 36, 42),
                    "Waiting for Fusion NetworkRunner, State Authority and your player object.", body);
                GUI.Label(new Rect(x + 18, y + 112, width - 36, 20), "NETWORK SESSION NOT READY", muted);
                return;
            }

            GUI.Label(new Rect(x + 18, y + 12, width - 36, 28), PhaseLabel(authority.CurrentPhase), title);
            string role = localPlayer.HasPrivateRole ? localPlayer.PrivateRole.ToString().ToUpperInvariant() : "ASSIGNING ROLE";
            GUI.Label(new Rect(x + 18, y + 42, width - 36, 22), "YOUR ROLE  •  " + role, body);
            string selected = selectedPlayerId > 0 ? "Selected seat: " + selectedPlayerId : "Click a seated character to select a target.";
            if (authority.CurrentPhase == MafiaGamePhase.Voting && authority.VotingClosed && selectedPlayerId > 0)
            {
                var selectedSeat = FindSeatByPlayerId(selectedPlayerId);
                if (selectedSeat != null) selected += "  •  final tally: " + authority.GetPublicVoteTally(selectedSeat.SeatIndex);
            }
            GUI.Label(new Rect(x + 18, y + 68, width - 36, 20), selected, muted);
            string subStatus = authority.CurrentPhase == MafiaGamePhase.Voting
                ? (authority.VotingClosed ? "FINAL SKIP VOTES: " + authority.SkipVoteTally : "BALLOTS SEALED • TOTALS REVEAL WHEN VOTING CLOSES")
                : (privateInvestigationMessage.Length > 0 ? privateInvestigationMessage : "MIC POLICY ONLY • AGORA NOT CONNECTED");
            GUI.Label(new Rect(x + 18, y + 86, width - 36, 16), subStatus, muted);

            float buttonX = x + 18;
            float buttonY = y + 104;
            if (authority.CurrentPhase == MafiaGamePhase.Night && localPlayer.HasPrivateRole)
            {
                int actionValue = NightActionFor(localPlayer.PrivateRole);
                if (actionValue > 0 && selectedPlayerId > 0 &&
                    GUI.Button(new Rect(buttonX, buttonY, width - 36, 38), "CONFIRM NIGHT ACTION", action))
                    authority.RPC_SubmitNightAction(selectedPlayerId, actionValue);
                else if (actionValue == 0)
                    GUI.Label(new Rect(buttonX, buttonY + 8, width - 36, 22), "The city sleeps. Wait for dawn.", muted);
            }
            else if (authority.CurrentPhase == MafiaGamePhase.Lobby)
            {
                if (authority.Object.HasStateAuthority)
                {
                    int readyCount = 0;
                    foreach (var player in networkPlayers) if (player != null && player.IsReady) readyCount++;
                    GUI.Label(new Rect(buttonX, buttonY - 18, width - 36, 18), "PLAYERS: " + networkPlayers.Length + " / " + (runnerBootstrap != null ? runnerBootstrap.MaxPlayers : MafiaRoomSettings.MaximumPlayers) + "  •  READY: " + readyCount + "  •  MIN: " + MafiaRoomSettings.MinimumPlayers, muted);
                    float halfWidth = (width - 44) * 0.5f;
                    string readyLabel = localPlayer.IsReady ? "CANCEL READY" : "I'M READY";
                    if (GUI.Button(new Rect(buttonX, buttonY, halfWidth, 38), readyLabel, action))
                        authority.RPC_SetReady(!localPlayer.IsReady);
                    bool canStart = networkPlayers.Length >= MafiaRoomSettings.MinimumPlayers && readyCount == networkPlayers.Length;
                    GUI.enabled = canStart;
                    if (GUI.Button(new Rect(buttonX + halfWidth + 8, buttonY, halfWidth, 38), "START MATCH", action))
                        authority.ServerStartMatch();
                    GUI.enabled = true;
                }
                else
                {
                    string readyText = localPlayer.IsReady ? "YOU ARE READY • WAITING FOR HOST" : "MARK READY TO JOIN THE MATCH";
                    if (GUI.Button(new Rect(buttonX, buttonY, width - 36, 38), localPlayer.IsReady ? "CANCEL READY" : "I'M READY", action))
                        authority.RPC_SetReady(!localPlayer.IsReady);
                    GUI.Label(new Rect(buttonX, buttonY - 18, width - 36, 18), readyText, muted);
                }
            }
            else if (authority.CurrentPhase == MafiaGamePhase.Voting)
            {
                if (authority.VotingClosed)
                    GUI.Label(new Rect(buttonX, buttonY + 8, width - 36, 22), "BALLOT CLOSED • FINAL RESULTS", muted);
                else
                {
                    if (selectedPlayerId > 0 &&
                        GUI.Button(new Rect(buttonX, buttonY, (width - 48) * 0.66f, 38), "CAST VOTE", action))
                        authority.RPC_CastVote(selectedPlayerId);
                    if (GUI.Button(new Rect(buttonX + (width - 48) * 0.68f, buttonY, (width - 48) * 0.32f, 38), "SKIP", action))
                        authority.RPC_CastVote(-2);
                }
            }
            else if (authority.CurrentPhase == MafiaGamePhase.IndividualTurns)
            {
                GUI.Label(new Rect(buttonX, buttonY + 8, width - 36, 22),
                    "Speaking: player " + authority.ActiveSpeakerPlayerId + "  •  60 seconds", muted);
            }
            else if (authority.CurrentPhase == MafiaGamePhase.GameOver)
            {
                GUI.Label(new Rect(buttonX, buttonY + 8, width - 36, 22),
                    authority.GameWinnerValue == 1 ? "THE SYNDICATE WINS" : "THE TOWN WINS", body);
            }
            else
            {
                GUI.Label(new Rect(buttonX, buttonY + 8, width - 36, 22), "Follow the phase instructions and wait for your turn.", muted);
            }

            if (authority.CurrentPhase == MafiaGamePhase.RoleReveal && localPlayer.HasPrivateRole)
                DrawPrivateRoleCard();
        }

        private void DrawPrivateRoleCard()
        {
            float progress = roleRevealStartedAt < 0f ? 0f : Mathf.Clamp01((Time.time - roleRevealStartedAt) / 0.7f);
            float flipScale = Mathf.Max(0.035f, Mathf.SmoothStep(0.035f, 1f, progress));
            Matrix4x4 oldMatrix = GUI.matrix;
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.48f);
            GUI.matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(flipScale, 1f, 1f)) *
                         Matrix4x4.TRS(-center, Quaternion.identity, Vector3.one);

            Rect card = new Rect(center.x - 178f, center.y - 225f, 356f, 450f);
            GUI.Box(card, GUIContent.none, panel);
            GUI.Label(new Rect(card.x + 28, card.y + 28, 300, 24), "THE SYNDICATE  •  CLASSIFIED", muted);
            GUI.Label(new Rect(card.x + 28, card.y + 100, 300, 54),
                localPlayer.PrivateRole.ToString().ToUpperInvariant(), title);
            GUI.Label(new Rect(card.x + 28, card.y + 168, 300, 92), RoleDescription(localPlayer.PrivateRole), body);
            GUI.Label(new Rect(card.x + 28, card.y + 400, 300, 20), "KEEP THIS CARD SECRET", muted);
            GUI.matrix = oldMatrix;
        }

        private static string RoleDescription(MafiaRole role)
        {
            switch (role)
            {
                case MafiaRole.Godfather: return "You lead the Syndicate. Coordinate the night and stay hidden.";
                case MafiaRole.Mafia: return "You are part of the Syndicate. Agree on one target after dark.";
                case MafiaRole.Doctor: return "Protect one living player each night. Your choice can save the table.";
                case MafiaRole.Detective: return "Investigate one player each night. Your result is private.";
                default: return "You are a Citizen. Read the room, find the Syndicate and survive the vote.";
            }
        }

        private static int NightActionFor(MafiaRole role)
        {
            switch (role)
            {
                case MafiaRole.Mafia:
                case MafiaRole.Godfather: return (int)NightActionType.Assassinate;
                case MafiaRole.Doctor: return (int)NightActionType.Protect;
                case MafiaRole.Detective: return (int)NightActionType.Investigate;
                default: return 0;
            }
        }

        private static string PhaseLabel(MafiaGamePhase phase)
        {
            switch (phase)
            {
                case MafiaGamePhase.Lobby: return "PRIVATE LOBBY";
                case MafiaGamePhase.RoleReveal: return "YOUR SECRET ROLE";
                case MafiaGamePhase.Night: return "THE CITY SLEEPS";
                case MafiaGamePhase.IndividualTurns: return "INDIVIDUAL TURN";
                case MafiaGamePhase.GroupDebate: return "OPEN DEBATE";
                case MafiaGamePhase.Voting: return "VOTING";
                default: return "GAME OVER";
            }
        }
    }
}
#endif
#if PHOTON_FUSION
using System.Collections.Generic;
using Photon.Fusion;
using SyndicateMafia.Core;
using SyndicateMafia.Server;
using UnityEngine;

namespace SyndicateMafia.Networking
{
    /// <summary>
    /// Fusion 2 State Authority adapter. Add this component to a scene NetworkObject.
    /// Assign player NetworkObjects and register roles on the server after authenticated join.
    /// Secret roles/rules are deliberately held in ordinary server memory, never [Networked].
    /// </summary>
    public sealed class MafiaFusionAuthority : NetworkBehaviour
    {
        [Networked] public int CurrentPhaseValue { get; set; }
        [Networked] public TickTimer PhaseTimer { get; set; }
        [Networked] public int ActiveSpeakerPlayerId { get; set; }
        [Networked] public NetworkBool NightResolved { get; set; }

        private readonly Dictionary<PlayerRef, int> playerIds = new Dictionary<PlayerRef, int>();
        private readonly Dictionary<int, MafiaPlayerNetworkObject> playerObjects =
            new Dictionary<int, MafiaPlayerNetworkObject>();
        private readonly Dictionary<int, MafiaRole> serverRoles = new Dictionary<int, MafiaRole>();
        private readonly HashSet<int> alivePlayers = new HashSet<int>();
        private NightPhaseRules nightRules;
        private MafiaRoomSettings settings;

        public MafiaGamePhase CurrentPhase => (MafiaGamePhase)CurrentPhaseValue;

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                CurrentPhaseValue = (int)MafiaGamePhase.Lobby;
                ActiveSpeakerPlayerId = -1;
                NightResolved = false;
            }
        }

        /// <summary>Call only on State Authority after validating the authenticated Fusion player.</summary>
        public bool ServerRegisterPlayer(PlayerRef player, int playerId, MafiaRole role,
            MafiaPlayerNetworkObject playerObject)
        {
            if (!Object.HasStateAuthority || playerId <= 0 || playerObject == null)
                return false;
            if (playerIds.ContainsKey(player) || playerObjects.ContainsKey(playerId))
                return false;

            playerIds.Add(player, playerId);
            playerObjects.Add(playerId, playerObject);
            serverRoles.Add(playerId, role);
            alivePlayers.Add(playerId);
            if (nightRules == null) nightRules = new NightPhaseRules();
            nightRules.RegisterPlayer(playerId, role);
            playerObject.ServerSendPrivateRole(role);
            return true;
        }

        public bool ServerStartNight()
        {
            if (!Object.HasStateAuthority || alivePlayers.Count < 3) return false;
            nightRules.ResetForNextNight();
            CurrentPhaseValue = (int)MafiaGamePhase.Night;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, settings != null ? settings.NightSeconds : 30);
            ActiveSpeakerPlayerId = -1;
            NightResolved = false;
            return true;
        }

        public void ServerSetSettings(MafiaRoomSettings value)
        {
            if (!Object.HasStateAuthority || value == null || !value.IsValid(out _)) return;
            settings = value;
        }

        /// <summary>Client request. Sender identity comes from Fusion RpcInfo, never client arguments.</summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RPC_SubmitNightAction(int targetPlayerId, int actionValue, RpcInfo info = default)
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Night) return;
            if (!playerIds.TryGetValue(info.Source, out int actorId)) return;
            if (actionValue < (int)NightActionType.Assassinate ||
                actionValue > (int)NightActionType.Investigate) return;
            if (!alivePlayers.Contains(actorId) || !alivePlayers.Contains(targetPlayerId)) return;

            var action = (NightActionType)actionValue;
            if (!nightRules.TrySubmit(actorId, targetPlayerId, action, out _)) return;

            if (action == NightActionType.Investigate)
            {
                bool result = nightRules.GetInvestigationResultForDetective(actorId, targetPlayerId);
                if (playerObjects.TryGetValue(actorId, out var detectiveObject))
                    detectiveObject.ServerSendInvestigationResult(result);
            }

            if (action == NightActionType.Assassinate)
            {
                // Send coordination only to Syndicate InputAuthorities; never to the public room.
                foreach (var pair in playerObjects)
                {
                    if (serverRoles.TryGetValue(pair.Key, out var teammateRole) &&
                        (teammateRole == MafiaRole.Mafia || teammateRole == MafiaRole.Godfather))
                        pair.Value.ServerSendMafiaTeamSelection(actorId, targetPlayerId);
                }
            }

            // Never broadcast actor/target/action to all clients: that would reveal the actor's role.
        }

        public bool ServerResolveNight()
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Night || NightResolved)
                return false;

            int victim = nightRules.ResolveAssassinationTarget();
            if (victim > 0 && nightRules.ShouldEliminate(victim))
            {
                alivePlayers.Remove(victim);
                if (playerObjects.TryGetValue(victim, out var victimObject))
                    victimObject.IsAlive = false;
                nightRules.SetPlayerAlive(victim, false);
            }

            NightResolved = true;
            CurrentPhaseValue = (int)MafiaGamePhase.IndividualTurns;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner,
                settings != null ? settings.IndividualTurnSeconds : 30);
            return true;
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || !PhaseTimer.Expired(Runner)) return;
            if (CurrentPhase == MafiaGamePhase.Night)
                ServerResolveNight();
        }
    }
}
#endif

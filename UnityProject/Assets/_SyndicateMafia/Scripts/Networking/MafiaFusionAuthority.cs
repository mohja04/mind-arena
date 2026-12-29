#if PHOTON_FUSION
using System.Collections.Generic;
using Fusion;
using SyndicateMafia.Core;
using SyndicateMafia.Server;
using UnityEngine;

namespace SyndicateMafia.Networking
{
    /// <summary>Fusion State Authority owns all public transitions and all secret game rules.</summary>
    public sealed class MafiaFusionAuthority : NetworkBehaviour
    {
        [Networked] public int CurrentPhaseValue { get; set; }
        [Networked] public TickTimer PhaseTimer { get; set; }
        [Networked] public int ActiveSpeakerPlayerId { get; set; }
        [Networked] public NetworkBool NightResolved { get; set; }
        [Networked] public NetworkBool VotingClosed { get; set; }
        [Networked] public int GameWinnerValue { get; set; } // 0 none, 1 Syndicate, 2 Town
        [Networked] public int VoteTally0 { get; set; }
        [Networked] public int VoteTally1 { get; set; }
        [Networked] public int VoteTally2 { get; set; }
        [Networked] public int VoteTally3 { get; set; }
        [Networked] public int VoteTally4 { get; set; }
        [Networked] public int VoteTally5 { get; set; }
        [Networked] public int VoteTally6 { get; set; }
        [Networked] public int VoteTally7 { get; set; }
        [Networked] public int VoteTally8 { get; set; }
        [Networked] public int VoteTally9 { get; set; }
        [Networked] public int VoteTally10 { get; set; }
        [Networked] public int VoteTally11 { get; set; }
        [Networked] public int VoteTally12 { get; set; }
        [Networked] public int VoteTally13 { get; set; }
        [Networked] public int VoteTally14 { get; set; }
        [Networked] public int VoteTally15 { get; set; }
        [Networked] public int SkipVoteTally { get; set; }

        private readonly Dictionary<PlayerRef, int> playerIds = new Dictionary<PlayerRef, int>();
        private readonly Dictionary<int, MafiaPlayerNetworkObject> playerObjects = new Dictionary<int, MafiaPlayerNetworkObject>();
        private readonly Dictionary<int, MafiaRole> serverRoles = new Dictionary<int, MafiaRole>();
        private readonly Dictionary<int, int> seatByPlayer = new Dictionary<int, int>();
        private readonly HashSet<int> alivePlayers = new HashSet<int>();
        private NightPhaseRules nightRules;
        private MafiaVoteRules voteRules;
        private MafiaTurnRules turnRules;
        private MafiaRoomSettings settings;

        public MafiaGamePhase CurrentPhase => (MafiaGamePhase)CurrentPhaseValue;

        public int GetPublicVoteTally(int seatIndex)
        {
            switch (seatIndex)
            {
                case 0: return VoteTally0; case 1: return VoteTally1;
                case 2: return VoteTally2; case 3: return VoteTally3;
                case 4: return VoteTally4; case 5: return VoteTally5;
                case 6: return VoteTally6; case 7: return VoteTally7;
                case 8: return VoteTally8; case 9: return VoteTally9;
                case 10: return VoteTally10; case 11: return VoteTally11;
                case 12: return VoteTally12; case 13: return VoteTally13;
                case 14: return VoteTally14; case 15: return VoteTally15;
                default: return 0;
            }
        }



        public override void Spawned()
        {
            if (!Object.HasStateAuthority) return;
            CurrentPhaseValue = (int)MafiaGamePhase.Lobby;
            ActiveSpeakerPlayerId = -1;
            NightResolved = false;
            VotingClosed = false;
            GameWinnerValue = 0;
        }

        public bool ServerRegisterPlayer(PlayerRef player, int playerId, int seatIndex,
            MafiaPlayerNetworkObject playerObject)
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Lobby ||
                playerId <= 0 || seatIndex < 0 || seatIndex >= MafiaRoomSettings.MaximumPlayers || playerObject == null ||
                settings == null || playerIds.Count >= settings.MaxPlayers)
                return false;
            if (playerIds.ContainsKey(player) || playerObjects.ContainsKey(playerId) ||
                seatByPlayer.ContainsValue(seatIndex)) return false;

            playerIds.Add(player, playerId);
            playerObjects.Add(playerId, playerObject);
            seatByPlayer.Add(playerId, seatIndex);
            alivePlayers.Add(playerId);
            playerObject.ServerInitializePublicState(playerId, seatIndex);
            if (nightRules == null) nightRules = new NightPhaseRules();
            if (voteRules == null) voteRules = new MafiaVoteRules();
            if (turnRules == null) turnRules = new MafiaTurnRules();
            voteRules.RegisterPlayer(playerId, seatIndex);
            return true;
        }


        /// <summary>Call from trusted Fusion player-left handling, never from client UI.</summary>
        public void ServerUnregisterPlayer(PlayerRef player)
        {
            if (!Object.HasStateAuthority || !playerIds.TryGetValue(player, out int playerId)) return;
            playerIds.Remove(player);
            alivePlayers.Remove(playerId);
            playerObjects.Remove(playerId);
            serverRoles.Remove(playerId);
            seatByPlayer.Remove(playerId);
            if (nightRules != null) nightRules.RemovePlayer(playerId);
            if (voteRules != null) voteRules.RemovePlayer(playerId);
            if (turnRules != null) turnRules.Remove(playerId);
            if (ActiveSpeakerPlayerId == playerId)
            {
                ActiveSpeakerPlayerId = -1;
                if (CurrentPhase == MafiaGamePhase.IndividualTurns) StartNextIndividualTurn();
            }
            if (CurrentPhase == MafiaGamePhase.Voting && voteRules != null)
            {
                if (voteRules.AllAlivePlayersVoted())
                {
                    VotingClosed = true;
                    PublishVoteTallies();
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, 1.5f);
                }
            }
            if (CurrentPhase != MafiaGamePhase.Lobby && alivePlayers.Count > 0) CheckWin();
            else if (alivePlayers.Count == 0) FinishGame();
        }

        public void ServerSetSettings(MafiaRoomSettings value)
        {
            if (Object.HasStateAuthority && value != null && value.IsValid(out _))
                settings = value;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetReady(bool ready, RpcInfo info = default)
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Lobby ||
                !playerIds.TryGetValue(info.Source, out int playerId) ||
                !playerObjects.TryGetValue(playerId, out var playerObject) || playerObject == null) return;
            playerObject.IsReady = ready;
        }

        public bool ServerStartMatch()
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Lobby ||
                settings == null || !settings.IsValid(out _) || alivePlayers.Count < MafiaRoomSettings.MinimumPlayers ||
                alivePlayers.Count > settings.MaxPlayers) return false;
            foreach (int playerId in alivePlayers)
            {
                if (!playerObjects.TryGetValue(playerId, out var playerObject) || playerObject == null || !playerObject.IsReady)
                    return false;
            }
            AssignServerRoleDeck();
            GameWinnerValue = 0;
            CurrentPhaseValue = (int)MafiaGamePhase.RoleReveal;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, 5);
            return true;
        }


        private void AssignServerRoleDeck()
        {
            var orderedIds = new List<int>(alivePlayers);
            orderedIds.Sort((a, b) => seatByPlayer[a].CompareTo(seatByPlayer[b]));
            var deck = MafiaRoleDeckRules.CreateDeck(orderedIds.Count);
            nightRules = new NightPhaseRules();
            nightRules.SetGodfatherAppearsInnocent(settings.GodfatherAppearsInnocentToDetective);
            for (int i = 0; i < orderedIds.Count; i++)
            {
                int id = orderedIds[i];
                MafiaRole role = deck[i];
                serverRoles[id] = role;
                nightRules.RegisterPlayer(id, role);
                playerObjects[id].ServerSendPrivateRole(role);
            }

            // Syndicate identity is delivered only through owner-targeted RPCs.
            // No role or teammate list is written into replicated Networked properties.
            var syndicateIds = new List<int>();
            foreach (var entry in serverRoles)
                if (entry.Value == MafiaRole.Mafia || entry.Value == MafiaRole.Godfather)
                    syndicateIds.Add(entry.Key);

            foreach (int memberId in syndicateIds)
            {
                if (!playerObjects.TryGetValue(memberId, out var memberObject)) continue;
                foreach (int teammateId in syndicateIds)
                    memberObject.ServerSendSyndicateTeammate(teammateId);
            }
        }

        private void StartNight()
        {
            if (nightRules == null || alivePlayers.Count < 3) { FinishGame(); return; }
            nightRules.ResetForNextNight();
            CurrentPhaseValue = (int)MafiaGamePhase.Night;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, settings.NightSeconds);
            ActiveSpeakerPlayerId = -1;
            NightResolved = false;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SubmitNightAction(int targetPlayerId, int actionValue, RpcInfo info = default)
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Night ||
                !playerIds.TryGetValue(info.Source, out int actorId) ||
                actionValue < (int)NightActionType.Assassinate ||
                actionValue > (int)NightActionType.Investigate ||
                !alivePlayers.Contains(actorId) || !alivePlayers.Contains(targetPlayerId)) return;

            var action = (NightActionType)actionValue;
            if (!nightRules.TrySubmit(actorId, targetPlayerId, action, out _)) return;
            if (action == NightActionType.Investigate)
            {
                bool result = nightRules.GetInvestigationResultForDetective(actorId, targetPlayerId);
                if (playerObjects.TryGetValue(actorId, out var detectiveObject))
                    detectiveObject.ServerSendInvestigationResult(result);
            }
            else if (action == NightActionType.Assassinate)
            {
                foreach (var pair in playerObjects)
                    if (serverRoles.TryGetValue(pair.Key, out var r) &&
                        (r == MafiaRole.Mafia || r == MafiaRole.Godfather))
                        pair.Value.ServerSendMafiaTeamSelection(actorId, targetPlayerId);
            }
        }

        public bool ServerResolveNight()
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Night || NightResolved)
                return false;
            int victim = nightRules.ResolveAssassinationTarget();
            if (victim > 0 && nightRules.ShouldEliminate(victim)) EliminatePlayer(victim);
            NightResolved = true;
            if (CheckWin()) return true;
            BeginIndividualTurns();
            return true;
        }

        private void BeginIndividualTurns()
        {
            turnRules.Begin(alivePlayers, seatByPlayer);
            CurrentPhaseValue = (int)MafiaGamePhase.IndividualTurns;
            StartNextIndividualTurn();
        }

        private void StartNextIndividualTurn()
        {
            ActiveSpeakerPlayerId = turnRules.Next();
            if (ActiveSpeakerPlayerId > 0)
                PhaseTimer = TickTimer.CreateFromSeconds(Runner, settings.IndividualTurnSeconds);
            else
            {
                ActiveSpeakerPlayerId = -1;
                CurrentPhaseValue = (int)MafiaGamePhase.GroupDebate;
                PhaseTimer = TickTimer.CreateFromSeconds(Runner, settings.GroupDebateSeconds);
            }
        }

        public bool ServerStartVoting()
        {
            if (!Object.HasStateAuthority ||
                (CurrentPhase != MafiaGamePhase.GroupDebate && CurrentPhase != MafiaGamePhase.IndividualTurns))
                return false;
            ActiveSpeakerPlayerId = -1;
            voteRules.BeginVoting(settings.AllowSkipVote);
            VotingClosed = false;
            ClearVoteTallies();
            CurrentPhaseValue = (int)MafiaGamePhase.Voting;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, settings.VotingSeconds);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CastVote(int targetPlayerId, RpcInfo info = default)
        {
            if (!Object.HasStateAuthority || CurrentPhase != MafiaGamePhase.Voting ||
                !playerIds.TryGetValue(info.Source, out int voterId)) return;
            if (VotingClosed || !voteRules.TryCastVote(voterId, targetPlayerId, out _)) return;
            // Ballots stay secret while voting is open. Publish only the final aggregate.
            if (voteRules.AllAlivePlayersVoted())
            {
                VotingClosed = true;
                PublishVoteTallies();
                PhaseTimer = TickTimer.CreateFromSeconds(Runner, 1.5f);
            }
        }

        private void PublishVoteTallies()
        {
            int[] t = voteRules.GetPublicSeatTally();
            VoteTally0=t[0]; VoteTally1=t[1]; VoteTally2=t[2]; VoteTally3=t[3];
            VoteTally4=t[4]; VoteTally5=t[5]; VoteTally6=t[6]; VoteTally7=t[7];
            VoteTally8=t[8]; VoteTally9=t[9]; VoteTally10=t[10]; VoteTally11=t[11];
            VoteTally12=t[12]; VoteTally13=t[13]; VoteTally14=t[14]; VoteTally15=t[15];
            SkipVoteTally = voteRules.GetSkipCount();
        }

        private void ClearVoteTallies()
        {
            VoteTally0=VoteTally1=VoteTally2=VoteTally3=0;
            VoteTally4=VoteTally5=VoteTally6=VoteTally7=0;
            VoteTally8=VoteTally9=VoteTally10=VoteTally11=0;
            VoteTally12=VoteTally13=VoteTally14=VoteTally15=0;
            SkipVoteTally=0;
        }

        private void ResolveVoting()
        {
            VotingClosed = true;
            PublishVoteTallies();
            int eliminated = voteRules.Resolve();
            if (eliminated > 0) EliminatePlayer(eliminated);
            if (CheckWin()) return;
            StartNight();
        }

        private void EliminatePlayer(int playerId)
        {
            if (!alivePlayers.Remove(playerId)) return;
            nightRules.SetPlayerAlive(playerId, false);
            voteRules.SetPlayerAlive(playerId, false);
            if (playerObjects.TryGetValue(playerId, out var obj)) obj.IsAlive = false;
        }

        private bool CheckWin()
        {
            int syndicate = 0, town = 0;
            foreach (int id in alivePlayers)
            {
                if (serverRoles.TryGetValue(id, out var role) &&
                    (role == MafiaRole.Mafia || role == MafiaRole.Godfather)) syndicate++;
                else town++;
            }
            if (syndicate == 0) { GameWinnerValue = 2; FinishGame(); return true; }
            if (syndicate >= town) { GameWinnerValue = 1; FinishGame(); return true; }
            return false;
        }

        private void FinishGame()
        {
            ActiveSpeakerPlayerId = -1;
            CurrentPhaseValue = (int)MafiaGamePhase.GameOver;
            PhaseTimer = TickTimer.None;
        }

        /// <summary>Voice adapter must enforce this through trusted Agora tokens/server policy.</summary>
        public bool ServerMayPublishVoice(int playerId)
        {
            if (!alivePlayers.Contains(playerId)) return false;
            if (CurrentPhase == MafiaGamePhase.IndividualTurns)
                return playerId == ActiveSpeakerPlayerId;
            if (CurrentPhase == MafiaGamePhase.GroupDebate)
                return true;
            if (CurrentPhase == MafiaGamePhase.Night)
                return serverRoles.TryGetValue(playerId, out var role) &&
                    (role == MafiaRole.Mafia || role == MafiaRole.Godfather);
            return false;
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || !PhaseTimer.Expired(Runner)) return;
            switch (CurrentPhase)
            {
                case MafiaGamePhase.RoleReveal: StartNight(); break;
                case MafiaGamePhase.Night: ServerResolveNight(); break;
                case MafiaGamePhase.IndividualTurns: StartNextIndividualTurn(); break;
                case MafiaGamePhase.GroupDebate: ServerStartVoting(); break;
                case MafiaGamePhase.Voting: ResolveVoting(); break;
            }
        }
    }
}
#endif
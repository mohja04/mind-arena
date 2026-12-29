#if PHOTON_FUSION
using Fusion;
using SyndicateMafia.Core;
using UnityEngine;

namespace SyndicateMafia.Networking
{
    /// <summary>Public seat state plus private, targeted server-to-owner messages.</summary>
    public sealed class MafiaPlayerNetworkObject : NetworkBehaviour
    {
        [Networked] public int PublicPlayerId { get; set; }
        [Networked] public int PublicSeatIndex { get; set; }
        [Networked] public NetworkBool IsAlive { get; set; }
        [Networked] public NetworkBool IsReady { get; set; }

        public bool HasPrivateRole { get; private set; }
        public MafiaRole PrivateRole { get; private set; }

        public void ServerInitializePublicState(int playerId, int seatIndex)
        {
            if (!Object.HasStateAuthority) return;
            PublicPlayerId = playerId;
            PublicSeatIndex = seatIndex;
            IsAlive = true;
            IsReady = false;
        }

        public void ServerSendPrivateRole(MafiaRole role)
        {
            if (Object.HasStateAuthority) RPC_ReceivePrivateRole((int)role);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceivePrivateRole(int roleValue)
        {
            if (roleValue < (int)MafiaRole.Citizen || roleValue > (int)MafiaRole.Detective) return;
            PrivateRole = (MafiaRole)roleValue;
            HasPrivateRole = true;
        }

        public void ServerSendInvestigationResult(bool isSyndicate)
        {
            if (Object.HasStateAuthority) RPC_ReceiveInvestigationResult(isSyndicate);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceiveInvestigationResult(bool isSyndicate)
        {
            InvestigationResultReceived?.Invoke(isSyndicate);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceiveSyndicateTeammate(int playerId)
        {
            SyndicateTeammateReceived?.Invoke(playerId);
        }

        public void ServerSendSyndicateTeammate(int playerId)
        {
            if (Object.HasStateAuthority && playerId > 0)
                RPC_ReceiveSyndicateTeammate(playerId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceiveMafiaTeamSelection(int actorId, int targetId)
        {
            MafiaTeamSelectionReceived?.Invoke(actorId, targetId);
        }

        public void ServerSendMafiaTeamSelection(int actorId, int targetId)
        {
            if (Object.HasStateAuthority) RPC_ReceiveMafiaTeamSelection(actorId, targetId);
        }

        public event System.Action<bool> InvestigationResultReceived;
        public event System.Action<int, int> MafiaTeamSelectionReceived;
        public event System.Action<int> SyndicateTeammateReceived;
    }
}
#endif
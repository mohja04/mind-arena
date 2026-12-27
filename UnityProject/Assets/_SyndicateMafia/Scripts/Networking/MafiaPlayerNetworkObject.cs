#if PHOTON_FUSION
using Photon.Fusion;
using SyndicateMafia.Core;
using UnityEngine;

namespace SyndicateMafia.Networking
{
    /// <summary>
    /// Attach to each player's Fusion NetworkObject. The State Authority invokes private
    /// RPCs on the specific player's object, so role data is delivered only to its InputAuthority.
    /// </summary>
    public sealed class MafiaPlayerNetworkObject : NetworkBehaviour
    {
        [Networked] public int PublicPlayerId { get; set; }
        [Networked] public int PublicSeatIndex { get; set; }
        [Networked] public NetworkBool IsAlive { get; set; }

        // Local-only; set only by the targeted role RPC below.
        public bool HasPrivateRole { get; private set; }
        public MafiaRole PrivateRole { get; private set; }

        public void ServerSendPrivateRole(MafiaRole role)
        {
            if (!Object.HasStateAuthority) return;
            RPC_ReceivePrivateRole((int)role);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceivePrivateRole(int roleValue)
        {
            if (roleValue < (int)MafiaRole.Citizen || roleValue > (int)MafiaRole.Detective)
                return;
            PrivateRole = (MafiaRole)roleValue;
            HasPrivateRole = true;
        }

        public void ServerSendInvestigationResult(bool isSyndicate)
        {
            if (!Object.HasStateAuthority) return;
            RPC_ReceiveInvestigationResult(isSyndicate);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceiveInvestigationResult(bool isSyndicate)
        {
            InvestigationResultReceived?.Invoke(isSyndicate);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_ReceiveMafiaTeamSelection(int actorId, int targetId)
        {
            MafiaTeamSelectionReceived?.Invoke(actorId, targetId);
        }

        public void ServerSendMafiaTeamSelection(int actorId, int targetId)
        {
            if (!Object.HasStateAuthority) return;
            RPC_ReceiveMafiaTeamSelection(actorId, targetId);
        }

        public event System.Action<bool> InvestigationResultReceived;
        public event System.Action<int, int> MafiaTeamSelectionReceived;
    }
}
#endif

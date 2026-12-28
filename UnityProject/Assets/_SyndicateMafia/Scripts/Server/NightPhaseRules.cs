using System.Collections.Generic;
using SyndicateMafia.Core;

namespace SyndicateMafia.Server
{
    /// <summary>
    /// Authoritative night rules. This class has no Unity/UI dependencies and must only
    /// be called by Fusion State Authority (or a dedicated authoritative server).
    /// Do not replicate its role roster or investigation result to all clients.
    /// </summary>
    public sealed class NightPhaseRules
    {
        private readonly Dictionary<int, MafiaRole> roles = new Dictionary<int, MafiaRole>();
        private readonly HashSet<int> alive = new HashSet<int>();
        private readonly Dictionary<int, int> mafiaVotes = new Dictionary<int, int>();
        private readonly Dictionary<int, int> detectiveTargetByPlayer = new Dictionary<int, int>();
        private int protectedPlayerId = -1;
        private bool godfatherAppearsInnocent;

        public void SetGodfatherAppearsInnocent(bool value) => godfatherAppearsInnocent = value;

        public void RegisterPlayer(int playerId, MafiaRole role)
        {
            if (playerId <= 0) throw new System.ArgumentOutOfRangeException(nameof(playerId));
            roles[playerId] = role;
            alive.Add(playerId);
        }

        public void SetPlayerAlive(int playerId, bool isAlive)
        {
            if (!roles.ContainsKey(playerId)) return;
            if (isAlive) alive.Add(playerId); else alive.Remove(playerId);
        }

        public void RemovePlayer(int playerId)
        {
            roles.Remove(playerId);
            alive.Remove(playerId);
            mafiaVotes.Remove(playerId);
            detectiveTargetByPlayer.Remove(playerId);
            if (protectedPlayerId == playerId) protectedPlayerId = -1;
            var removeVotes = new List<int>();
            foreach (var vote in mafiaVotes)
                if (vote.Value == playerId) removeVotes.Add(vote.Key);
            foreach (int actor in removeVotes) mafiaVotes.Remove(actor);
        }

        public bool TrySubmit(int actorId, int targetId, NightActionType action,
            out string error)
        {
            error = null;
            if (!alive.Contains(actorId) || !alive.Contains(targetId))
            { error = "Actor and target must be alive."; return false; }
            if (!roles.TryGetValue(actorId, out var role))
            { error = "Unknown actor."; return false; }

            switch (action)
            {
                case NightActionType.Assassinate:
                    if (role != MafiaRole.Mafia && role != MafiaRole.Godfather)
                    { error = "Only Syndicate members may submit an assassination."; return false; }
                    if (IsSyndicate(targetId))
                    { error = "Cannot target a Syndicate teammate."; return false; }
                    mafiaVotes[actorId] = targetId;
                    return true;

                case NightActionType.Protect:
                    if (role != MafiaRole.Doctor)
                    { error = "Only the Doctor may protect."; return false; }
                    protectedPlayerId = targetId;
                    return true;

                case NightActionType.Investigate:
                    if (role != MafiaRole.Detective)
                    { error = "Only the Detective may investigate."; return false; }
                    if (actorId == targetId)
                    { error = "Cannot investigate yourself."; return false; }
                    if (detectiveTargetByPlayer.ContainsKey(actorId))
                    { error = "Investigation already used this night."; return false; }
                    detectiveTargetByPlayer.Add(actorId, targetId);
                    return true;

                default:
                    error = "Invalid night action.";
                    return false;
            }
        }

        // Call only after validating a Detective request. Return only to that player's targeted RPC.
        // The stored target prevents a client from probing arbitrary roles after one valid scan.
        public bool GetInvestigationResultForDetective(int detectiveId, int targetId)
        {
            if (!alive.Contains(detectiveId) ||
                !roles.TryGetValue(detectiveId, out var role) ||
                role != MafiaRole.Detective ||
                !detectiveTargetByPlayer.TryGetValue(detectiveId, out int authorizedTarget) ||
                authorizedTarget != targetId)
                throw new System.InvalidOperationException("No authorized investigation for this target.");

            if (godfatherAppearsInnocent && roles.TryGetValue(targetId, out var targetRole) &&
                targetRole == MafiaRole.Godfather) return false;
            return IsSyndicate(targetId);
        }

        public int ResolveAssassinationTarget()
        {
            var counts = new Dictionary<int, int>();
            foreach (var target in mafiaVotes.Values)
            {
                counts.TryGetValue(target, out int count);
                counts[target] = count + 1;
            }

            int winner = -1, highest = 0;
            bool tie = false;
            foreach (var pair in counts)
            {
                if (pair.Value > highest) { winner = pair.Key; highest = pair.Value; tie = false; }
                else if (pair.Value == highest) tie = true;
            }
            return tie ? -1 : winner;
        }

        public bool IsProtected(int playerId) => protectedPlayerId == playerId;
        public bool ShouldEliminate(int playerId) =>
            ResolveAssassinationTarget() == playerId && !IsProtected(playerId);

        public bool IsSyndicate(int playerId) =>
            roles.TryGetValue(playerId, out var role) &&
            (role == MafiaRole.Mafia || role == MafiaRole.Godfather);

        public void ResetForNextNight()
        {
            mafiaVotes.Clear();
            detectiveTargetByPlayer.Clear();
            protectedPlayerId = -1;
        }
    }
}
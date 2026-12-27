using System.Collections.Generic;
using SyndicateMafia.Core;

namespace SyndicateMafia.Server
{
    /// <summary>Server-only ballot storage. Individual voter choices are never replicated.</summary>
    public sealed class MafiaVoteRules
    {
        public const int SkipTarget = -2;
        private readonly HashSet<int> alive = new HashSet<int>();
        private readonly Dictionary<int, int> seatByPlayer = new Dictionary<int, int>();
        private readonly Dictionary<int, int> ballotByVoter = new Dictionary<int, int>();
        private bool allowSkip;

        public void RegisterPlayer(int playerId, int seatIndex)
        {
            if (playerId <= 0 || seatIndex < 0 || seatIndex >= 16)
                throw new System.ArgumentOutOfRangeException(nameof(playerId));
            seatByPlayer[playerId] = seatIndex;
            alive.Add(playerId);
        }

        public void SetPlayerAlive(int playerId, bool isAlive)
        {
            if (!seatByPlayer.ContainsKey(playerId)) return;
            if (isAlive) alive.Add(playerId);
            else { alive.Remove(playerId); ballotByVoter.Remove(playerId); }
        }

        public void RemovePlayer(int playerId)
        {
            alive.Remove(playerId);
            seatByPlayer.Remove(playerId);
            ballotByVoter.Remove(playerId);
            var remove = new List<int>();
            foreach (var ballot in ballotByVoter)
                if (ballot.Value == playerId) remove.Add(ballot.Key);
            foreach (int voter in remove) ballotByVoter.Remove(voter);
        }

        public void BeginVoting(bool canSkip)
        {
            allowSkip = canSkip;
            ballotByVoter.Clear();
        }

        public bool TryCastVote(int voterId, int targetPlayerId, out string error)
        {
            error = null;
            if (!alive.Contains(voterId)) { error = "Only living players may vote."; return false; }
            if (targetPlayerId == SkipTarget)
            {
                if (!allowSkip) { error = "Skipping is disabled."; return false; }
            }
            else if (!alive.Contains(targetPlayerId))
            {
                error = "Target must be a living player.";
                return false;
            }
            if (targetPlayerId == voterId) { error = "Self-voting is not allowed."; return false; }
            ballotByVoter[voterId] = targetPlayerId; // changing a vote replaces the previous ballot
            return true;
        }

        public bool AllAlivePlayersVoted()
        {
            return alive.Count > 0 && ballotByVoter.Count == alive.Count;
        }

        public int[] GetPublicSeatTally()
        {
            var tally = new int[16];
            foreach (var ballot in ballotByVoter)
            {
                if (ballot.Value == SkipTarget) continue;
                if (seatByPlayer.TryGetValue(ballot.Value, out int seat)) tally[seat]++;
            }
            return tally;
        }

        public int GetSkipCount()
        {
            int count = 0;
            foreach (var target in ballotByVoter.Values)
                if (target == SkipTarget) count++;
            return count;
        }

        /// <summary>Returns eliminated player ID; -1 means tie/no elimination/skip wins.</summary>
        public int Resolve()
        {
            if (ballotByVoter.Count == 0) return -1;
            var counts = new Dictionary<int, int>();
            foreach (int target in ballotByVoter.Values)
            {
                counts.TryGetValue(target, out int count);
                counts[target] = count + 1;
            }
            int winner = -1, high = 0;
            bool tie = false;
            foreach (var pair in counts)
            {
                if (pair.Value > high) { winner = pair.Key; high = pair.Value; tie = false; }
                else if (pair.Value == high) tie = true;
            }
            if (tie || winner == SkipTarget) return -1;
            return winner;
        }
    }
}
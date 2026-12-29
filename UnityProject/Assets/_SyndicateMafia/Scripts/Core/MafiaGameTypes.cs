using System;

namespace SyndicateMafia.Core
{
    public enum MafiaGamePhase { Lobby = 0, RoleReveal = 1, Night = 2, IndividualTurns = 3, GroupDebate = 4, Voting = 5, GameOver = 6 }
    public enum MafiaRole { Citizen = 0, Mafia = 1, Godfather = 2, Doctor = 3, Detective = 4 }
    public enum NightActionType { None = 0, Assassinate = 1, Protect = 2, Investigate = 3 }

    [Serializable]
    public sealed class MafiaRoomSettings
    {
        public const int MinimumPlayers = 7;
        public const int MaximumPlayers = 16;
        public int MaxPlayers = 8;
        public int IndividualTurnSeconds = 60;
        public int GroupDebateSeconds = 60;
        public int VotingSeconds = 30;
        public int NightSeconds = 30;
        public bool AllowSkipVote = true;
        public bool GodfatherAppearsInnocentToDetective = false;

        public bool IsValid(out string error)
        {
            if (MaxPlayers < MinimumPlayers || MaxPlayers > MaximumPlayers)
            { error = "Player count must be between 7 and 16."; return false; }
            if (IndividualTurnSeconds != 60 || GroupDebateSeconds < 15 || GroupDebateSeconds > 180 ||
                VotingSeconds < 10 || VotingSeconds > 120 || NightSeconds < 10 || NightSeconds > 90)
            { error = "Individual speaking turns must be exactly 60 seconds; other phase durations are outside permitted limits."; return false; }
            error = null;
            return true;
        }

        public bool CanStartMatch(int connectedPlayers, int readyPlayers, out string error)
        {
            if (!IsValid(out error)) return false;
            if (connectedPlayers < MinimumPlayers)
            { error = "At least 7 players are required to start."; return false; }
            if (connectedPlayers > MaxPlayers || connectedPlayers > MaximumPlayers)
            { error = "The room is above its configured capacity."; return false; }
            if (readyPlayers != connectedPlayers)
            { error = "Every connected player must be ready."; return false; }
            error = null;
            return true;
        }
    }

    public readonly struct MafiaNightAction
    {
        public readonly int ActorPlayerId;
        public readonly int TargetPlayerId;
        public readonly NightActionType Type;
        public MafiaNightAction(int actorPlayerId, int targetPlayerId, NightActionType type)
        { ActorPlayerId = actorPlayerId; TargetPlayerId = targetPlayerId; Type = type; }
    }
}
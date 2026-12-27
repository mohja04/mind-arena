using System;

namespace SyndicateMafia.Core
{
    public enum MafiaGamePhase
    {
        Lobby = 0,
        RoleReveal = 1,
        Night = 2,
        IndividualTurns = 3,
        GroupDebate = 4,
        Voting = 5,
        GameOver = 6
    }

    public enum MafiaRole
    {
        Citizen = 0,
        Mafia = 1,
        Godfather = 2,
        Doctor = 3,
        Detective = 4
    }

    public enum NightActionType
    {
        None = 0,
        Assassinate = 1,
        Protect = 2,
        Investigate = 3
    }

    [Serializable]
    public sealed class MafiaRoomSettings
    {
        public int MaxPlayers = 8;
        public int IndividualTurnSeconds = 30;
        public int GroupDebateSeconds = 60;
        public int VotingSeconds = 30;
        public int NightSeconds = 30;
        public bool AllowSkipVote = true;
        public bool GodfatherAppearsInnocentToDetective = false;

        public bool IsValid(out string error)
        {
            if (MaxPlayers < 6 || MaxPlayers > 16)
            {
                error = "Player count must be between 6 and 16.";
                return false;
            }

            if (IndividualTurnSeconds < 10 || IndividualTurnSeconds > 120 ||
                GroupDebateSeconds < 15 || GroupDebateSeconds > 180 ||
                VotingSeconds < 10 || VotingSeconds > 120 ||
                NightSeconds < 10 || NightSeconds > 90)
            {
                error = "Phase durations are outside the permitted limits.";
                return false;
            }

            error = null;
            return true;
        }
    }

    public readonly struct MafiaNightAction
    {
        public readonly int ActorSeat;
        public readonly int TargetSeat;
        public readonly NightActionType Type;

        public MafiaNightAction(int actorSeat, int targetSeat, NightActionType type)
        {
            ActorSeat = actorSeat;
            TargetSeat = targetSeat;
            Type = type;
        }
    }
}

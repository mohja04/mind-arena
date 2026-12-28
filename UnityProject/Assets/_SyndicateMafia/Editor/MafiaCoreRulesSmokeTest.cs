using System;
using System.Collections.Generic;
using SyndicateMafia.Core;
using SyndicateMafia.Server;
using UnityEditor;
using UnityEngine;

namespace SyndicateMafia.Editor
{
    public static class MafiaCoreRulesSmokeTest
    {
        [MenuItem("Syndicate Mafia/Run Core Rules Smoke Tests")]
        public static void Run()
        {
            TestRoleDeck();
            TestNightRules();
            TestVotingRules();
            TestTurnQueue();
            TestSettings();
            Debug.Log("PASS: Syndicate Mafia core rules smoke tests.");
        }

        private static void TestRoleDeck()
        {
            int[] counts = { 6, 8, 12, 16 };
            foreach (int playerCount in counts)
            {
                var deck = MafiaRoleDeckRules.CreateDeck(playerCount, 1930 + playerCount);
                var productionDeck = MafiaRoleDeckRules.CreateDeck(playerCount);
                Require(productionDeck.Count == playerCount, "Secure role deck size mismatch.");
                Require(Count(productionDeck, MafiaRole.Godfather) == 1, "Secure deck must contain one Godfather.");
                Require(Count(productionDeck, MafiaRole.Doctor) == 1, "Secure deck must contain one Doctor.");
                Require(Count(productionDeck, MafiaRole.Detective) == 1, "Secure deck must contain one Detective.");
                Require(deck.Count == playerCount, "Role deck size mismatch.");
                Require(Count(deck, MafiaRole.Godfather) == 1, "Expected exactly one Godfather.");
                Require(Count(deck, MafiaRole.Doctor) == 1, "Expected exactly one Doctor.");
                Require(Count(deck, MafiaRole.Detective) == 1, "Expected exactly one Detective.");
                int expectedMafia = playerCount <= 10 ? 1 : playerCount <= 13 ? 2 : 3;
                Require(Count(deck, MafiaRole.Mafia) == expectedMafia, "Mafia count mismatch.");
            }
        }

        private static int Count(List<MafiaRole> roles, MafiaRole target)
        {
            int count = 0;
            foreach (var role in roles) if (role == target) count++;
            return count;
        }

        private static void TestNightRules()
        {
            var rules = new NightPhaseRules();
            rules.RegisterPlayer(1, MafiaRole.Godfather);
            rules.RegisterPlayer(2, MafiaRole.Mafia);
            rules.RegisterPlayer(3, MafiaRole.Doctor);
            rules.RegisterPlayer(4, MafiaRole.Detective);
            rules.RegisterPlayer(5, MafiaRole.Citizen);
            rules.RegisterPlayer(6, MafiaRole.Citizen);

            Require(rules.TrySubmit(1, 5, NightActionType.Assassinate, out _), "Godfather assassination should be accepted.");
            Require(rules.TrySubmit(2, 5, NightActionType.Assassinate, out _), "Mafia assassination should be accepted.");
            Require(!rules.TrySubmit(2, 1, NightActionType.Assassinate, out _), "Syndicate-on-Syndicate targeting must fail.");
            Require(rules.TrySubmit(3, 5, NightActionType.Protect, out _), "Doctor protection should be accepted.");
            Require(rules.ResolveAssassinationTarget() == 5, "Mafia majority target mismatch.");
            Require(!rules.ShouldEliminate(5), "Doctor protection should block elimination.");
            Require(rules.TrySubmit(4, 5, NightActionType.Investigate, out _), "Detective's first scan should be accepted.");
            Require(!rules.TrySubmit(4, 6, NightActionType.Investigate, out _), "Detective must not scan twice in one night.");

            var godfatherRules = new NightPhaseRules();
            godfatherRules.SetGodfatherAppearsInnocent(true);
            godfatherRules.RegisterPlayer(1, MafiaRole.Godfather);
            godfatherRules.RegisterPlayer(4, MafiaRole.Detective);
            Require(godfatherRules.TrySubmit(4, 1, NightActionType.Investigate, out _), "Detective scan on Godfather should be accepted.");
            Require(!godfatherRules.GetInvestigationResultForDetective(4, 1), "Godfather should appear innocent when setting is enabled.");

            var tieRules = new NightPhaseRules();
            tieRules.RegisterPlayer(1, MafiaRole.Godfather);
            tieRules.RegisterPlayer(2, MafiaRole.Mafia);
            tieRules.RegisterPlayer(3, MafiaRole.Doctor);
            tieRules.RegisterPlayer(4, MafiaRole.Citizen);
            tieRules.RegisterPlayer(5, MafiaRole.Citizen);
            tieRules.RegisterPlayer(6, MafiaRole.Citizen);
            Require(tieRules.TrySubmit(1, 4, NightActionType.Assassinate, out _), "First Syndicate night vote should pass.");
            Require(tieRules.TrySubmit(2, 5, NightActionType.Assassinate, out _), "Second Syndicate night vote should pass.");
            Require(tieRules.ResolveAssassinationTarget() == -1, "A tied Syndicate target vote must result in no elimination.");
        }

        private static void TestVotingRules()
        {
            var rules = new MafiaVoteRules();
            for (int i = 1; i <= 6; i++) rules.RegisterPlayer(i, i - 1);
            rules.BeginVoting(true);
            Require(!rules.TryCastVote(1, 1, out _), "Self-voting must fail.");
            Require(!rules.TryCastVote(1, 99, out _), "Unknown target must fail.");
            Require(rules.TryCastVote(1, 2, out _), "First vote should pass.");
            Require(rules.TryCastVote(1, 3, out _), "Changing a vote should replace the ballot.");
            Require(rules.TryCastVote(2, 3, out _), "Vote should pass.");
            Require(rules.TryCastVote(3, MafiaVoteRules.SkipTarget, out _), "Skip vote should pass.");
            Require(rules.TryCastVote(4, MafiaVoteRules.SkipTarget, out _), "Second skip vote should pass.");
            Require(!rules.AllAlivePlayersVoted(), "Not all players have voted yet.");
            Require(rules.TryCastVote(5, 3, out _), "Vote should pass.");
            Require(rules.TryCastVote(6, 3, out _), "Vote should pass.");
            Require(rules.AllAlivePlayersVoted(), "All alive players should be marked as voted.");
            Require(rules.GetPublicSeatTally()[2] == 4, "Public aggregate tally is incorrect.");
            Require(rules.GetSkipCount() == 2, "Skip tally is incorrect.");
            Require(rules.Resolve() == 3, "Expected player 3 to be eliminated.");
            rules.SetPlayerAlive(3, false);
            Require(!rules.TryCastVote(3, 2, out _), "Eliminated player must not vote.");

            var tieRules = new MafiaVoteRules();
            for (int i = 1; i <= 4; i++) tieRules.RegisterPlayer(i, i - 1);
            tieRules.BeginVoting(false);
            Require(tieRules.TryCastVote(1, 2, out _), "Tie test ballot 1 should pass.");
            Require(tieRules.TryCastVote(2, 1, out _), "Tie test ballot 2 should pass.");
            Require(tieRules.TryCastVote(3, 2, out _), "Tie test ballot 3 should pass.");
            Require(tieRules.TryCastVote(4, 1, out _), "Tie test ballot 4 should pass.");
            Require(tieRules.Resolve() == -1, "A tied public vote must not eliminate a player.");
        }

        private static void TestTurnQueue()
        {
            var turns = new MafiaTurnRules();
            var seats = new Dictionary<int, int> { { 10, 2 }, { 20, 0 }, { 30, 1 } };
            turns.Begin(new[] { 10, 20, 30 }, seats);
            Require(turns.Next() == 20, "Turn order must follow seat index.");
            Require(turns.Next() == 30, "Second turn order mismatch.");
            turns.Remove(30);
            Require(turns.Next() == 10, "Removing a queued player should not skip the next speaker.");
            Require(turns.Next() == -1, "Turn queue should end after all living seats.");
        }

        private static void TestSettings()
        {
            var settings = new MafiaRoomSettings { MaxPlayers = 16, IndividualTurnSeconds = 60 };
            Require(settings.IsValid(out _), "Valid 60-second room settings were rejected.");
            settings.IndividualTurnSeconds = 59;
            Require(!settings.IsValid(out _), "Speaking duration must remain exactly 60 seconds.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("SMOKE TEST FAILED: " + message);
        }
    }
}
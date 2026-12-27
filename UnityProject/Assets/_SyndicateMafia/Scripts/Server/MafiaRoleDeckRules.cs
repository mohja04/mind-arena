using System;
using System.Collections.Generic;
using SyndicateMafia.Core;

namespace SyndicateMafia.Server
{
    /// <summary>Builds and shuffles a role deck on the trusted server only.</summary>
    public static class MafiaRoleDeckRules
    {
        public static List<MafiaRole> CreateDeck(int playerCount, int seed)
        {
            if (playerCount < 6 || playerCount > 16)
                throw new ArgumentOutOfRangeException(nameof(playerCount));

            int syndicateCount = playerCount <= 10 ? 2 : playerCount <= 13 ? 3 : 4;
            var deck = new List<MafiaRole>(playerCount) { MafiaRole.Godfather };
            for (int i = 1; i < syndicateCount; i++) deck.Add(MafiaRole.Mafia);
            deck.Add(MafiaRole.Doctor);
            deck.Add(MafiaRole.Detective);
            while (deck.Count < playerCount) deck.Add(MafiaRole.Citizen);

            var random = new Random(seed);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                MafiaRole temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }
            return deck;
        }
    }
}
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using SyndicateMafia.Core;

namespace SyndicateMafia.Server
{
    /// <summary>
    /// Creates role decks on the trusted server.
    /// Production shuffling uses a cryptographically secure random source.
    /// The seeded overload exists only for deterministic tests and replay fixtures.
    /// </summary>
    public static class MafiaRoleDeckRules
    {
        public static List<MafiaRole> CreateDeck(int playerCount)
        {
            var deck = BuildUnshuffledDeck(playerCount);
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                byte[] buffer = new byte[4];
                for (int i = deck.Count - 1; i > 0; i--)
                {
                    int j = NextSecureInt(random, buffer, i + 1);
                    Swap(deck, i, j);
                }
            }
            return deck;
        }

        /// <summary>Deterministic shuffle for tests only. Never use a client-provided seed in production.</summary>
        public static List<MafiaRole> CreateDeck(int playerCount, int seed)
        {
            var deck = BuildUnshuffledDeck(playerCount);
            var random = new Random(seed);
            for (int i = deck.Count - 1; i > 0; i--)
                Swap(deck, i, random.Next(i + 1));
            return deck;
        }

        private static List<MafiaRole> BuildUnshuffledDeck(int playerCount)
        {
            if (playerCount < MafiaRoomSettings.MinimumPlayers || playerCount > MafiaRoomSettings.MaximumPlayers)
                throw new ArgumentOutOfRangeException(nameof(playerCount), "Player count must be between 7 and 16.");

            int syndicateCount = playerCount <= 10 ? 2 : playerCount <= 13 ? 3 : 4;
            var deck = new List<MafiaRole>(playerCount) { MafiaRole.Godfather };
            for (int i = 1; i < syndicateCount; i++) deck.Add(MafiaRole.Mafia);
            deck.Add(MafiaRole.Doctor);
            deck.Add(MafiaRole.Detective);
            while (deck.Count < playerCount) deck.Add(MafiaRole.Citizen);
            return deck;
        }

        // Rejection sampling avoids modulo bias while remaining compatible with Unity's .NET Standard profile.
        private static int NextSecureInt(RandomNumberGenerator random, byte[] buffer, int exclusiveMax)
        {
            ulong range = 1UL << 32;
            ulong limit = range - (range % (uint)exclusiveMax);
            uint sample;
            do
            {
                random.GetBytes(buffer);
                sample = BitConverter.ToUInt32(buffer, 0);
            }
            while ((ulong)sample >= limit);

            return (int)(sample % (uint)exclusiveMax);
        }

        private static void Swap(List<MafiaRole> deck, int left, int right)
        {
            MafiaRole value = deck[left];
            deck[left] = deck[right];
            deck[right] = value;
        }
    }
}
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Middlearth.Domain
{
    [Serializable]
    public sealed class PlayerRecord
    {
        public string Name;
        public string LastClass;
        public int Wins;
        public int Losses;
        public int Draws;
    }

    [Serializable]
    public sealed class MatchRecord
    {
        public const int Draw = -1;

        public string PlayedAt;
        public string[] Names;
        public string[] Classes;
        public int[] Health;

        /// <summary>Side of the winner, or <see cref="Draw"/>.</summary>
        public int Winner;
    }

    /// <summary>Wins and losses of every player who ever finished a battle, and the history of those battles.</summary>
    [Serializable]
    public sealed class Records
    {
        public List<PlayerRecord> Players = new List<PlayerRecord>();
        public List<MatchRecord> Matches = new List<MatchRecord>();

        public IEnumerable<PlayerRecord> Ranking() => Players.OrderByDescending(p => p.Wins).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);

        public void Register(Battle battle, DateTime now)
        {
            if (battle.Outcome == BattleOutcome.InProgress)
            {
                return;
            }

            var winner = battle.Outcome == BattleOutcome.Draw ? MatchRecord.Draw : battle.Outcome == BattleOutcome.Side0Wins ? 0 : 1;
            var fighters = new[] { battle.FighterAt(0), battle.FighterAt(1) };
            for (var side = 0; side < 2; side++)
            {
                var player = PlayerNamed(fighters[side].Name);
                player.LastClass = fighters[side].Class.ToString();
                if (winner == MatchRecord.Draw)
                {
                    player.Draws++;
                }
                else if (winner == side)
                {
                    player.Wins++;
                }
                else
                {
                    player.Losses++;
                }
            }

            Matches.Add(new MatchRecord
            {
                PlayedAt = Stamp(now),
                Names = fighters.Select(f => f.Name).ToArray(),
                Classes = fighters.Select(f => f.Class.ToString()).ToArray(),
                Health = fighters.Select(f => f.Health).ToArray(),
                Winner = winner
            });
        }

        internal static string Stamp(DateTime moment) => moment.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);

        /// <summary>The moment written by <see cref="Stamp"/>, or null if the file was damaged.</summary>
        public static DateTime? When(string stamp) =>
            DateTime.TryParse(stamp, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var moment) ? moment : (DateTime?)null;

        private PlayerRecord PlayerNamed(string name)
        {
            var player = Players.Find(p => p.Name == name);
            if (player == null)
            {
                player = new PlayerRecord { Name = name };
                Players.Add(player);
            }

            return player;
        }
    }
}

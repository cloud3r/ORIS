using Sheriff.Protocol;
using SheriffOfNottingham.Server.Models;

namespace SheriffOfNottingham.Server.Services;

public static class Scoring
{
    public static Score[] Rank(IReadOnlyList<Player> players)
    {
        var scores = players.Select((p, index) => new Score(
                index, p.Nickname, p.Coins, p.Stall.Sum(c => c.Value),
                p.Stall.Count(c => !c.IsContraband), p.Stall.Count(c => c.IsContraband), false))
            .OrderByDescending(s => s.Total)
            .ThenByDescending(s => s.LegalCount)
            .ThenByDescending(s => s.ContrabandCount)
            .ToArray();

        var best = scores[0];
        for (int i = 0; i < scores.Length; i++)
        {
            var score = scores[i];
            if (score.Total != best.Total || score.LegalCount != best.LegalCount
                || score.ContrabandCount != best.ContrabandCount)
                break;

            scores[i] = score with { IsWinner = true };
        }
        return scores;
    }
}

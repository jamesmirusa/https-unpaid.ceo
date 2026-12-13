using System;
using System.Collections.Generic;
using System.Linq;
using UnpaidCeo.Core.Primitives;

namespace UnpaidCeo.Core.Library
{
    /// <summary>Is the player choosing for money now or for where the market will be by 2030.</summary>
    public enum AdvisorHorizon { Now, Future }

    /// <summary>Go: start it. Stretch: doable with one fix (skills, money or nerve). NotYet: save up or learn first.</summary>
    public enum AdvisorVerdict { Go, Stretch, NotYet }

    /// <summary>What the raccoon advisor knows about the player when it suggests businesses.</summary>
    public sealed class AdvisorProfile
    {
        /// <summary>Money the player can put into a new business.</summary>
        public Money Cash { get; set; }
        /// <summary>Net worth: decides which tiers of the library are open.</summary>
        public Money NetWorth { get; set; }
        public IReadOnlyDictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();
        public AdvisorHorizon Horizon { get; set; } = AdvisorHorizon.Now;
        /// <summary>1 (keep it safe) … 5 (ready to bet big).</summary>
        public int RiskAppetite { get; set; } = 3;
    }

    /// <summary>One suggestion with the reasons the raccoon gives (UI.tsv keys advisor.reason.*).</summary>
    public sealed class AdvisorPick
    {
        public BusinessCardDef Card { get; set; }
        public int Score { get; set; }
        public AdvisorVerdict Verdict { get; set; }
        public List<string> Reasons { get; } = new List<string>();
        /// <summary>Skill → levels still missing.</summary>
        public Dictionary<string, int> SkillGaps { get; } = new Dictionary<string, int>();
    }

    /// <summary>
    /// Business simulator · the raccoon advisor. A pure, deterministic scoring of the open businesses against the
    /// player's money, skills, risk appetite and horizon, with the reasons spelled out — the same idea as a business
    /// school "fit" check (MIT Disciplined Entrepreneurship: pick a beachhead you can actually win).
    /// </summary>
    public static class Advisor
    {
        public const string ReasonAffordable = "advisor.reason.affordable";
        public const string ReasonLeanStart = "advisor.reason.lean_start";
        public const string ReasonSaveUp = "advisor.reason.save_up";
        public const string ReasonSkillsFit = "advisor.reason.skills_fit";
        public const string ReasonSkillGap = "advisor.reason.skill_gap";
        public const string ReasonHotNow = "advisor.reason.hot_now";
        public const string ReasonFutureWave = "advisor.reason.future_wave";
        public const string ReasonFading = "advisor.reason.fading";
        public const string ReasonTooRisky = "advisor.reason.too_risky";
        public const string ReasonFastPayback = "advisor.reason.fast_payback";
        public const string ReasonPlayable = "advisor.reason.playable";

        public static readonly string[] AllReasons =
        {
            ReasonAffordable, ReasonLeanStart, ReasonSaveUp, ReasonSkillsFit, ReasonSkillGap, ReasonHotNow,
            ReasonFutureWave, ReasonFading, ReasonTooRisky, ReasonFastPayback, ReasonPlayable,
        };

        /// <summary>Blend of today's and 2030's promise: "now" leans on today, "future" on 2030.</summary>
        public static int TrendFor(BusinessCardDef b, AdvisorHorizon h) =>
            h == AdvisorHorizon.Now
                ? (int)Math.Round(b.TrendNow * 0.6 + b.Trend2030 * 0.4, MidpointRounding.AwayFromZero)
                : (int)Math.Round(b.TrendNow * 0.3 + b.Trend2030 * 0.7, MidpointRounding.AwayFromZero);

        public static AdvisorPick Evaluate(BusinessCardDef b, AdvisorProfile p)
        {
            var pick = new AdvisorPick { Card = b };
            int score = 0, issues = 0;
            bool cantAfford = false;

            if (b.StartCostMin > p.Cash) { score -= 40; cantAfford = true; pick.Reasons.Add(ReasonSaveUp); }
            else if (b.StartCostMax <= p.Cash) { score += 20; pick.Reasons.Add(ReasonAffordable); }
            else { score += 5; issues++; pick.Reasons.Add(ReasonLeanStart); }

            int gap = 0;
            foreach (var need in b.Skills.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                int have = p.Skills != null && p.Skills.TryGetValue(need.Key, out var v) ? v : 0;
                if (need.Value > have) { pick.SkillGaps[need.Key] = need.Value - have; gap += need.Value - have; }
            }
            if (gap == 0) { score += 10; pick.Reasons.Add(ReasonSkillsFit); }
            else { score -= 3 * gap; issues++; pick.Reasons.Add(ReasonSkillGap); }

            int trend = TrendFor(b, p.Horizon);
            score += (int)Math.Round(trend * 0.5, MidpointRounding.AwayFromZero);
            if (b.TrendNow >= 80) pick.Reasons.Add(ReasonHotNow);
            if (b.Trend2030 >= 80) pick.Reasons.Add(ReasonFutureWave);
            if (b.Trend2030 < 40) pick.Reasons.Add(ReasonFading);

            int over = b.Risk - Math.Max(1, Math.Min(5, p.RiskAppetite));
            if (over > 0) { score -= 8 * over; issues++; pick.Reasons.Add(ReasonTooRisky); }

            if (b.MonthsToPayback > 0 && b.MonthsToPayback <= 6) { score += 5; pick.Reasons.Add(ReasonFastPayback); }
            if (!string.IsNullOrEmpty(b.IndustryId)) { score += 3; pick.Reasons.Add(ReasonPlayable); }

            pick.Score = score;
            pick.Verdict = cantAfford || issues >= 2 ? AdvisorVerdict.NotYet : issues == 1 ? AdvisorVerdict.Stretch : AdvisorVerdict.Go;
            return pick;
        }

        /// <summary>The best open businesses for the player, best first (ties broken by id so every device agrees).</summary>
        public static List<AdvisorPick> Recommend(LibraryCatalog lib, AdvisorProfile p, int count)
        {
            int open = BusinessLibrary.OpenTier(lib, p.NetWorth);
            return lib.Businesses
                .Where(b => b.Tier <= open)
                .Select(b => Evaluate(b, p))
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Card.Id, StringComparer.Ordinal)
                .Take(Math.Max(0, count))
                .ToList();
        }
    }
}

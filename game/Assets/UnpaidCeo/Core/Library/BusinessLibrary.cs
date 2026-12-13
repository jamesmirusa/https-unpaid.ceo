using System.Collections.Generic;
using System.Linq;
using UnpaidCeo.Core.Primitives;

namespace UnpaidCeo.Core.Library
{
    /// <summary>How far along a billionaire path the player is.</summary>
    public struct PathProgress
    {
        public int Done;
        public int Total;
        /// <summary>The first step not started yet; null when the path is complete.</summary>
        public string NextStep;
        public bool Complete => Total > 0 && Done == Total;
    }

    /// <summary>Business simulator · the ladder rules: which tier is open and what the player has left to reach.</summary>
    public static class BusinessLibrary
    {
        /// <summary>The highest tier whose threshold the net worth has reached; tier 0 is always open.</summary>
        public static int OpenTier(LibraryCatalog lib, Money netWorth)
        {
            int open = 0;
            foreach (var t in lib.Tiers)
                if (netWorth >= t.UnlockNetWorth && t.Tier > open) open = t.Tier;
            return open;
        }

        public static bool IsOpen(LibraryCatalog lib, BusinessCardDef card, Money netWorth) => card.Tier <= OpenTier(lib, netWorth);

        /// <summary>The next tier above the open one, or null at the top of the ladder.</summary>
        public static TierDef NextTier(LibraryCatalog lib, Money netWorth)
        {
            int open = OpenTier(lib, netWorth);
            return lib.Tiers.Where(t => t.Tier > open).OrderBy(t => t.Tier).FirstOrDefault();
        }

        /// <summary>Money left until the next tier opens; zero at the top.</summary>
        public static Money GapToNextTier(LibraryCatalog lib, Money netWorth)
        {
            var next = NextTier(lib, netWorth);
            return next == null || netWorth >= next.UnlockNetWorth ? Money.Zero : next.UnlockNetWorth - netWorth;
        }

        /// <summary>Businesses of one tier in file order.</summary>
        public static IEnumerable<BusinessCardDef> InTier(LibraryCatalog lib, int tier) => lib.Businesses.Where(b => b.Tier == tier);

        public static PathProgress Progress(BillionairePathDef path, ICollection<string> startedBusinesses)
        {
            var p = new PathProgress { Total = path.Steps.Count };
            foreach (var step in path.Steps)
            {
                if (startedBusinesses != null && startedBusinesses.Contains(step)) p.Done++;
                else if (p.NextStep == null) p.NextStep = step;
            }
            return p;
        }

        /// <summary>The most promising businesses for a horizon: by trend, then by lower risk, then id (stable).</summary>
        public static List<BusinessCardDef> MostPromising(LibraryCatalog lib, AdvisorHorizon horizon, int count) =>
            lib.Businesses
                .OrderByDescending(b => Advisor.TrendFor(b, horizon))
                .ThenBy(b => b.Risk)
                .ThenBy(b => b.Id, System.StringComparer.Ordinal)
                .Take(count)
                .ToList();
    }
}

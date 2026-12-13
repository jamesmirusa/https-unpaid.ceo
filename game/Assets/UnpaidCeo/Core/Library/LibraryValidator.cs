using System.Collections.Generic;
using System.Linq;

namespace UnpaidCeo.Core.Library
{
    /// <summary>Business simulator · checks library.json against itself and the rest of the content.</summary>
    public static class LibraryValidator
    {
        public const int MaxTier = 6;

        public static void Validate(LibraryCatalog lib, ICollection<string> industryIds, ICollection<string> lessonIds, List<string> errors)
        {
            if (lib == null) return;

            var tierNumbers = new HashSet<int>();
            foreach (var t in lib.Tiers)
            {
                if (t.Tier < 0 || t.Tier > MaxTier) errors.Add($"library.tier {t.Tier}: must be within [0, {MaxTier}]");
                if (!tierNumbers.Add(t.Tier)) errors.Add($"library.tier {t.Tier}: duplicate");
            }
            if (lib.Tiers.Count > 0 && !tierNumbers.Contains(0)) errors.Add("library.tiers: tier 0 is missing");
            var ordered = lib.Tiers.OrderBy(t => t.Tier).ToList();
            for (int i = 1; i < ordered.Count; i++)
                if (ordered[i].UnlockNetWorth <= ordered[i - 1].UnlockNetWorth)
                    errors.Add($"library.tier {ordered[i].Tier}: unlockNetWorth must grow with the tier");
            if (ordered.Count > 0 && ordered[0].UnlockNetWorth.Cents != 0) errors.Add("library.tier 0: unlockNetWorth must be 0");

            foreach (var g in lib.Businesses.GroupBy(b => b.Id).Where(g => g.Count() > 1)) errors.Add($"library.business {g.Key}: duplicate id");
            var ids = new HashSet<string>(lib.Businesses.Select(b => b.Id ?? ""));
            var encIds = new HashSet<string>(lib.Encyclopedia.Select(e => e.Id ?? ""));
            foreach (var b in lib.Businesses)
            {
                string w = $"library.business {b.Id}";
                if (string.IsNullOrEmpty(b.Id)) errors.Add("library.business: missing id");
                if (!tierNumbers.Contains(b.Tier)) errors.Add($"{w}: unknown tier {b.Tier}");
                if (string.IsNullOrEmpty(b.Category)) errors.Add($"{w}: missing category");
                if (b.StartCostMin.Cents < 0 || b.StartCostMax < b.StartCostMin) errors.Add($"{w}: start cost range is wrong");
                if (b.MarginMin < -1 || b.MarginMax > 1 || b.MarginMax < b.MarginMin) errors.Add($"{w}: margin range is wrong");
                if (b.MonthsToPayback < 0) errors.Add($"{w}: monthsToPayback must be >= 0");
                if (b.Risk < 1 || b.Risk > 5) errors.Add($"{w}: risk must be 1..5");
                if (b.TrendNow < 0 || b.TrendNow > 100 || b.Trend2030 < 0 || b.Trend2030 > 100) errors.Add($"{w}: trends must be 0..100");
                foreach (var s in b.Skills)
                {
                    if (!UnpaidCeo.Core.Content.FounderSkills.IsKnown(s.Key)) errors.Add($"{w}: unknown skill '{s.Key}'");
                    if (s.Value < 0) errors.Add($"{w}: skill '{s.Key}' level must be >= 0");
                }
                foreach (var next in b.GrowsInto)
                {
                    if (!ids.Contains(next)) errors.Add($"{w}: growsInto unknown business '{next}'");
                    else if (lib.Business(next).Tier < b.Tier) errors.Add($"{w}: growsInto '{next}' is a lower tier");
                }
                if (!string.IsNullOrEmpty(b.IndustryId) && industryIds != null && !industryIds.Contains(b.IndustryId))
                    errors.Add($"{w}: unknown industry '{b.IndustryId}'");
                foreach (var e in b.Encyclopedia.Where(e => !encIds.Contains(e))) errors.Add($"{w}: unknown encyclopedia entry '{e}'");
            }

            foreach (var g in lib.Paths.GroupBy(p => p.Id).Where(g => g.Count() > 1)) errors.Add($"library.path {g.Key}: duplicate id");
            foreach (var p in lib.Paths)
            {
                string w = $"library.path {p.Id}";
                if (p.Steps.Count < 3) errors.Add($"{w}: needs at least 3 steps");
                int lastTier = -1;
                foreach (var s in p.Steps)
                {
                    var b = lib.Business(s);
                    if (b == null) { errors.Add($"{w}: unknown business '{s}'"); continue; }
                    if (b.Tier < lastTier) errors.Add($"{w}: step '{s}' goes down the ladder");
                    lastTier = b.Tier;
                }
                foreach (var e in p.Encyclopedia.Where(e => !encIds.Contains(e))) errors.Add($"{w}: unknown encyclopedia entry '{e}'");
            }

            foreach (var g in lib.Encyclopedia.GroupBy(e => e.Id).Where(g => g.Count() > 1)) errors.Add($"library.encyclopedia {g.Key}: duplicate id");
            foreach (var e in lib.Encyclopedia)
            {
                string w = $"library.encyclopedia {e.Id}";
                if (e.Kind == EncyclopediaKind.Framework && (string.IsNullOrEmpty(e.School) || string.IsNullOrEmpty(e.Author)))
                    errors.Add($"{w}: a framework needs its school and author");
                if (e.Kind == EncyclopediaKind.Framework && string.IsNullOrEmpty(e.SourceUrl)) errors.Add($"{w}: a framework needs a source");
                if ((e.Kind == EncyclopediaKind.Scheme) != (e.Scheme != SchemeKind.None))
                    errors.Add($"{w}: scheme kind must be set for schemes only");
                if (!string.IsNullOrEmpty(e.LessonId) && lessonIds != null && !lessonIds.Contains(e.LessonId))
                    errors.Add($"{w}: unknown lesson '{e.LessonId}'");
            }
        }
    }
}

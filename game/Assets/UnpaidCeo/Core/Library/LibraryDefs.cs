using System.Collections.Generic;
using UnpaidCeo.Core.Primitives;

namespace UnpaidCeo.Core.Library
{
    /// <summary>
    /// Business simulator · one step of the ladder from $0 to $1B. A tier opens when the player's net worth reaches
    /// <see cref="UnlockNetWorth"/>; its businesses can then be studied and started.
    /// </summary>
    public sealed class TierDef
    {
        public int Tier { get; set; }
        public Money UnlockNetWorth { get; set; }
        public string NameKey => $"lib.tier.{Tier}.name";
        public string BodyKey => $"lib.tier.{Tier}.body";
    }

    /// <summary>
    /// Business simulator · a business in the library: real-world numbers (money in cents, ranges from public sources,
    /// marked as estimates in the texts), what it takes, how risky it is and how promising it is now and toward 2030.
    /// Texts live in UI.tsv under lib.biz.&lt;id&gt;.{name,pitch,first,risk}.
    /// </summary>
    public sealed class BusinessCardDef
    {
        public string Id { get; set; }
        public int Tier { get; set; }
        /// <summary>service, food, retail, digital, ai, care, energy, logistics, property, finance, platform, deeptech.</summary>
        public string Category { get; set; }
        public Money StartCostMin { get; set; }
        public Money StartCostMax { get; set; }
        /// <summary>Typical net margin of a working business, 0..1.</summary>
        public double MarginMin { get; set; }
        public double MarginMax { get; set; }
        /// <summary>Typical months until the business pays back what was put in.</summary>
        public int MonthsToPayback { get; set; }
        /// <summary>1 (calm) … 5 (most businesses of this kind fail or lose money).</summary>
        public int Risk { get; set; }
        /// <summary>How promising today, 0..100 (demand, competition, money flowing in).</summary>
        public int TrendNow { get; set; }
        /// <summary>How promising toward 2030, 0..100 (where the market is heading).</summary>
        public int Trend2030 { get; set; }
        /// <summary>Skills that make it work (finance, sales, marketing, operations, leadership) and the level each needs.</summary>
        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();
        /// <summary>Businesses this one naturally grows into.</summary>
        public List<string> GrowsInto { get; set; } = new List<string>();
        /// <summary>A playable industry from industries.json, when the game already simulates this business.</summary>
        public string IndustryId { get; set; }
        /// <summary>Encyclopedia entries the advisor points to for this business (frameworks, terms, schemes to avoid).</summary>
        public List<string> Encyclopedia { get; set; } = new List<string>();

        public string NameKey => $"lib.biz.{Id}.name";
        public string PitchKey => $"lib.biz.{Id}.pitch";
        public string FirstStepKey => $"lib.biz.{Id}.first";
        public string RiskKey => $"lib.biz.{Id}.risk";
    }

    /// <summary>
    /// Business simulator · a real way people reached a billion, as a chain of library businesses; the player can
    /// follow it and see how far along it they are. Texts: lib.path.&lt;id&gt;.{name,body,example}.
    /// </summary>
    public sealed class BillionairePathDef
    {
        public string Id { get; set; }
        public List<string> Steps { get; set; } = new List<string>();
        /// <summary>Wealth mechanics from the chapter 4–5 spec this path leans on (valuation, franchise, roll_up, ipo, …).</summary>
        public List<string> Levers { get; set; } = new List<string>();
        public List<string> Encyclopedia { get; set; } = new List<string>();

        public string NameKey => $"lib.path.{Id}.name";
        public string BodyKey => $"lib.path.{Id}.body";
        public string ExampleKey => $"lib.path.{Id}.example";
    }

    public enum EncyclopediaKind { Framework, Term, Scheme }

    /// <summary>Gray schemes bend rules, black ones break the law, scams are done to the player.</summary>
    public enum SchemeKind { None, Gray, Black, Scam }

    /// <summary>
    /// Business simulator · an entry of the businessman's encyclopedia: a framework (with its author and school),
    /// a term, or a scheme/scam with red flags and real consequences. Texts: enc.&lt;id&gt;.{title,body} and,
    /// for schemes, enc.&lt;id&gt;.{flags,cost}.
    /// </summary>
    public sealed class EncyclopediaEntryDef
    {
        public string Id { get; set; }
        public EncyclopediaKind Kind { get; set; }
        public SchemeKind Scheme { get; set; }
        /// <summary>Framework: school (Harvard Business School, MIT Sloan, …); not translated.</summary>
        public string School { get; set; }
        /// <summary>Framework: author(s); not translated.</summary>
        public string Author { get; set; }
        public string SourceUrl { get; set; }
        /// <summary>An Academy lesson that already teaches this (lessons.json), when there is one.</summary>
        public string LessonId { get; set; }

        public string TitleKey => $"enc.{Id}.title";
        public string BodyKey => $"enc.{Id}.body";
        public string FlagsKey => $"enc.{Id}.flags";
        public string CostKey => $"enc.{Id}.cost";
    }

    /// <summary>The whole library.json: tiers, businesses, paths and the encyclopedia.</summary>
    public sealed class LibraryCatalog
    {
        public List<TierDef> Tiers { get; set; } = new List<TierDef>();
        public List<BusinessCardDef> Businesses { get; set; } = new List<BusinessCardDef>();
        public List<BillionairePathDef> Paths { get; set; } = new List<BillionairePathDef>();
        public List<EncyclopediaEntryDef> Encyclopedia { get; set; } = new List<EncyclopediaEntryDef>();

        public BusinessCardDef Business(string id) => Businesses.Find(b => b.Id == id);
        public EncyclopediaEntryDef Entry(string id) => Encyclopedia.Find(e => e.Id == id);

        /// <summary>Every UI.tsv key the library's texts use, for the localization coverage test.</summary>
        public IEnumerable<string> TextKeys()
        {
            foreach (var t in Tiers) { yield return t.NameKey; yield return t.BodyKey; }
            foreach (var b in Businesses) { yield return b.NameKey; yield return b.PitchKey; yield return b.FirstStepKey; yield return b.RiskKey; }
            foreach (var p in Paths) { yield return p.NameKey; yield return p.BodyKey; yield return p.ExampleKey; }
            foreach (var e in Encyclopedia)
            {
                yield return e.TitleKey; yield return e.BodyKey;
                if (e.Kind == EncyclopediaKind.Scheme) { yield return e.FlagsKey; yield return e.CostKey; }
            }
        }
    }
}

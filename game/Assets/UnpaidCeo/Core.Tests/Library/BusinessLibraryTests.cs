using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnpaidCeo.Core.Library;
using UnpaidCeo.Core.Primitives;

namespace UnpaidCeo.Core.Tests.Library
{
    /// <summary>Business simulator · ladder, path progress and the raccoon advisor on a small hand-made catalog.</summary>
    public class BusinessLibraryTests
    {
        static Money D(long dollars) => Money.FromCents(dollars * 100);

        static BusinessCardDef Card(string id, int tier, long min, long max, int risk = 2, int now = 50, int y2030 = 50,
            Dictionary<string, int> skills = null, int payback = 12) => new BusinessCardDef
        {
            Id = id, Tier = tier, Category = "service", StartCostMin = D(min), StartCostMax = D(max), MarginMin = 0.1, MarginMax = 0.2,
            MonthsToPayback = payback, Risk = risk, TrendNow = now, Trend2030 = y2030, Skills = skills ?? new Dictionary<string, int>(),
        };

        static LibraryCatalog Lib(params BusinessCardDef[] cards) => new LibraryCatalog
        {
            Tiers = new List<TierDef>
            {
                new TierDef { Tier = 0, UnlockNetWorth = Money.Zero },
                new TierDef { Tier = 1, UnlockNetWorth = D(5_000) },
                new TierDef { Tier = 2, UnlockNetWorth = D(50_000) },
            },
            Businesses = cards.ToList(),
        };

        [Test]
        public void Tier_zero_is_open_with_nothing_and_higher_tiers_open_at_their_threshold()
        {
            var lib = Lib();
            Assert.AreEqual(0, BusinessLibrary.OpenTier(lib, Money.Zero));
            Assert.AreEqual(0, BusinessLibrary.OpenTier(lib, D(4_999)));
            Assert.AreEqual(1, BusinessLibrary.OpenTier(lib, D(5_000)));
            Assert.AreEqual(2, BusinessLibrary.OpenTier(lib, D(1_000_000)));
        }

        [Test]
        public void Gap_to_next_tier_counts_down_and_is_zero_at_the_top()
        {
            var lib = Lib();
            Assert.AreEqual(D(4_000), BusinessLibrary.GapToNextTier(lib, D(1_000)));
            Assert.AreEqual(1, BusinessLibrary.NextTier(lib, D(1_000)).Tier);
            Assert.IsNull(BusinessLibrary.NextTier(lib, D(60_000)));
            Assert.AreEqual(Money.Zero, BusinessLibrary.GapToNextTier(lib, D(60_000)));
        }

        [Test]
        public void Path_progress_counts_started_steps_and_names_the_first_missing_one()
        {
            var path = new BillionairePathDef { Steps = new List<string> { "a", "b", "c" } };
            var p = BusinessLibrary.Progress(path, new HashSet<string> { "a", "c" });
            Assert.AreEqual(2, p.Done);
            Assert.AreEqual(3, p.Total);
            Assert.AreEqual("b", p.NextStep);
            Assert.IsFalse(p.Complete);
            Assert.IsTrue(BusinessLibrary.Progress(path, new HashSet<string> { "a", "b", "c" }).Complete);
            Assert.AreEqual("a", BusinessLibrary.Progress(path, null).NextStep);
        }

        [Test]
        public void Affordable_fitting_calm_business_is_a_go_with_its_reasons()
        {
            var card = Card("cart", 0, 100, 500, risk: 2, payback: 3, skills: new Dictionary<string, int> { ["sales"] = 1 });
            var pick = Advisor.Evaluate(card, new AdvisorProfile { Cash = D(1_000), Skills = new Dictionary<string, int> { ["sales"] = 2 } });
            Assert.AreEqual(AdvisorVerdict.Go, pick.Verdict);
            CollectionAssert.Contains(pick.Reasons, Advisor.ReasonAffordable);
            CollectionAssert.Contains(pick.Reasons, Advisor.ReasonSkillsFit);
            CollectionAssert.Contains(pick.Reasons, Advisor.ReasonFastPayback);
            CollectionAssert.DoesNotContain(pick.Reasons, Advisor.ReasonTooRisky);
        }

        [Test]
        public void Not_enough_for_the_minimum_start_means_not_yet_and_save_up()
        {
            var pick = Advisor.Evaluate(Card("truck", 0, 40_000, 120_000), new AdvisorProfile { Cash = D(1_000) });
            Assert.AreEqual(AdvisorVerdict.NotYet, pick.Verdict);
            CollectionAssert.Contains(pick.Reasons, Advisor.ReasonSaveUp);
        }

        [Test]
        public void One_missing_skill_is_a_stretch_and_the_gap_is_named()
        {
            var card = Card("agency", 0, 100, 500, skills: new Dictionary<string, int> { ["sales"] = 3, ["finance"] = 1 });
            var pick = Advisor.Evaluate(card, new AdvisorProfile { Cash = D(1_000), Skills = new Dictionary<string, int> { ["sales"] = 1, ["finance"] = 1 } });
            Assert.AreEqual(AdvisorVerdict.Stretch, pick.Verdict);
            CollectionAssert.Contains(pick.Reasons, Advisor.ReasonSkillGap);
            Assert.AreEqual(2, pick.SkillGaps["sales"]);
            Assert.IsFalse(pick.SkillGaps.ContainsKey("finance"));
        }

        [Test]
        public void Risk_above_appetite_is_flagged_and_costs_score()
        {
            var calm = Advisor.Evaluate(Card("x", 0, 0, 0, risk: 2), new AdvisorProfile { RiskAppetite = 2 });
            var wild = Advisor.Evaluate(Card("x", 0, 0, 0, risk: 5), new AdvisorProfile { RiskAppetite = 2 });
            CollectionAssert.Contains(wild.Reasons, Advisor.ReasonTooRisky);
            Assert.Less(wild.Score, calm.Score);
        }

        [Test]
        public void Horizon_decides_between_hot_now_and_the_2030_wave()
        {
            var lib = Lib(Card("hot_now", 0, 0, 0, now: 95, y2030: 30), Card("wave_2030", 0, 0, 0, now: 40, y2030: 95));
            Assert.AreEqual("hot_now", Advisor.Recommend(lib, new AdvisorProfile { Horizon = AdvisorHorizon.Now }, 1)[0].Card.Id);
            Assert.AreEqual("wave_2030", Advisor.Recommend(lib, new AdvisorProfile { Horizon = AdvisorHorizon.Future }, 1)[0].Card.Id);
            var fading = Advisor.Evaluate(lib.Business("hot_now"), new AdvisorProfile());
            CollectionAssert.Contains(fading.Reasons, Advisor.ReasonFading);
            CollectionAssert.Contains(fading.Reasons, Advisor.ReasonHotNow);
        }

        [Test]
        public void Recommend_skips_locked_tiers_and_breaks_ties_by_id()
        {
            var lib = Lib(Card("b", 0, 0, 0), Card("a", 0, 0, 0), Card("locked", 2, 0, 0, now: 100, y2030: 100));
            var picks = Advisor.Recommend(lib, new AdvisorProfile { NetWorth = D(10) }, 10);
            CollectionAssert.AreEqual(new[] { "a", "b" }, picks.Select(p => p.Card.Id).ToArray());
            Assert.AreEqual(3, Advisor.Recommend(lib, new AdvisorProfile { NetWorth = D(50_000) }, 10).Count);
        }

        [Test]
        public void Most_promising_sorts_by_trend_then_lower_risk()
        {
            var lib = Lib(Card("risky", 0, 0, 0, risk: 5, now: 80, y2030: 80), Card("calm", 0, 0, 0, risk: 1, now: 80, y2030: 80),
                Card("dull", 0, 0, 0, now: 10, y2030: 10));
            CollectionAssert.AreEqual(new[] { "calm", "risky" },
                BusinessLibrary.MostPromising(lib, AdvisorHorizon.Now, 2).Select(b => b.Id).ToArray());
        }

        [Test]
        public void Validator_catches_broken_links_and_bad_data()
        {
            var lib = Lib(Card("a", 1, 0, 0), Card("a", 0, 0, 0), Card("b", 0, 100, 50, risk: 9));
            lib.Businesses[0].GrowsInto.Add("b");          // a lower tier
            lib.Businesses[2].GrowsInto.Add("nowhere");
            lib.Businesses[2].Skills["magic"] = 1;
            lib.Businesses[2].IndustryId = "no_such_industry";
            lib.Businesses[2].Encyclopedia.Add("no_entry");
            lib.Paths.Add(new BillionairePathDef { Id = "down", Steps = new List<string> { "a", "b", "ghost" } });
            lib.Encyclopedia.Add(new EncyclopediaEntryDef { Id = "f", Kind = EncyclopediaKind.Framework });
            lib.Encyclopedia.Add(new EncyclopediaEntryDef { Id = "s", Kind = EncyclopediaKind.Scheme, Scheme = SchemeKind.None, LessonId = "nope" });

            var errors = new List<string>();
            LibraryValidator.Validate(lib, new[] { "coffee_cart" }, new[] { "pricing" }, errors);
            string all = string.Join("\n", errors);
            StringAssert.Contains("business a: duplicate id", all);
            StringAssert.Contains("growsInto 'b' is a lower tier", all);
            StringAssert.Contains("growsInto unknown business 'nowhere'", all);
            StringAssert.Contains("start cost range is wrong", all);
            StringAssert.Contains("risk must be 1..5", all);
            StringAssert.Contains("unknown skill 'magic'", all);
            StringAssert.Contains("unknown industry 'no_such_industry'", all);
            StringAssert.Contains("unknown encyclopedia entry 'no_entry'", all);
            StringAssert.Contains("path down: step 'b' goes down the ladder", all);
            StringAssert.Contains("path down: unknown business 'ghost'", all);
            StringAssert.Contains("encyclopedia f: a framework needs its school and author", all);
            StringAssert.Contains("encyclopedia s: scheme kind must be set for schemes only", all);
            StringAssert.Contains("encyclopedia s: unknown lesson 'nope'", all);
        }

        [Test]
        public void Validator_requires_growing_tier_thresholds_starting_at_zero()
        {
            var lib = Lib();
            lib.Tiers[2].UnlockNetWorth = D(1_000);
            lib.Tiers[0].UnlockNetWorth = D(1);
            var errors = new List<string>();
            LibraryValidator.Validate(lib, null, null, errors);
            Assert.That(errors, Has.Some.Contains("tier 2: unlockNetWorth must grow"));
            Assert.That(errors, Has.Some.Contains("tier 0: unlockNetWorth must be 0"));
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnpaidCeo.Core.Content;
using UnpaidCeo.Core.Library;
using UnpaidCeo.Core.Online;
using UnpaidCeo.Core.Primitives;

namespace UnpaidCeo.Core.Tests.Library
{
    /// <summary>Business simulator · the shipped library.json: complete, consistent with the game and fully translated.</summary>
    public class LibraryContentTests
    {
        static string Root => Path.Combine(UnityEngine.Application.dataPath, "UnpaidCeo");

        static ContentDb Db() =>
            ContentPack.Load(ContentPack.Files.Select(f => File.ReadAllText(Path.Combine(Root, "Content", f + ".json"))).ToArray());

        static Dictionary<string, string[]> Strings() =>
            File.ReadAllLines(Path.Combine(Root, "Localization", "Source", "UI.tsv")).Skip(1)
                .Where(l => l.Length > 0).Select(l => l.Split('\t'))
                .GroupBy(c => c[0]).ToDictionary(g => g.Key, g => g.First());

        [Test]
        public void Whole_content_with_the_library_is_valid()
        {
            var r = Db().Validate();
            Assert.IsTrue(r.IsValid, string.Join("\n", r.Errors));
        }

        [Test]
        public void Ladder_has_seven_steps_and_six_businesses_on_every_working_step()
        {
            var lib = Db().Library;
            CollectionAssert.AreEqual(Enumerable.Range(0, 7).ToArray(), lib.Tiers.Select(t => t.Tier).OrderBy(t => t).ToArray());
            for (int t = 0; t <= 5; t++) Assert.GreaterOrEqual(BusinessLibrary.InTier(lib, t).Count(), 6, $"tier {t}");
            Assert.AreEqual(Money.FromCents(100_000_000_000), lib.Tiers.Single(t => t.Tier == 6).UnlockNetWorth, "the last step is $1B");
        }

        [Test]
        public void Every_path_climbs_to_the_top_of_the_ladder()
        {
            var lib = Db().Library;
            Assert.GreaterOrEqual(lib.Paths.Count, 8);
            foreach (var p in lib.Paths)
                Assert.GreaterOrEqual(lib.Business(p.Steps.Last()).Tier, 5, p.Id);
        }

        [Test]
        public void Every_business_is_on_some_path_or_grows_into_one()
        {
            var lib = Db().Library;
            var onPath = new HashSet<string>(lib.Paths.SelectMany(p => p.Steps));
            foreach (var b in lib.Businesses)
                Assert.IsTrue(onPath.Contains(b.Id) || b.GrowsInto.Any(onPath.Contains), b.Id);
        }

        [Test]
        public void Encyclopedia_teaches_methods_of_many_top_schools_and_warns_about_schemes()
        {
            var enc = Db().Library.Encyclopedia;
            var frameworks = enc.Where(e => e.Kind == EncyclopediaKind.Framework).ToList();
            Assert.GreaterOrEqual(frameworks.Count, 12);
            Assert.GreaterOrEqual(frameworks.Select(f => f.School.Split(' ')[0]).Distinct().Count(), 6, "schools");
            var schemes = enc.Where(e => e.Kind == EncyclopediaKind.Scheme).ToList();
            Assert.GreaterOrEqual(schemes.Count, 10);
            foreach (var k in new[] { SchemeKind.Gray, SchemeKind.Black, SchemeKind.Scam })
                Assert.IsTrue(schemes.Any(s => s.Scheme == k), k.ToString());
        }

        [Test]
        public void Every_playable_business_industry_has_a_library_card()
        {
            var db = Db();
            var linked = new HashSet<string>(db.Library.Businesses.Where(b => b.IndustryId != null).Select(b => b.IndustryId));
            foreach (var id in db.Balance.Chapter2Industries) Assert.IsTrue(linked.Contains(id), id);
        }

        [Test]
        public void All_library_and_advisor_texts_exist_in_English_and_Russian()
        {
            var strings = Strings();
            var keys = Db().Library.TextKeys().Concat(Advisor.AllReasons).ToList();
            var missing = keys.Where(k => !strings.TryGetValue(k, out var c) || c.Length < 3 ||
                                          string.IsNullOrWhiteSpace(c[1]) || string.IsNullOrWhiteSpace(c[2])).ToList();
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void Advisor_gives_a_newcomer_a_real_start_and_hides_the_empire()
        {
            var lib = Db().Library;
            var picks = Advisor.Recommend(lib, new AdvisorProfile { Cash = Money.FromCents(50_000), NetWorth = Money.FromCents(50_000) }, 3);
            Assert.AreEqual(3, picks.Count);
            Assert.IsTrue(picks.All(p => p.Card.Tier == 0));
            Assert.IsTrue(picks.Any(p => p.Verdict == AdvisorVerdict.Go));
        }
    }
}

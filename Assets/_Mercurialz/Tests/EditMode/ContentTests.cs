using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mercurialz.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.Tests
{
    static class Content
    {
        public static ContentDatabase Db => AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/_Mercurialz/ScriptableObjects/ContentDatabase.asset");
        public static Dictionary<string, string[]> Table()
        {
            var t = new Dictionary<string, string[]>();
            LocalizationManager.Parse(Db.strings.text, t);
            return t;
        }
    }

    public sealed class ContentTests
    {
        [Test] public void ProjectValidator_FindsNoProblems() => CollectionAssert.IsEmpty(ProjectValidator.Run());

        [Test] public void AtLeastFiveIncidents_AndThreeDifferentBosses()
        {
            Assert.GreaterOrEqual(Content.Db.incidents.Count, 5);
            Assert.AreEqual(3, Content.Db.incidents.Where(i => i.suspect.isBoss).Select(i => i.suspect.ability).Distinct().Count());
            Assert.AreEqual(7, Content.Db.incidents.Select(i => i.category).Distinct().Count());
        }

        [Test] public void LookAlikes_AlwaysDifferInOneInvestigatedTrait()
        {
            var r = new System.Random(1);
            for (int i = 0; i < 3000; i++)
            {
                var s = CharacterLook.Random(r);
                var l = IncidentManager.LookAlike(s, i, r);
                int diff = (s.hair != l.hair ? 1 : 0) + (s.top != l.top ? 1 : 0) + (s.accessory != l.accessory ? 1 : 0);
                Assert.AreEqual(1, diff, "look-alike " + i);
                Assert.AreNotEqual(Accessory.None, l.accessory);
            }
        }

        [Test] public void EveryTextKeyUsedInCode_Exists()
        {
            var table = Content.Table();
            var missing = new List<string>();
            var rx = new Regex("(?:L\\.[TF]\\(|promptKey = |TitleKey => |_failKey = |Fail\\()\"([^\"]+)\"(\\s*\\+)?");
            foreach (var f in Directory.GetFiles("Assets/_Mercurialz/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(f)))
                    if (!m.Groups[2].Success && m.Groups[1].Value.Contains('.') && !table.ContainsKey(m.Groups[1].Value)) missing.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
            CollectionAssert.IsEmpty(missing);
        }

        [Test] public void ThaiAndEnglish_AreFilled_WithTheSamePlaceholders()
        {
            var bad = new List<string>();
            string Slots(string s) => string.Join(",", Regex.Matches(s, "\\{\\d").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x));
            foreach (var kv in Content.Table())
            {
                if (kv.Value[1].Trim().Length == 0 || kv.Value[2].Trim().Length == 0) bad.Add(kv.Key + " empty");
                else if (Slots(kv.Value[1]) != Slots(kv.Value[2])) bad.Add(kv.Key + " placeholders differ");
            }
            CollectionAssert.IsEmpty(bad);
        }

        [Test] public void Fonts_ContainEveryCharacterInTheTextTable()
        {
            var chars = new HashSet<char>(Content.Table().Values.SelectMany(v => v.Skip(1)).SelectMany(s => s).Where(c => !char.IsControl(c)));
            foreach (var font in new[] { Content.Db.font, Content.Db.fontBold })
            {
                var missing = chars.Where(c => !font.HasCharacter(c, true)).Select(c => "U+" + ((int)c).ToString("X4") + " " + c).ToList();
                CollectionAssert.IsEmpty(missing, font.name);
            }
        }
    }
}

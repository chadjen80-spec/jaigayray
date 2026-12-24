using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    /// <summary>Checks scenes, content, text and platform modules before a build.</summary>
    public static class ProjectValidator
    {
        public static List<string> Run(params BuildTarget[] targets)
        {
            var errors = new List<string>();
            foreach (var s in GameManager.AllScenes)
            {
                string p = Paths.Scenes + s + ".unity";
                if (!File.Exists(p)) errors.Add("Scene missing: " + p);
                else if (!EditorBuildSettings.scenes.Any(b => b.enabled && b.path == p)) errors.Add("Scene not in build settings: " + s);
            }

            var db = AssetDatabase.LoadAssetAtPath<ContentDatabase>(Paths.Data + "ContentDatabase.asset");
            if (db == null) { errors.Add("ContentDatabase missing. Run Generate MVP Content."); return errors; }
            if (Resources.Load<GameObject>("GameServices") == null) errors.Add("GameServices prefab missing");
            foreach (var f in typeof(ContentDatabase).GetFields())
                if (typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType) && (UnityEngine.Object)f.GetValue(db) == null) errors.Add("ContentDatabase." + f.Name + " is not assigned");
            foreach (var i in db.incidents.Append(db.tutorial))
                if (i == null) errors.Add("Null incident");
                else if (!i.Validate(out var why)) errors.Add("Incident " + i.id + ": " + why);
            if (db.incidents.Count < 5) errors.Add("Fewer than five incidents");
            if (db.incidents.Where(i => i.suspect.isBoss).Select(i => i.suspect.ability).Distinct().Count() < 3) errors.Add("Fewer than three boss archetypes");

            var table = new Dictionary<string, string[]>();
            LocalizationManager.Parse(db.strings.text, table);
            foreach (var k in RequiredKeys(db))
                if (!table.TryGetValue(k, out var v)) errors.Add("Text missing: " + k);
                else if (v[1].Length == 0 || v[2].Length == 0) errors.Add("Text incomplete: " + k);

            foreach (var t in targets)
                if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(t), t)) errors.Add("Platform module not installed: " + t);
            return errors;
        }

        /// <summary>Every key derived from data. Literal keys in code are checked by the EditMode tests.</summary>
        public static IEnumerable<string> RequiredKeys(ContentDatabase db)
        {
            foreach (var i in db.incidents.Append(db.tutorial))
            {
                yield return i.TitleKey; yield return i.SummaryKey; yield return i.ReportKey; yield return i.CategoryKey; yield return "inc." + i.id + ".c";
                yield return i.suspect.NameKey;
                for (int k = 0; k < i.suspect.lineCount; k++) yield return i.suspect.LineKey(k);
                foreach (var e in i.evidence) { yield return e.TitleKey; yield return e.BodyKey; }
                foreach (var x in i.excuseIds) if (db.FindExcuse(x) == null) yield return "missing excuse definition " + x;
            }
            foreach (var a in db.abilities) { yield return a.NameKey; yield return a.DescKey; yield return a.ShortKey; }
            foreach (var c in db.characters) { yield return c.NameKey; yield return c.DescKey; }
            foreach (var c in db.costumes) yield return c.NameKey;
            foreach (var a in db.achievements) { yield return a.NameKey; yield return a.DescKey; }
            foreach (var e in db.excuses) { yield return e.TextKey; yield return e.NoteKey; }
            foreach (TraitColor c in Enum.GetValues(typeof(TraitColor))) yield return "color." + c;
            foreach (Accessory a in Enum.GetValues(typeof(Accessory))) yield return "acc." + a;
            foreach (ZoneId z in Enum.GetValues(typeof(ZoneId))) yield return "zone." + z;
            foreach (EvidenceType e in Enum.GetValues(typeof(EvidenceType))) yield return "evt." + e;
            foreach (MissionRank r in Enum.GetValues(typeof(MissionRank))) yield return "rank." + r;
            foreach (UpgradeType u in Enum.GetValues(typeof(UpgradeType))) { yield return "upg." + u + ".n"; yield return "upg." + u + ".d"; }
            foreach (MissionPhase p in Enum.GetValues(typeof(MissionPhase))) yield return "phase." + p;
            foreach (MissionModifier m in Enum.GetValues(typeof(MissionModifier))) if (m != MissionModifier.None) yield return "mod." + m;
            foreach (PlatformManager.Quality q in Enum.GetValues(typeof(PlatformManager.Quality))) yield return "quality." + q;
            foreach (PhoneScreen.Page p in Enum.GetValues(typeof(PhoneScreen.Page))) yield return "phone.tab." + p;
            foreach (var t in new[] { "Hair", "Top", "Accessory" }) yield return "trait.unknown." + t;
            for (int i = 0; i < 5; i++) { yield return "rep." + i; yield return "alias." + (i + 1); yield return "npc.bump" + (i + 1); }
            for (int i = 1; i <= 12; i++) yield return "handle." + i;
            for (int i = 1; i <= 4; i++) yield return "npc.alibi" + i;
            for (int i = 1; i <= 3; i++) yield return "pop.near" + i;
            foreach (var f in new[] { "time", "accuse", "chasetime", "escaped", "weakcase" }) yield return "fail." + f;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Tab-separated string table: key, th, en, optional southern Thai variant.</summary>
    public sealed class LocalizationManager : MonoBehaviour
    {
        readonly Dictionary<string, string[]> _table = new Dictionary<string, string[]>();
        SettingsData _settings;
        public event Action LanguageChanged;
        public bool IsThai => _settings == null || _settings.language != "en";
        public IEnumerable<string> Keys => _table.Keys;

        public void Init(TextAsset table, SettingsData settings)
        {
            _settings = settings;
            Parse(table != null ? table.text : "", _table);
            L.Manager = this;
        }

        public void Bind(SettingsData s) => _settings = s;

        public static void Parse(string text, Dictionary<string, string[]> into)
        {
            into.Clear();
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var c = line.Split('\t');
                if (c.Length < 3) continue;
                for (int i = 1; i < c.Length; i++) c[i] = c[i].Replace("\\n", "\n");
                into[c[0]] = c;
            }
        }

        public bool Has(string key) => _table.ContainsKey(key);

        public string Get(string key)
        {
            if (key == null) return "";
            if (!_table.TryGetValue(key, out var c)) return key;
            if (!IsThai) return c[2];
            if (_settings != null && _settings.southern && c.Length > 3 && c[3].Length > 0) return c[3];
            return c[1];
        }

        public void SetLanguage(string code)
        {
            _settings.language = code;
            LanguageChanged?.Invoke();
        }

        public void SetSouthern(bool on)
        {
            _settings.southern = on;
            LanguageChanged?.Invoke();
        }
    }

    public static class L
    {
        public static LocalizationManager Manager;
        public static string T(string key) => Manager != null ? Manager.Get(key) : key;
        public static string F(string key, params object[] args)
        {
            try { return string.Format(System.Globalization.CultureInfo.InvariantCulture, T(key), args); }
            catch (FormatException) { return T(key); }
        }
        public static string Color(TraitColor c) => T("color." + c);
        public static string Accessory(Accessory a) => T("acc." + a);
        public static string Time(float s)
        {
            int t = Mathf.Max(0, Mathf.CeilToInt(s));
            return (t / 60) + ":" + (t % 60).ToString("00");
        }
    }
}

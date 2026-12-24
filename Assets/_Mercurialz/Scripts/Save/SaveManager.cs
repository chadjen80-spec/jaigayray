using System;
using System.IO;
using UnityEngine;

namespace Mercurialz
{
    public interface ISaveStorage
    {
        string Read();
        void Write(string json);
        void Delete();
        string Describe { get; }
    }

    /// <summary>Desktop storage with a temp-file swap and a backup, so a crash mid-write cannot destroy progress.</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        readonly string _path;
        public FileSaveStorage(string path) => _path = path;
        public string Describe => _path;

        public string Read()
        {
            if (File.Exists(_path)) return File.ReadAllText(_path);
            return File.Exists(_path + ".bak") ? File.ReadAllText(_path + ".bak") : null;
        }

        public string ReadBackup() => File.Exists(_path + ".bak") ? File.ReadAllText(_path + ".bak") : null;

        public void Write(string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(_path)) File.Replace(tmp, _path, _path + ".bak");
            else File.Move(tmp, _path);
        }

        public void Delete()
        {
            if (File.Exists(_path)) File.Delete(_path);
            if (File.Exists(_path + ".bak")) File.Delete(_path + ".bak");
        }
    }

    /// <summary>PlayerPrefs is backed by IndexedDB on WebGL and is the supported persistent path there.</summary>
    public sealed class PrefsSaveStorage : ISaveStorage
    {
        readonly string _key;
        public PrefsSaveStorage(string key) => _key = key;
        public string Describe => "PlayerPrefs:" + _key;
        public string Read() => PlayerPrefs.HasKey(_key) ? PlayerPrefs.GetString(_key) : null;
        public void Write(string json) { PlayerPrefs.SetString(_key, json); PlayerPrefs.Save(); }
        public void Delete() { PlayerPrefs.DeleteKey(_key); PlayerPrefs.Save(); }
    }

    public sealed class SaveManager : MonoBehaviour
    {
        public static ISaveStorage StorageOverride; // used by tests so they never touch a real save

        ISaveStorage _storage;
        public SaveData Data { get; private set; } = new SaveData();
        public string Location => _storage?.Describe;

        public void Init()
        {
            _storage = StorageOverride ?? CreateStorage();
            Data = Load(_storage);
        }

        static ISaveStorage CreateStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new PrefsSaveStorage("cosplayrescue.save");
#else
            return new FileSaveStorage(Path.Combine(Application.persistentDataPath, "save.json"));
#endif
        }

        public static SaveData Load(ISaveStorage storage)
        {
            string json = null;
            try { json = storage.Read(); }
            catch (Exception e) { Debug.LogWarning("Save read failed: " + e.Message); }
            var data = Parse(json);
            if (data == null && storage is FileSaveStorage f) data = Parse(f.ReadBackup());
            return data ?? new SaveData();
        }

        public static SaveData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json);
                return d == null ? null : Migrate(d);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save data was unreadable, falling back: " + e.Message);
                return null;
            }
        }

        public static SaveData Migrate(SaveData d)
        {
            // v1 stored reputation on a 0-1000 scale.
            if (d.version < 2 && d.reputation > 100) d.reputation /= 10;
            d.settings ??= new SettingsData();
            d.reputation = Mathf.Clamp(d.reputation, 0, 100);
            d.coins = Mathf.Max(0, d.coins);
            d.version = SaveData.CurrentVersion;
            return d;
        }

        public void Save()
        {
            if (_storage == null) return;
            try { _storage.Write(JsonUtility.ToJson(Data)); }
            catch (Exception e) { Debug.LogWarning("Save write failed: " + e.Message); }
        }

        public void ResetProgress()
        {
            var settings = Data.settings;
            Data = new SaveData { settings = settings };
            Save();
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}

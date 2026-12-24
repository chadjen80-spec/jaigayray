using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    static class Paths
    {
        public const string Root = "Assets/_Mercurialz/";
        public const string Textures = Root + "Art/Textures/", Fonts = Root + "Art/Fonts/", Meshes = Root + "Art/Meshes/",
            Materials = Root + "Materials/", Prefabs = Root + "Prefabs/", Scenes = Root + "Scenes/", Data = Root + "ScriptableObjects/",
            Settings = Root + "Settings/", Audio = Root + "Audio/", Resources = Root + "Resources/";

        /// <summary>Creates the asset, or copies new values into the existing one so references and GUIDs survive regeneration.</summary>
        public static T Save<T>(T obj, string path) where T : Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null)
            {
                AssetDatabase.CreateAsset(obj, path);
                return obj;
            }
            string name = old.name;
            EditorUtility.CopySerialized(obj, old);
            old.name = name;
            EditorUtility.SetDirty(old);
            if (obj != old) Object.DestroyImmediate(obj);
            return old;
        }

        public static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) throw new FileNotFoundException("Missing generated asset: " + path);
            return a;
        }
    }
}

using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mercurialz.EditorTools
{
    /// <summary>Player, quality and render pipeline settings.</summary>
    static class ProjectSetup
    {
        public static void Run()
        {
            PlayerSettings.companyName = "Mercurialz Media & Game";
            PlayerSettings.productName = "Cosplay Rescue";
            PlayerSettings.bundleVersion = "0.2.1";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.mercurialz.cosplayrescue");
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;

            // Gzip with the JavaScript fallback runs on any static host, whatever headers it sends.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Mercurialz";
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.threadsSupport = false;
            // This target turns on JSPI, and with it the first finger tap crashes the page (SuspendError in Unity's touch handler).
            PlayerSettings.WebGL.wasm2023 = false;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            SetInputHandler();
            var low = Pipeline("URP_Low", 0.8f, 1, 1024, 28, false);
            var med = Pipeline("URP_Medium", 1f, 2, 2048, 55, false);
            var high = Pipeline("URP_High", 1f, 4, 4096, 60, true);
            GraphicsSettings.defaultRenderPipeline = med;
            Quality(low, med, high);
            AssetDatabase.SaveAssets();
            Debug.Log("[Mercurialz] Project settings applied");
        }

        static void SetInputHandler()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p != null) p.intValue = 1; // Input System only
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static UniversalRenderPipelineAsset Pipeline(string name, float scale, int msaa, int shadowRes, float shadowDistance, bool soft)
        {
            string rp = Paths.Settings + name + "_Renderer.asset", ap = Paths.Settings + name + ".asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rp);
            }
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap);
            if (a == null)
            {
                a = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(a, ap);
            }
            a.renderScale = scale;
            a.msaaSampleCount = msaa;
            a.shadowDistance = shadowDistance;
            a.shadowCascadeCount = 1;
            a.supportsHDR = false;
            a.useSRPBatcher = true;
            a.supportsCameraDepthTexture = false;
            a.supportsCameraOpaqueTexture = false;
            var so = new SerializedObject(a);
            Set(so, "m_MainLightShadowmapResolution", shadowRes);
            Set(so, "m_SoftShadowsSupported", soft ? 1 : 0);
            Set(so, "m_AdditionalLightsRenderingMode", 0);
            Set(so, "m_MainLightShadowsSupported", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        static void Set(SerializedObject so, string prop, int v)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("[Mercurialz] URP property not found: " + prop); return; }
            if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v;
        }

        static void Quality(params RenderPipelineAsset[] assets)
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var list = so.FindProperty("m_QualitySettings");
            list.arraySize = assets.Length;
            string[] names = { "Low", "Medium", "High" };
            for (int i = 0; i < assets.Length; i++)
            {
                var q = list.GetArrayElementAtIndex(i);
                q.FindPropertyRelative("name").stringValue = names[i];
                q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                q.FindPropertyRelative("vSyncCount").intValue = 1;
                var ex = q.FindPropertyRelative("excludedTargetPlatforms");
                if (ex != null) ex.arraySize = 0;
            }
            so.FindProperty("m_CurrentQuality").intValue = 2;
            var per = so.FindProperty("m_PerPlatformDefaultQuality");
            if (per != null)
                for (int i = 0; i < per.arraySize; i++)
                {
                    var e = per.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("second").intValue = e.FindPropertyRelative("first").stringValue == "Standalone" ? 2 : 1;
                }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

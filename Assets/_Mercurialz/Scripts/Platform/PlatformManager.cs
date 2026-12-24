using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mercurialz
{
    /// <summary>Quality, resolution and platform-specific sharing.</summary>
    public sealed class PlatformManager : MonoBehaviour
    {
        public enum Quality { Low, Medium, High }

        SettingsData _s;
        public static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;
        public Quality Current { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MercurialzCopyText(string text);
        [DllImport("__Internal")] static extern void MercurialzDownload(string name, byte[] data, int length);
#endif

        public void Init(SettingsData s)
        {
            _s = s;
            if (s.quality < 0) s.quality = Application.isMobilePlatform ? (int)Quality.Low : IsWebGL ? (int)Quality.Medium : (int)Quality.High;
            ApplyQuality((Quality)s.quality);
            if (!IsWebGL && !Application.isEditor && s.width > 0) ApplyResolution(s.width, s.height, s.fullscreen);
        }

        public int CrowdLimit => Current switch
        {
            Quality.Low => IsWebGL ? 12 : 16,
            Quality.Medium => IsWebGL ? 20 : 28,
            _ => IsWebGL ? 28 : 42
        };

        public bool CrowdShadows => Current == Quality.High;

        public void ApplyQuality(Quality q)
        {
            Current = q;
            _s.quality = (int)q;
            // Quality levels Low, Medium, High each reference their own URP asset.
            QualitySettings.SetQualityLevel((int)q, true);
            if (IsWebGL) { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; }
            else { QualitySettings.vSyncCount = 1; Application.targetFrameRate = 120; }
        }

        public void ApplyResolution(int w, int h, bool fullscreen)
        {
            _s.width = w; _s.height = h; _s.fullscreen = fullscreen;
            if (IsWebGL) { Screen.fullScreen = fullscreen; return; }
            Screen.SetResolution(w, h, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public void SetFullscreen(bool on)
        {
            _s.fullscreen = on;
            if (IsWebGL) Screen.fullScreen = on;
            else ApplyResolution(_s.width > 0 ? _s.width : Screen.currentResolution.width, _s.height > 0 ? _s.height : Screen.currentResolution.height, on);
        }

        public void CopyText(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            MercurialzCopyText(text);
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }

        /// <summary>Saves the share image. Returns a player-facing location.</summary>
        public string SaveImage(string fileName, byte[] png)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            MercurialzDownload(fileName, png, png.Length);
            return fileName;
#else
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            System.IO.File.WriteAllBytes(path, png);
            return path;
#endif
        }
    }
}

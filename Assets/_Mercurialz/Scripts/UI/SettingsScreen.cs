using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Mercurialz
{
    public sealed class SettingsScreen : ModalScreen
    {
        bool _confirmReset;
        protected override string TitleKey => "menu.settings";
        protected override Vector2 Size => new Vector2(1320, 920);

        protected override void BuildBody(RectTransform body)
        {
            var s = Data.settings;
            float y = 0;
            void Vol(string key, float v, Action<float> set)
            {
                UIKit.Text(body, L.T(key), 30, Palette.Navy, TextAlignmentOptions.Left, true).Place(UIKit.TL, 0, y, 230, 56).Fit();
                UIKit.Slider(body, v, set, Palette.Orange).Place(UIKit.TL, 240, y, 340, 56);
                y -= 72;
            }
            Vol("set.master", s.master, v => s.master = v);
            Vol("set.music", s.music, v => s.music = v);
            Vol("set.sfx", s.sfx, v => s.sfx = v);
            if (GM.Audio.HasVoices) Vol("set.voice", s.voice, v => s.voice = v);
            if (GM.Audio.HasAmbience) Vol("set.ambient", s.ambient, v => s.ambient = v);

            y = 0;
            void Opt(string key, string value, Action next)
            {
                UIKit.Text(body, L.T(key), 30, Palette.Navy, TextAlignmentOptions.Left, true).Place(UIKit.TL, 640, y, 260, 56).Fit();
                UIKit.Button(body, value, Palette.Yellow, () => { next(); if (this != null) Rebuild(); }, 28).Place(UIKit.TL, 910, y, 330, 58);
                y -= 76;
            }
            Opt("set.language", GM.Localization.IsThai ? "ไทย" : "English", () => GM.Localization.SetLanguage(GM.Localization.IsThai ? "en" : "th"));
            if (GM.Localization.IsThai) Opt("set.southern", OnOff(s.southern), () => GM.Localization.SetSouthern(!s.southern));
            Opt("set.quality", L.T("quality." + GM.Platform.Current), () => GM.Platform.ApplyQuality((PlatformManager.Quality)(((int)GM.Platform.Current + 1) % 3)));
            Opt("set.fullscreen", OnOff(Screen.fullScreen), () => GM.Platform.SetFullscreen(!Screen.fullScreen));
            if (!PlatformManager.IsWebGL) Opt("set.resolution", Screen.width + " x " + Screen.height, NextResolution);
            Opt("set.shake", OnOff(s.cameraShake), () => s.cameraShake = !s.cameraShake);

            UIKit.Text(body, L.T(GM.Input.UsingTouch ? "set.controls.touch" : "set.controls"), 27, Palette.NavyLight, TextAlignmentOptions.TopLeft).Place(UIKit.BL, 0, 0, 900, 220).Fit(18);
            UIKit.Button(body, L.T(_confirmReset ? "set.reset.sure" : "set.reset"), _confirmReset ? Palette.Bad : Palette.Muted, () =>
            {
                if (!_confirmReset) { _confirmReset = true; Rebuild(); return; }
                _confirmReset = false;
                GM.Save.ResetProgress();
                GM.Progression.EnsureDefaults();
                Close();
                GM.GoToMenu();
            }, 26, Color.white).Place(UIKit.BR, 0, 0, 330, 66);
        }

        static string OnOff(bool b) => L.T(b ? "ui.on" : "ui.off");

        void NextResolution()
        {
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (r.height >= 720 && !list.Contains(v)) list.Add(v);
            }
            if (list.Count == 0) return;
            int i = list.IndexOf(new Vector2Int(Data.settings.width > 0 ? Data.settings.width : Screen.width, Data.settings.height > 0 ? Data.settings.height : Screen.height));
            var n = list[(i + 1) % list.Count];
            GM.Platform.ApplyResolution(n.x, n.y, Screen.fullScreen);
        }
    }
}

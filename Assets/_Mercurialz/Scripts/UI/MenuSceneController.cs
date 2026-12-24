using System.Collections;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Opens the right page for a menu scene and gives it access to the 3D stage behind the UI.</summary>
    public sealed class MenuSceneController : MonoBehaviour
    {
        public enum Kind { Splash, MainMenu, CharacterSelection, Headquarters, Results }

        public Kind kind;
        public CharacterVisual hero;
        public CharacterVisual[] extras = new CharacterVisual[0];

        public MenuScreen Screen { get; private set; }

        IEnumerator Start()
        {
            var gm = GameManager.Instance;
            var canvas = UIKit.Canvas("MenuCanvas", 1);
            gm.Audio.Ambience(kind == Kind.Headquarters ? 0.25f : 0);
            if (kind != Kind.Splash) gm.Audio.Music(MusicTrack.Menu);
            gm.State.Set(kind switch
            {
                Kind.Splash => GameState.Boot, Kind.Headquarters => GameState.Headquarters, Kind.Results => GameState.Results, _ => GameState.Menu
            });
            if (hero != null) hero.Apply(gm.Progression.PlayerLook());
            var root = canvas.transform;
            var go = UIKit.Rect(root, "Page").gameObject;
            Screen = kind switch
            {
                Kind.Splash => go.AddComponent<SplashScreenPage>(),
                Kind.MainMenu => go.AddComponent<MainMenuScreen>(),
                Kind.CharacterSelection => go.AddComponent<CharacterSelectScreen>(),
                Kind.Headquarters => go.AddComponent<HeadquartersScreen>(),
                _ => (MenuScreen)go.AddComponent<ResultsScreen>()
            };
            Screen.Scene = this;
            Screen.Rebuild();
            yield break;
        }
    }
}

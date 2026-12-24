using UnityEngine;

namespace Mercurialz
{
    /// <summary>One short contextual tip at a time, driven by what the player is actually doing.</summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        IncidentManager _m;
        HudController _hud;
        string _shown;

        public void Init(IncidentManager m, HudController hud)
        {
            _m = m; _hud = hud;
            GameManager.Instance.UI.Toast(L.T("tut.alert"), Palette.Bad, Sfx.Notify);
        }

        /// <summary>Shows the current tip again after the HUD was rebuilt.</summary>
        public void Refresh() => _shown = null;

        void Update()
        {
            string key = null;
            var input = GameManager.Instance.Input;
            object arg = "";
            switch (_m.Phase)
            {
                case MissionPhase.Report: key = _m.Player.Speed < 0.5f ? "tut.move" : "tut.report"; arg = input.Label(GameAction.Interact); break;
                case MissionPhase.Investigate:
                    key = _m.Evidence.HasEnough ? "tut.identify" : "tut.evidence";
                    arg = input.Label(_m.Evidence.HasEnough ? GameAction.Report : GameAction.Interact);
                    break;
                case MissionPhase.Confront: key = "tut.confront"; break;
                case MissionPhase.Chase:
                    key = _m.Suspect.DistanceToPlayer < 3f ? "tut.intercept" : "tut.chase";
                    arg = input.Label(_m.Suspect.DistanceToPlayer < 3f ? GameAction.Interact : GameAction.Dash);
                    break;
                case MissionPhase.Submit: key = "tut.submit"; arg = input.Label(GameAction.Interact); break;
            }
            if (input.UsingTouch && (key == "tut.move" || key == "tut.chase")) key += ".touch";
            if (key == _shown) return;
            _shown = key;
            _hud.ShowTip(key == null ? null : L.F(key, arg));
        }
    }
}

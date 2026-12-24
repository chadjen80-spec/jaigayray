using System;
using UnityEngine;

namespace Mercurialz
{
    public enum GameState { Boot, Menu, Headquarters, Mission, Results }

    /// <summary>High-level state plus a reference-counted pause, so the phone and pause menu can overlap safely.</summary>
    public sealed class GameStateManager : MonoBehaviour
    {
        int _pauses;
        public GameState State { get; private set; } = GameState.Boot;
        public bool IsPaused => _pauses > 0;
        public event Action<GameState> Changed;

        public void Set(GameState s)
        {
            State = s;
            ClearPause();
            Changed?.Invoke(s);
        }

        public void PushPause() { _pauses++; Time.timeScale = 0; }
        public void PopPause()
        {
            _pauses = Mathf.Max(0, _pauses - 1);
            if (_pauses == 0) Time.timeScale = 1;
        }
        public void ClearPause() { _pauses = 0; Time.timeScale = 1; }
    }
}

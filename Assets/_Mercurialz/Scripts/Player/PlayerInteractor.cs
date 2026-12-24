using UnityEngine;

namespace Mercurialz
{
    public sealed class PlayerInteractor : MonoBehaviour
    {
        PlayerController _player;
        public Interactable Current { get; private set; }
        void Awake() => _player = GetComponent<PlayerController>();

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State.IsPaused) return;
            Current = _player.ControlEnabled && !_player.IsStunned ? Interactable.Best(transform.position) : null;
            if (Current != null && gm.Input.Down(GameAction.Interact)) Current.Action();
        }
    }
}

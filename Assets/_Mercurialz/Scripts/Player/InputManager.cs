using UnityEngine;
using UnityEngine.InputSystem;

namespace Mercurialz
{
    /// <summary>Extra input source (touch controls, QA autopilot). It is merged with keyboard and gamepad.</summary>
    public interface IVirtualInput
    {
        Vector2 Move { get; }
        bool Sprint { get; }
        /// <summary>Returns true once per press.</summary>
        bool Consume(GameAction action);
    }

    public enum GameAction { Dash, Interact, Ability, Report, Map, Pause }

    public sealed class InputManager : MonoBehaviour
    {
        InputActionMap _map;
        InputAction _move, _sprint, _zoom;
        readonly InputAction[] _actions = new InputAction[6];
        readonly InputAction[] _slots = new InputAction[6];
        readonly bool[] _virtual = new bool[6];

        int _touchSlot = -1;

        public IVirtualInput Virtual { get; set; }
        public TouchControls Touch { get; set; }
        public bool UsingGamepad { get; private set; }
        public bool UsingTouch { get; private set; }
        /// <summary>Raised when the player moves between touch and keyboard or gamepad, so the HUD can change layout.</summary>
        public event System.Action SchemeChanged;

        public void SetTouch(bool on)
        {
            if (UsingTouch == on) return;
            UsingTouch = on;
            SchemeChanged?.Invoke();
        }

        public void Init()
        {
            _map = new InputActionMap("Gameplay");
            _move = _map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");
            _sprint = Button("Sprint", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/rightTrigger", "<Gamepad>/leftStickPress");
            _zoom = _map.AddAction("Zoom", InputActionType.Value);
            _zoom.AddBinding("<Mouse>/scroll/y");
            _zoom.AddBinding("<Gamepad>/dpad/y");
            _actions[(int)GameAction.Dash] = Button("Dash", "<Keyboard>/space", "<Gamepad>/buttonEast");
            _actions[(int)GameAction.Interact] = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            _actions[(int)GameAction.Ability] = Button("Ability", "<Keyboard>/q", "<Gamepad>/buttonWest");
            _actions[(int)GameAction.Report] = Button("Report", "<Keyboard>/r", "<Gamepad>/buttonNorth");
            _actions[(int)GameAction.Map] = Button("Map", "<Keyboard>/tab", "<Gamepad>/select");
            _actions[(int)GameAction.Pause] = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            for (int i = 0; i < _slots.Length; i++) _slots[i] = Button("Slot" + (i + 1), "<Keyboard>/" + (i + 1));
            _slots[5].AddBinding("<Gamepad>/rightShoulder"); // cycles, see SlotPressed
            _map.Enable();
            UsingTouch = Application.isMobilePlatform;
        }

        InputAction Button(string n, params string[] bindings)
        {
            var a = _map.AddAction(n, InputActionType.Button);
            foreach (var b in bindings) a.AddBinding(b);
            return a;
        }

        void OnDestroy() => _map?.Dispose();

        void Update()
        {
            if (_map == null) return;
            for (int i = 0; i < _virtual.Length; i++)
            {
                bool a = Virtual != null && Virtual.Consume((GameAction)i), b = Touch != null && Touch.Consume((GameAction)i);
                _virtual[i] = a || b;
            }
            _touchSlot = Touch != null ? Touch.ConsumeSlot() : -1;
            var gp = Gamepad.current;
            if (gp != null && (gp.leftStick.ReadValue().sqrMagnitude > 0.2f || gp.buttonSouth.wasPressedThisFrame)) UsingGamepad = true;
            bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            if (key) UsingGamepad = false;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) { UsingGamepad = false; SetTouch(true); }
            else if (key || UsingGamepad) SetTouch(false);
        }

        public Vector2 Move
        {
            get
            {
                var v = _move.ReadValue<Vector2>();
                if (Virtual != null && v.sqrMagnitude < 0.01f) v = Virtual.Move;
                if (Touch != null && v.sqrMagnitude < 0.01f) v = Touch.Move;
                return Vector2.ClampMagnitude(v, 1);
            }
        }

        public bool Sprint => _sprint.IsPressed() || (Virtual != null && Virtual.Sprint) || (Touch != null && Touch.Sprint);
        public float Zoom => Mathf.Clamp(_zoom.ReadValue<float>(), -1, 1);
        public bool Down(GameAction a) => _virtual[(int)a] || _actions[(int)a].WasPressedThisFrame();

        /// <summary>Ability slot 0-5, -2 to cycle (gamepad), or -1 for none.</summary>
        public int SlotPressed()
        {
            if (_touchSlot >= 0) return _touchSlot;
            if (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame) return -2;
            for (int i = 0; i < _slots.Length; i++) if (_slots[i].WasPressedThisFrame()) return i;
            return -1;
        }

        public string Label(GameAction a)
        {
            if (UsingTouch) return L.T("touch." + a);
            if (UsingGamepad)
                return a switch { GameAction.Dash => "B", GameAction.Interact => "A", GameAction.Ability => "X", GameAction.Report => "Y", GameAction.Map => "VIEW", _ => "MENU" };
            return a switch { GameAction.Dash => "SPACE", GameAction.Interact => "E", GameAction.Ability => "Q", GameAction.Report => "R", GameAction.Map => "TAB", _ => "ESC" };
        }
    }
}

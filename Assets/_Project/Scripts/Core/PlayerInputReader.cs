using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================
// PlayerInputReader
// PURPOSE: Reads ONE player's controls (keyboard and/or gamepad) with the
//          Input System and gives other scripts simple values:
//          Move, Depth, FireHeld, BoostHeld, Ability1Pressed, and so on.
//          Keys: Endless Run W A S D / Left Shift boost / Space fire (no mouse).
//                Player 1 W A S D / G boost / F fire / Q E up-down / Z X C abilities.
//                Player 2 I J K L / ; boost / H fire / U O distance / B N M abilities.
//          It builds its own input actions in code, so there is no
//          .inputactions asset to set up, and it picks devices by itself:
//            Endless Run (single player): left keyboard keys + any gamepad.
//            Versus Player 1: left keyboard keys (+ 2nd gamepad if two are connected).
//            Versus Player 2: right-hand keyboard keys + 1st gamepad.
//          Plugging a gamepad in or out re-assigns devices automatically.
// ATTACH TO: Player (EndlessRun), Player 1 and Player 2 (VersusArena, from the
//            Duel Ship Green and Duel Ship Orange prefabs).
// =============================================================
[DefaultExecutionOrder(-100)]
public class PlayerInputReader : MonoBehaviour
{
    public enum KeyboardLayout { None, LeftSide, RightSide }

    [Tooltip("0 = Player 1, 1 = Player 2.")]
    [SerializeField, Range(0, 1)] private int playerIndex = 0;
    [Tooltip("Tick for Endless Run: the left keys AND any gamepad control this player.")]
    [SerializeField] private bool singlePlayer = true;

    public int PlayerIndex => playerIndex;
    public string DeviceDescription { get; private set; } = "";

    // ---- Values other scripts read ----
    public Vector2 Move => Read2(move);
    public float Depth => Read1(depth);
    public bool FireHeld => IsHeld(fire);
    public bool BoostHeld => IsHeld(boost);
    public bool FirePressed => Pressed(fire);
    public bool BoostPressed => Pressed(boost);
    public bool Ability1Pressed => Pressed(ability1);
    public bool Ability2Pressed => Pressed(ability2);
    public bool UltimatePressed => Pressed(ultimate);
    public bool PausePressed => Pressed(pause);
    public bool BackPressed => Pressed(back);

    private InputActionMap map;
    private InputAction move, depth, fire, boost, ability1, ability2, ultimate, pause, back;

    void OnEnable()
    {
        Build();
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        Teardown();
    }

    /// <summary>Lets scripts switch between single player and Versus at runtime.</summary>
    public void Setup(int index, bool isSinglePlayer)
    {
        playerIndex = index;
        singlePlayer = isSinglePlayer;
        if (isActiveAndEnabled) Build();
    }

    void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (!(device is Gamepad)) return;
        if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed) Build();
    }

    void Build()
    {
        Teardown();

        KeyboardLayout keys = playerIndex == 0 ? KeyboardLayout.LeftSide : KeyboardLayout.RightSide;
        List<InputDevice> devices = new List<InputDevice>();
        if (Keyboard.current != null) devices.Add(Keyboard.current);

        // Decide which gamepad (if any) belongs to this player.
        var pads = Gamepad.all;
        Gamepad myPad = null;
        bool anyPad = false;
        if (singlePlayer) anyPad = true;
        else if (playerIndex == 1 && pads.Count >= 1) myPad = pads[0];
        else if (playerIndex == 0 && pads.Count >= 2) myPad = pads[1];

        if (anyPad) devices.AddRange(pads);
        else if (myPad != null) devices.Add(myPad);

        map = new InputActionMap("Player " + (playerIndex + 1));
        move = map.AddAction("Move", InputActionType.Value);
        depth = map.AddAction("Depth", InputActionType.Value);
        fire = map.AddAction("Fire", InputActionType.Button);
        boost = map.AddAction("Boost", InputActionType.Button);
        ability1 = map.AddAction("Ability 1", InputActionType.Button);
        ability2 = map.AddAction("Ability 2", InputActionType.Button);
        ultimate = map.AddAction("Ultimate", InputActionType.Button);
        pause = map.AddAction("Pause", InputActionType.Button);
        back = map.AddAction("Back", InputActionType.Button);

        if (keys == KeyboardLayout.LeftSide) BindLeftKeys();
        else BindRightKeys();
        if (anyPad || myPad != null) BindGamepad();

        map.devices = devices.ToArray();
        map.Enable();

        string padText = anyPad ? (pads.Count > 0 ? " + gamepad" : "") : (myPad != null ? " + " + myPad.displayName : "");
        DeviceDescription = (keys == KeyboardLayout.LeftSide ? "Keyboard (WASD)" : "Keyboard (IJKL)") + padText;
    }

    void Teardown()
    {
        if (map == null) return;
        map.Disable();
        map.Dispose();
        map = null;
    }

    // Player 1 / Endless Run: W A S D move, Left Shift or G boost, Space (Endless) or F (Versus) fire, Q / E up / down,
    // Z X C abilities, Esc pause.
    void BindLeftKeys()
    {
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        depth.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/e").With("Positive", "<Keyboard>/q");
        if (singlePlayer)
        {
            // Endless Run: Space fires (keyboard only, no mouse).
            fire.AddBinding("<Keyboard>/space");
        }
        else fire.AddBinding("<Keyboard>/f");      // Versus Player 1
        boost.AddBinding("<Keyboard>/leftShift");   // Endless Run throttle
        boost.AddBinding("<Keyboard>/g");
        ability1.AddBinding("<Keyboard>/z");
        ability2.AddBinding("<Keyboard>/x");
        ultimate.AddBinding("<Keyboard>/c");
        pause.AddBinding("<Keyboard>/escape");
        pause.AddBinding("<Keyboard>/p");           // browsers use Esc to leave fullscreen, so P pauses too
        back.AddBinding("<Keyboard>/escape");
        back.AddBinding("<Keyboard>/backspace");
    }

    // Player 2: I J K L move, ; boost, H fire, U / O up / down,
    // B N M abilities, Esc pause, Backspace back.
    void BindRightKeys()
    {
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/i").With("Down", "<Keyboard>/k")
            .With("Left", "<Keyboard>/j").With("Right", "<Keyboard>/l");
        depth.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/o").With("Positive", "<Keyboard>/u");
        fire.AddBinding("<Keyboard>/h");
        boost.AddBinding("<Keyboard>/semicolon");
        ability1.AddBinding("<Keyboard>/b");
        ability2.AddBinding("<Keyboard>/n");
        ultimate.AddBinding("<Keyboard>/m");
        pause.AddBinding("<Keyboard>/escape");
        pause.AddBinding("<Keyboard>/p");
        back.AddBinding("<Keyboard>/backspace");
    }

    void BindGamepad()
    {
        move.AddBinding("<Gamepad>/leftStick");
        move.AddBinding("<Gamepad>/dpad");
        depth.AddBinding("<Gamepad>/rightStick/y");
        depth.AddCompositeBinding("1DAxis")
            .With("Negative", "<Gamepad>/leftShoulder").With("Positive", "<Gamepad>/rightShoulder");
        fire.AddBinding("<Gamepad>/rightTrigger");
        boost.AddBinding("<Gamepad>/buttonSouth");
        ability1.AddBinding("<Gamepad>/buttonWest");
        ability2.AddBinding("<Gamepad>/buttonNorth");
        ultimate.AddBinding("<Gamepad>/buttonEast");
        pause.AddBinding("<Gamepad>/start");
        back.AddBinding("<Gamepad>/buttonEast");
    }

    // ---- Safe readers (return nothing while the map is being rebuilt) ----
    Vector2 Read2(InputAction a) => a != null && a.enabled ? Vector2.ClampMagnitude(a.ReadValue<Vector2>(), 1f) : Vector2.zero;
    float Read1(InputAction a) => a != null && a.enabled ? Mathf.Clamp(a.ReadValue<float>(), -1f, 1f) : 0f;
    bool IsHeld(InputAction a) => a != null && a.enabled && a.IsPressed();
    bool Pressed(InputAction a) => a != null && a.enabled && a.WasPressedThisFrame();
}

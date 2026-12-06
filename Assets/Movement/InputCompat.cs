using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Works whether your project uses the old Input Manager, the new Input System package,
/// or both. This means the scripts compile in ANY Unity 6 project with no setup.
///
/// Unity defines these automatically:
///   ENABLE_INPUT_SYSTEM        — the Input System package is active
///   ENABLE_LEGACY_INPUT_MANAGER — the old Input Manager is active
///
/// You do not need to change anything. Just import and press Play.
/// </summary>
public static class InputCompat
{
    // New Input System reports raw pixel deltas; the legacy path reports small scaled ones.
    // This shrinks the new path so both feel identical.
    private const float NewSystemLookScale = 0.05f;

    // New Input System reports 120 per wheel notch; legacy reports 0.1 per notch.
    private const float NewSystemScrollScale = 1f / 120f;
    private const float LegacyScrollScale = 10f;

    // ------------------------------------------------------------------
    //  MOVEMENT
    // ------------------------------------------------------------------

    /// <summary>WASD or arrows, plus the left stick. Returns -1..1 on each axis.</summary>
    public static Vector2 Move()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        float x = 0f, y = 0f;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
        }

        var gp = Gamepad.current;
        if (gp != null)
        {
            Vector2 stick = gp.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.02f)
            {
                x += stick.x;
                y += stick.y;
            }
        }

        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
        var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        return Vector2.ClampMagnitude(v, 1f);
#endif
    }

    // ------------------------------------------------------------------
    //  LOOK
    // ------------------------------------------------------------------

    /// <summary>Mouse movement this frame, already scaled. Multiply by sensitivity.</summary>
    public static Vector2 Look()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = Mouse.current;
        if (mouse == null) return Vector2.zero;
        return mouse.delta.ReadValue() * NewSystemLookScale;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
    }

    /// <summary>
    /// Right stick, deadzoned, range -1..1. This is a HELD direction, not a delta,
    /// so the caller must multiply by degrees-per-second and deltaTime.
    /// </summary>
    public static Vector2 LookGamepad()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var gp = Gamepad.current;
        if (gp == null) return Vector2.zero;

        Vector2 stick = gp.rightStick.ReadValue();
        float mag = stick.magnitude;
        if (mag < 0.15f) return Vector2.zero;   // radial deadzone

        float scaled = Mathf.InverseLerp(0.15f, 1f, Mathf.Min(mag, 1f));
        return stick.normalized * scaled;
#else
        return Vector2.zero;
#endif
    }

    // ------------------------------------------------------------------
    //  ZOOM
    // ------------------------------------------------------------------

    /// <summary>Wheel this frame. Roughly +1 or -1 per notch on both backends.</summary>
    public static float Scroll()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = Mouse.current;
        return mouse == null ? 0f : mouse.scroll.ReadValue().y * NewSystemScrollScale;
#else
        return Input.GetAxisRaw("Mouse ScrollWheel") * LegacyScrollScale;
#endif
    }

    // ------------------------------------------------------------------
    //  MODIFIERS (held)
    // ------------------------------------------------------------------

    public static bool ShiftHeld()  => ModifierHeld("LeftShift", Modifier.Shift);
    public static bool WalkHeld()   => ModifierHeld("LeftAlt", Modifier.Alt);
    public static bool CrouchHeld() => ModifierHeld("LeftControl", Modifier.Ctrl);
    public static bool RightHeld()  => ModifierHeld("Fire2", Modifier.RightMouse);
    public static bool JumpHeld()   => ModifierHeld("space", Modifier.Space);

    // ------------------------------------------------------------------
    //  BUTTONS (pressed this frame)
    // ------------------------------------------------------------------

    // ---- PET: one key, tap to attack and hold to recall ----

    public static bool PetHeld()    => ModifierHeld("q", Modifier.Pet);
    public static bool PetPressed() => PressedThisFrame(Action.Pet);

    public static bool JumpPressed()   => PressedThisFrame(Action.Jump);

    // ---- COMBAT ----

    /// <summary>Tap to lock onto the nearest enemy, tap again to release.</summary>
    public static bool LockPressed() => PressedThisFrame(Action.Lock);

    /// <summary>Dodge. Has a 0.2 s input buffer in PlayerFacing.</summary>
    public static bool DodgePressed() => PressedThisFrame(Action.Dodge);
    public static bool ClickPressed()  => PressedThisFrame(Action.LeftClick);
    public static bool EscapePressed() => PressedThisFrame(Action.Escape);

    /// <summary>L opens and closes the discovery log.</summary>
    public static bool LogPressed() => PressedThisFrame(Action.Log);

    // ------------------------------------------------------------------
    //  ABILITIES (§8) — one key per action, no menus in combat
    // ------------------------------------------------------------------
    //  J = Strike 1 (light chain) · K = Strike 2 (special) · U = Ward (parry)
    //  I = Restore (heal) · O = Call. Chosen to sit in the JKL-adjacent right-hand
    //  cluster so combat keys never collide with movement (WASD), camera (mouse),
    //  dodge (right click), lock (Tab) or log (L).

    public static bool Strike1Pressed()  => PressedThisFrame(Action.Strike1);
    public static bool Strike2Pressed()  => PressedThisFrame(Action.Strike2);
    public static bool WardPressed()     => PressedThisFrame(Action.Ward);
    public static bool RestorePressed()  => PressedThisFrame(Action.Restore);
    public static bool CallPressed()     => PressedThisFrame(Action.Call);

    private enum Modifier { Shift, Alt, Ctrl, Space, RightMouse, Pet }
    private enum Action
    {
        Jump, LeftClick, Escape, Pet, Lock, Dodge, Log,
        Strike1, Strike2, Ward, Restore, Call
    }

    private static bool ModifierHeld(string legacyName, Modifier mod)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var kb = Keyboard.current;
        var ms = Mouse.current;

        switch (mod)
        {
            case Modifier.Shift:
                // BOTH shifts, so either hand works.
                return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            case Modifier.Alt:
                return kb != null && (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed);
            case Modifier.Ctrl:
                return kb != null && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            case Modifier.Space:
                return kb != null && kb.spaceKey.isPressed;
            case Modifier.RightMouse:
                return ms != null && ms.rightButton.isPressed;
            case Modifier.Pet:
                return kb != null && kb.qKey.isPressed;
            default:
                return false;
        }
#else
        switch (mod)
        {
            case Modifier.Space:      return Input.GetKey(KeyCode.Space);
            case Modifier.RightMouse: return Input.GetMouseButton(1);
            default:                  return Input.GetKey(legacyName);
        }
#endif
    }

    private static bool PressedThisFrame(Action action)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var kb = Keyboard.current;
        var ms = Mouse.current;

        switch (action)
        {
            case Action.Jump:      return kb != null && kb.spaceKey.wasPressedThisFrame;
            case Action.Escape:    return kb != null && kb.escapeKey.wasPressedThisFrame;
            case Action.Log:       return kb != null && kb.lKey.wasPressedThisFrame;
            case Action.LeftClick: return ms != null && ms.leftButton.wasPressedThisFrame;
            case Action.Pet:       return kb != null && kb.qKey.wasPressedThisFrame;
            case Action.Lock:      return kb != null && kb.tabKey.wasPressedThisFrame;
            case Action.Dodge:     return ms != null && ms.rightButton.wasPressedThisFrame;
            case Action.Strike1:   return kb != null && kb.jKey.wasPressedThisFrame;
            case Action.Strike2:   return kb != null && kb.kKey.wasPressedThisFrame;
            case Action.Ward:      return kb != null && kb.uKey.wasPressedThisFrame;
            case Action.Restore:   return kb != null && kb.iKey.wasPressedThisFrame;
            case Action.Call:      return kb != null && kb.oKey.wasPressedThisFrame;
            default: return false;
        }
#else
        switch (action)
        {
            case Action.Jump:      return Input.GetKeyDown(KeyCode.Space);
            case Action.Escape:    return Input.GetKeyDown(KeyCode.Escape);
            case Action.Log:       return Input.GetKeyDown(KeyCode.L);
            case Action.LeftClick: return Input.GetMouseButtonDown(0);
            case Action.Pet:       return Input.GetKeyDown(KeyCode.Q);
            case Action.Lock:      return Input.GetKeyDown(KeyCode.Tab);
            case Action.Dodge:     return Input.GetMouseButtonDown(1);
            case Action.Strike1:   return Input.GetKeyDown(KeyCode.J);
            case Action.Strike2:   return Input.GetKeyDown(KeyCode.K);
            case Action.Ward:      return Input.GetKeyDown(KeyCode.U);
            case Action.Restore:   return Input.GetKeyDown(KeyCode.I);
            case Action.Call:      return Input.GetKeyDown(KeyCode.O);
            default: return false;
        }
#endif
    }
}

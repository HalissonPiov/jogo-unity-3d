using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Camada fina de entrada de teclado. Funciona tanto com o Input Manager
/// antigo quanto com o novo Input System (caso o projeto esteja configurado
/// para usar apenas o novo sistema).
/// </summary>
public static class GameInput
{
    public static bool Held(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var kb = Keyboard.current;
        Key k = Map(key);
        return kb != null && k != Key.None && kb[k].isPressed;
#else
        return Input.GetKey(key);
#endif
    }

    public static bool Down(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var kb = Keyboard.current;
        Key k = Map(key);
        return kb != null && k != Key.None && kb[k].wasPressedThisFrame;
#else
        return Input.GetKeyDown(key);
#endif
    }

    public static bool Up(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var kb = Keyboard.current;
        Key k = Map(key);
        return kb != null && k != Key.None && kb[k].wasReleasedThisFrame;
#else
        return Input.GetKeyUp(key);
#endif
    }

    /// <summary>-1 (esquerda), 0 ou 1 (direita) usando A/D ou setas.</summary>
    public static float Horizontal
    {
        get
        {
            float h = 0f;
            if (Held(KeyCode.A) || Held(KeyCode.LeftArrow)) h -= 1f;
            if (Held(KeyCode.D) || Held(KeyCode.RightArrow)) h += 1f;
            return h;
        }
    }

    public static bool JumpDown => Down(KeyCode.Space) || Down(KeyCode.W);
    public static bool JumpHeld => Held(KeyCode.Space) || Held(KeyCode.W);
    public static bool CrouchHeld => Held(KeyCode.S) || Held(KeyCode.DownArrow);
    public static bool ConfirmDown => Down(KeyCode.Return) || Down(KeyCode.KeypadEnter);

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Key Map(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.A: return Key.A;
            case KeyCode.C: return Key.C;
            case KeyCode.D: return Key.D;
            case KeyCode.W: return Key.W;
            case KeyCode.S: return Key.S;
            case KeyCode.E: return Key.E;
            case KeyCode.H: return Key.H;
            case KeyCode.Q: return Key.Q;
            case KeyCode.T: return Key.T;
            case KeyCode.J: return Key.J;
            case KeyCode.K: return Key.K;
            case KeyCode.L: return Key.L;
            case KeyCode.M: return Key.M;
            case KeyCode.P: return Key.P;
            case KeyCode.R: return Key.R;
            case KeyCode.Space: return Key.Space;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.Return: return Key.Enter;
            case KeyCode.KeypadEnter: return Key.NumpadEnter;
            case KeyCode.Alpha1: return Key.Digit1;
            case KeyCode.Alpha2: return Key.Digit2;
            case KeyCode.LeftArrow: return Key.LeftArrow;
            case KeyCode.RightArrow: return Key.RightArrow;
            case KeyCode.UpArrow: return Key.UpArrow;
            case KeyCode.DownArrow: return Key.DownArrow;
            default: return Key.None;
        }
    }
#endif
}

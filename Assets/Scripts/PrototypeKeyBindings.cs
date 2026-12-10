using UnityEngine;
using UnityEngine.InputSystem;

public static class PrototypeKeyBindings
{
    public enum Action
    {
        MoveForward,
        MoveBackward,
        MoveLeft,
        MoveRight,
        Run,
        Crouch,
        Interact
    }

    private static string GetPreferenceKey(Action action)
    {
        return "TurkiyeAfet.KeyBinding." + action;
    }

    public static Key GetDefaultKey(Action action)
    {
        switch (action)
        {
            case Action.MoveForward: return Key.W;
            case Action.MoveBackward: return Key.S;
            case Action.MoveLeft: return Key.A;
            case Action.MoveRight: return Key.D;
            case Action.Run: return Key.LeftShift;
            case Action.Crouch: return Key.C;
            case Action.Interact: return Key.E;
            default: return Key.None;
        }
    }

    public static Key GetKey(Action action)
    {
        int saved = PlayerPrefs.GetInt(GetPreferenceKey(action), (int)GetDefaultKey(action));
        Key key = (Key)saved;
        return key == Key.None ? GetDefaultKey(action) : key;
    }

    public static bool TrySetKey(Action action, Key key)
    {
        if (key == Key.None || key == Key.Escape)
            return false;

        foreach (Action other in System.Enum.GetValues(typeof(Action)))
        {
            if (other != action && GetKey(other) == key)
                return false;
        }

        PlayerPrefs.SetInt(GetPreferenceKey(action), (int)key);
        PlayerPrefs.Save();
        return true;
    }

    public static string GetInteractLabel()
    {
        return GetLabel(Action.Interact) + " / Sol tık";
    }

    public static string GetInteractBracketLabel()
    {
        return "[" + GetInteractLabel() + "]";
    }

    public static string GetInteractOrMousePhrase()
    {
        return GetLabel(Action.Interact) + " veya sol tık";
    }

    public static string GetInteractOrMouseAction()
    {
        return GetLabel(Action.Interact) + " veya sol tıkla";
    }

    public static string GetInteractOrMouseAccusative()
    {
        return GetLabel(Action.Interact) + " veya sol tıkı";
    }

    public static string GetLabel(Action action)
    {
        Key key = GetKey(action);
        string label = key.ToString().ToUpperInvariant();
        return label.Replace("LEFT", "SOL ").Replace("RIGHT", "SAĞ ");
    }
}

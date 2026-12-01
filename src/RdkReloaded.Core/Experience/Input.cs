namespace RdkReloaded.Experience;

[Flags]
public enum InputButton
{
    None = 0, Up = 1, Down = 2, Left = 4, Right = 8, Confirm = 16, Back = 32, QuickMenu = 64, Cancel = 128, SecretAbout = 256
}

/// <summary>Platform adapters translate XInput/keyboard events into these semantic actions. Guide interception is intentionally not assumed.</summary>
public sealed class InputRouter
{
    public InputButton FromKeyboard(ConsoleKey key) => key switch
    {
        ConsoleKey.UpArrow or ConsoleKey.W => InputButton.Up,
        ConsoleKey.DownArrow or ConsoleKey.S => InputButton.Down,
        ConsoleKey.LeftArrow or ConsoleKey.A => InputButton.Left,
        ConsoleKey.RightArrow or ConsoleKey.D => InputButton.Right,
        ConsoleKey.Enter or ConsoleKey.Spacebar => InputButton.Confirm,
        ConsoleKey.Escape or ConsoleKey.Backspace => InputButton.Back,
        ConsoleKey.Tab => InputButton.QuickMenu,
        ConsoleKey.H => InputButton.SecretAbout,
        _ => InputButton.None
    };
}

namespace Sharp86.Host;

/// <summary>Kind of an input event coming from the host window.</summary>
public enum InputKind
{
    /// <summary>A key was pressed (repeated while it is held).</summary>
    KeyDown,

    /// <summary>A key was released.</summary>
    KeyUp,

    /// <summary>A character was typed.</summary>
    Char,

    /// <summary>The mouse was moved.</summary>
    MouseMove,

    /// <summary>A mouse button was pressed.</summary>
    MouseDown,

    /// <summary>A mouse button was released.</summary>
    MouseUp,

    /// <summary>The mouse wheel was turned.</summary>
    Wheel,

    /// <summary>The user closed the window.</summary>
    Close,
}

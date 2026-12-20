namespace Sharp86.Host;

/// <summary>
/// An input event. Keys use Windows virtual-key codes (<paramref name="Code"/>); mouse events carry the position in
/// pixels of the last presented frame (<paramref name="X"/>, <paramref name="Y"/>), the button (0 left, 1 right,
/// 2 middle) or the wheel delta (120 per notch) in <paramref name="Code"/>. <paramref name="DX"/>/<paramref name="DY"/>
/// are the movement since the last event in frame pixels (used in relative mouse mode).
/// </summary>
/// <param name="Kind">What happened.</param>
/// <param name="Code">Virtual-key code, mouse button or wheel delta.</param>
/// <param name="X">Horizontal mouse position in frame pixels.</param>
/// <param name="Y">Vertical mouse position in frame pixels.</param>
/// <param name="Char">Typed character (<see cref="InputKind.Char"/>).</param>
/// <param name="DX">Horizontal mouse movement in frame pixels.</param>
/// <param name="DY">Vertical mouse movement in frame pixels.</param>
public readonly record struct InputEvent(InputKind Kind, int Code = 0, int X = 0, int Y = 0, char Char = '\0', int DX = 0, int DY = 0);

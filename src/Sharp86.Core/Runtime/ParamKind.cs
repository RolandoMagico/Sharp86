namespace Sharp86.Runtime;

/// <summary>How a parameter of an API method is read from the guest stack.</summary>
public enum ParamKind
{
    /// <summary>The <see cref="ApiCall"/> itself; takes nothing from the stack.</summary>
    Call,

    /// <summary>Tells the W version from the A version (<see cref="ExportAnsiAndWideAttribute"/>); takes nothing from the stack.</summary>
    Wide,

    /// <summary>Unsigned 32-bit integer or pointer.</summary>
    U32,

    /// <summary>Signed 32-bit integer.</summary>
    I32,

    /// <summary>32-bit BOOL; every value except 0 is true.</summary>
    Bool,

    /// <summary>Double (8 bytes).</summary>
    F64,

    /// <summary>Float (4 bytes).</summary>
    F32,

    /// <summary>Signed 64-bit integer.</summary>
    I64,

    /// <summary>Unsigned 64-bit integer.</summary>
    U64,
}

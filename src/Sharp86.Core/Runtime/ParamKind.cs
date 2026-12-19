namespace Sharp86.Runtime;

/// <summary>How a parameter of an API method is read from the guest stack.</summary>
public enum ParamKind
{
    Call,
    U32,
    I32,
    Bool,
    F64,
    F32,
    I64,
    U64,
}

using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Ole32;

/// <summary>COM error codes and GUID helpers of ole32 (no exports).</summary>
public static partial class Ole32Shared
{
    public const uint S_OK = 0, S_FALSE = 1, E_NOTIMPL = 0x80004001, E_NOINTERFACE = 0x80004002, E_POINTER = 0x80004003,
        E_FAIL = 0x80004005, E_INVALIDARG = 0x80070057, E_OUTOFMEMORY = 0x8007000E, REGDB_E_CLASSNOTREG = 0x80040154, CO_E_CLASSSTRING = 0x800401F3;

    public static Guid ReadGuid(uint p) => new(M.ReadBytes(p, 16));
    public static void WriteGuid(uint p, Guid g) => M.Write(p, g.ToByteArray());
    public static string GuidText(Guid g) => "{" + g.ToString("D").ToUpperInvariant() + "}";

    /// <summary>True while COM is initialized (CoInitialize returns S_FALSE when called again).</summary>
    public static int InitCount;
}

using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: formatted input.</content>
public static partial class Msvcrt
{
    public static CFormat.ScanInput FileInput(uint f) => new(() => FileGetc(f), c => ungetc(c, f));

    public static CFormat.ScanInput StringInput(uint s, bool wide, int max = int.MaxValue)
    {
        string str = wide ? U(s) : M.ReadAnsi(s);
        if (str.Length > max)
        {
            str = str[..max];
        }

        return CFormat.FromString(str);
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int fscanf(ApiCall c, uint f, uint fmt) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, false), c.Args(2), false);

    [Export]
    public static int fscanf_s(ApiCall c, uint f, uint fmt) => fscanf(c, f, fmt);

    [Export]
    public static int fwscanf(ApiCall c, uint f, uint fmt) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, true), c.Args(2), true);

    [Export]
    public static int scanf(ApiCall c, uint fmt) => CFormat.Scanf(M, FileInput(Iob), FmtStr(fmt, false), c.Args(1), false);

    [Export]
    public static int scanf_s(ApiCall c, uint fmt) => scanf(c, fmt);

    [Export]
    public static int sscanf(ApiCall c, uint s, uint fmt) => CFormat.Scanf(M, StringInput(s, false), FmtStr(fmt, false), c.Args(2), false);

    [Export]
    public static int sscanf_s(ApiCall c, uint s, uint fmt) => sscanf(c, s, fmt);

    [Export]
    public static int swscanf(ApiCall c, uint s, uint fmt) => CFormat.Scanf(M, StringInput(s, true), FmtStr(fmt, true), c.Args(2), true);

    [Export]
    public static int vfscanf(uint f, uint fmt, uint va) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, false), new VaList(M, va), false);

    [Export]
    public static int vscanf(uint fmt, uint va) => CFormat.Scanf(M, FileInput(Iob), FmtStr(fmt, false), new VaList(M, va), false);

    [Export]
    public static int vsscanf(uint s, uint fmt, uint va) => CFormat.Scanf(M, StringInput(s, false), FmtStr(fmt, false), new VaList(M, va), false);

    [Export]
    public static int wscanf(ApiCall c, uint fmt) => CFormat.Scanf(M, FileInput(Iob), FmtStr(fmt, true), c.Args(1), true);
}

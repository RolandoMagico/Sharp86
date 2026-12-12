using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrToIntA
{
    public static int Call(uint s) => int.TryParse(new string (A(s).TakeWhile(c => char.IsDigit(c) || c == '-').ToArray()), out var v) ? v : 0;
}

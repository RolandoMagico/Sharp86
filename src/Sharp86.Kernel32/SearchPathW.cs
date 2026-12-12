using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SearchPathW
{
    public static uint Call(uint path, uint file, uint ext, uint size, uint buf, uint filePart) => SearchCore(path == 0 ? null : U(path), U(file), ext == 0 ? null : U(ext), size, buf, filePart, true);
}

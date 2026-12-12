using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreatePipe
{
    public static bool Call(uint pr, uint pw, uint sa, uint size)
    {
        var ms = new MemoryStream();
        uint h1 = E.Handles.Add(new FileObject { Stream = ms }), h2 = E.Handles.Add(new FileObject { Stream = ms });
        M.Write32(pr, h1);
        M.Write32(pw, h2);
        return true;
    }
}

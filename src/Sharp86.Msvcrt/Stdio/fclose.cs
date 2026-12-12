using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fclose
{
    public static int Call(uint f)
    {
        if (!Files.TryGetValue(f, out var e))
            return EOF;
        if (e.fd > 2)
        {
            Fds.GetValueOrDefault(e.fd)?.Stream?.Dispose();
            Fds.Remove(e.fd);
            Files.Remove(f);
            E.ProcessHeap.Free(f);
        }
        else
            E.Console.Flush();
        return 0;
    }
}

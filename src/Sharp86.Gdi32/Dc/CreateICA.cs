using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateICA
{
    public static uint Call(uint pDriver, uint pDevice, uint pOutput, uint pInitData) =>
        CreateDCA.Call(pDriver, pDevice, pOutput, pInitData);
}

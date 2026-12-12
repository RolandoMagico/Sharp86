using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateICW
{
    public static uint Call(uint pDriver, uint pDevice, uint pOutput, uint pInitData) =>
        CreateDCW.Call(pDriver, pDevice, pOutput, pInitData);
}

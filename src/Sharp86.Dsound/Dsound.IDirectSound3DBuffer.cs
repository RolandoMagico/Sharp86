using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: the IDirectSound3DBuffer interface.</summary>
public static partial class Dsound
{
    /// <summary>Returns all 3D parameters (DS3DBUFFER). Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetAllParameters")]
    public static uint IDirectSound3DBuffer_GetAllParameters(uint self, uint p)
    {
        var b = Buffer(self);
        if (b == null || p == 0 || M.Read32(p) < 64)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(p + 4, b.Position3D);
        WriteVector(p + 16, b.Velocity3D);
        M.Write32(p + 28, b.InsideCone);
        M.Write32(p + 32, b.OutsideCone);
        WriteVector(p + 36, b.ConeOrientation);
        M.Write32(p + 48, (uint)b.ConeOutsideVolume);
        WriteFloat(p + 52, b.MinDistance);
        WriteFloat(p + 56, b.MaxDistance);
        M.Write32(p + 60, b.Mode);
        return DS_OK;
    }

    /// <summary>Returns the cone angles. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetConeAngles")]
    public static uint IDirectSound3DBuffer_GetConeAngles(uint self, uint pInside, uint pOutside)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        if (pInside != 0)
        {
            M.Write32(pInside, b.InsideCone);
        }

        if (pOutside != 0)
        {
            M.Write32(pOutside, b.OutsideCone);
        }

        return DS_OK;
    }

    /// <summary>Returns the cone orientation. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetConeOrientation")]
    public static uint IDirectSound3DBuffer_GetConeOrientation(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pVector, b.ConeOrientation);
        return DS_OK;
    }

    /// <summary>Returns the volume outside the cone. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetConeOutsideVolume")]
    public static uint IDirectSound3DBuffer_GetConeOutsideVolume(uint self, uint pVolume)
    {
        var b = Buffer(self);
        if (b == null || pVolume == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(pVolume, (uint)b.ConeOutsideVolume);
        return DS_OK;
    }

    /// <summary>Returns the maximum distance. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetMaxDistance")]
    public static uint IDirectSound3DBuffer_GetMaxDistance(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFloat(pValue, b.MaxDistance);
        return DS_OK;
    }

    /// <summary>Returns the minimum distance. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetMinDistance")]
    public static uint IDirectSound3DBuffer_GetMinDistance(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFloat(pValue, b.MinDistance);
        return DS_OK;
    }

    /// <summary>Returns the 3D processing mode. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetMode")]
    public static uint IDirectSound3DBuffer_GetMode(uint self, uint pMode)
    {
        var b = Buffer(self);
        if (b == null || pMode == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(pMode, b.Mode);
        return DS_OK;
    }

    /// <summary>Returns the sound source position. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetPosition")]
    public static uint IDirectSound3DBuffer_GetPosition(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pVector, b.Position3D);
        return DS_OK;
    }

    /// <summary>Returns the sound source velocity. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "GetVelocity")]
    public static uint IDirectSound3DBuffer_GetVelocity(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pVector, b.Velocity3D);
        return DS_OK;
    }

    /// <summary>Sets all 3D parameters (DS3DBUFFER). Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetAllParameters")]
    public static uint IDirectSound3DBuffer_SetAllParameters(uint self, uint p, uint apply)
    {
        var b = Buffer(self);
        if (b == null || p == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        float F(uint o) => ReadFloat(p + o);
        b.Position3D = [F(4), F(8), F(12)];
        b.Velocity3D = [F(16), F(20), F(24)];
        b.InsideCone = M.Read32(p + 28);
        b.OutsideCone = M.Read32(p + 32);
        b.ConeOrientation = [F(36), F(40), F(44)];
        b.ConeOutsideVolume = (int)M.Read32(p + 48);
        b.MinDistance = F(52);
        b.MaxDistance = F(56);
        b.Mode = M.Read32(p + 60);
        return DS_OK;
    }

    /// <summary>Sets the cone angles. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetConeAngles")]
    public static uint IDirectSound3DBuffer_SetConeAngles(uint self, uint inside, uint outside, uint apply)
    {
        var b = Buffer(self);
        if (b == null || inside > 360 || outside > 360)
        {
            return DSERR_INVALIDPARAM;
        }

        b.InsideCone = inside;
        b.OutsideCone = outside;
        return DS_OK;
    }

    /// <summary>Sets the cone orientation. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetConeOrientation")]
    public static uint IDirectSound3DBuffer_SetConeOrientation(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.ConeOrientation = [x, y, z];
        return DS_OK;
    }

    /// <summary>Sets the volume outside the cone. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetConeOutsideVolume")]
    public static uint IDirectSound3DBuffer_SetConeOutsideVolume(uint self, int volume, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.ConeOutsideVolume = volume;
        return DS_OK;
    }

    /// <summary>Sets the maximum distance. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetMaxDistance")]
    public static uint IDirectSound3DBuffer_SetMaxDistance(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.MaxDistance = value;
        return DS_OK;
    }

    /// <summary>Sets the minimum distance. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetMinDistance")]
    public static uint IDirectSound3DBuffer_SetMinDistance(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.MinDistance = value;
        return DS_OK;
    }

    /// <summary>Sets the 3D processing mode. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetMode")]
    public static uint IDirectSound3DBuffer_SetMode(uint self, uint mode, uint apply)
    {
        var b = Buffer(self);
        if (b == null || mode > 2)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Mode = mode;
        return DS_OK;
    }

    /// <summary>Sets the sound source position. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetPosition")]
    public static uint IDirectSound3DBuffer_SetPosition(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Position3D = [x, y, z];
        return DS_OK;
    }

    /// <summary>Sets the sound source velocity. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DBuffer", "SetVelocity")]
    public static uint IDirectSound3DBuffer_SetVelocity(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Velocity3D = [x, y, z];
        return DS_OK;
    }
}

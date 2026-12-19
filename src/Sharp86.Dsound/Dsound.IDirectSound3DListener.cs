using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: the IDirectSound3DListener interface.</summary>
public static partial class Dsound
{
    /// <summary>Applies deferred 3D settings. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "CommitDeferredSettings")]
    public static uint IDirectSound3DListener_CommitDeferredSettings(uint self) => DS_OK;

    /// <summary>Returns all listener parameters (DS3DLISTENER). Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetAllParameters")]
    public static uint IDirectSound3DListener_GetAllParameters(uint self, uint p)
    {
        var b = Buffer(self);
        if (b == null || p == 0 || M.Read32(p) < 64)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(p + 4, b.Position3D);
        WriteVector(p + 16, b.Velocity3D);
        WriteFloat(p + 28, b.DistanceFactor);
        WriteFloat(p + 32, b.RolloffFactor);
        WriteFloat(p + 36, b.DopplerFactor);
        WriteVector(p + 40, b.Front);
        WriteVector(p + 52, b.Top);
        return DS_OK;
    }

    /// <summary>Returns the distance factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetDistanceFactor")]
    public static uint IDirectSound3DListener_GetDistanceFactor(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFloat(pValue, b.DistanceFactor);
        return DS_OK;
    }

    /// <summary>Returns the Doppler factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetDopplerFactor")]
    public static uint IDirectSound3DListener_GetDopplerFactor(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFloat(pValue, b.DopplerFactor);
        return DS_OK;
    }

    /// <summary>Returns the listener orientation. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetOrientation")]
    public static uint IDirectSound3DListener_GetOrientation(uint self, uint pFront, uint pTop)
    {
        var b = Buffer(self);
        if (b == null || pFront == 0 || pTop == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pFront, b.Front);
        WriteVector(pTop, b.Top);
        return DS_OK;
    }

    /// <summary>Returns the listener position. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetPosition")]
    public static uint IDirectSound3DListener_GetPosition(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pVector, b.Position3D);
        return DS_OK;
    }

    /// <summary>Returns the rolloff factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetRolloffFactor")]
    public static uint IDirectSound3DListener_GetRolloffFactor(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFloat(pValue, b.RolloffFactor);
        return DS_OK;
    }

    /// <summary>Returns the listener velocity. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "GetVelocity")]
    public static uint IDirectSound3DListener_GetVelocity(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteVector(pVector, b.Velocity3D);
        return DS_OK;
    }

    /// <summary>Sets all listener parameters (DS3DLISTENER). Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetAllParameters")]
    public static uint IDirectSound3DListener_SetAllParameters(uint self, uint p, uint apply)
    {
        var b = Buffer(self);
        if (b == null || p == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        float F(uint o) => ReadFloat(p + o);
        b.Position3D = [F(4), F(8), F(12)];
        b.Velocity3D = [F(16), F(20), F(24)];
        b.DistanceFactor = F(28);
        b.RolloffFactor = F(32);
        b.DopplerFactor = F(36);
        b.Front = [F(40), F(44), F(48)];
        b.Top = [F(52), F(56), F(60)];
        return DS_OK;
    }

    /// <summary>Sets the distance factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetDistanceFactor")]
    public static uint IDirectSound3DListener_SetDistanceFactor(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.DistanceFactor = value;
        return DS_OK;
    }

    /// <summary>Sets the Doppler factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetDopplerFactor")]
    public static uint IDirectSound3DListener_SetDopplerFactor(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.DopplerFactor = value;
        return DS_OK;
    }

    /// <summary>Sets the listener orientation. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetOrientation")]
    public static uint IDirectSound3DListener_SetOrientation(uint self, float xf, float yf, float zf, float xt, float yt, float zt, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Front = [xf, yf, zf];
        b.Top = [xt, yt, zt];
        return DS_OK;
    }

    /// <summary>Sets the listener position. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetPosition")]
    public static uint IDirectSound3DListener_SetPosition(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Position3D = [x, y, z];
        return DS_OK;
    }

    /// <summary>Sets the rolloff factor. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetRolloffFactor")]
    public static uint IDirectSound3DListener_SetRolloffFactor(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.RolloffFactor = value;
        return DS_OK;
    }

    /// <summary>Sets the listener velocity. Stored only; positional audio is not applied when mixing.</summary>
    [ComMethod("IDirectSound3DListener", "SetVelocity")]
    public static uint IDirectSound3DListener_SetVelocity(uint self, float x, float y, float z, uint apply)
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

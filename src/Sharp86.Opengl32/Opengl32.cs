using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>opengl32.dll (placeholder: no GL context).</summary>
[Dll("opengl32.dll")]
public static partial class Opengl32
{
    /// <summary>OpenGL glBegin (no-op: there is never a current context).</summary>
    [Export]
    public static void glBegin(uint mode)
    {
    }

    /// <summary>OpenGL glBindTexture (no-op: there is never a current context).</summary>
    [Export]
    public static void glBindTexture(uint target, uint texture)
    {
    }

    /// <summary>OpenGL glClear (no-op: there is never a current context).</summary>
    [Export]
    public static void glClear(uint mask)
    {
    }

    /// <summary>OpenGL glClearColor (no-op: there is never a current context).</summary>
    [Export]
    public static void glClearColor(float r, float g, float b, float a)
    {
    }

    /// <summary>OpenGL glDisable (no-op: there is never a current context).</summary>
    [Export]
    public static void glDisable(uint cap)
    {
    }

    /// <summary>OpenGL glEnable (no-op: there is never a current context).</summary>
    [Export]
    public static void glEnable(uint cap)
    {
    }

    /// <summary>OpenGL glEnableClientState (no-op: there is never a current context).</summary>
    [Export]
    public static void glEnableClientState(uint array)
    {
    }

    /// <summary>OpenGL glEnd (no-op: there is never a current context).</summary>
    [Export]
    public static void glEnd()
    {
    }

    /// <summary>OpenGL glFlush (no-op: there is never a current context).</summary>
    [Export]
    public static void glFlush()
    {
    }

    /// <summary>Generates texture names.</summary>
    [Export]
    public static void glGenTextures(int n, uint textures)
    {
        for (int i = 0; i < n; i++)
        {
            M.Write32(textures + ((uint)i * 4), (uint)(i + 1));
        }

        ;
    }

    /// <summary>Returns the last OpenGL error.</summary>
    [Export]
    public static uint glGetError() => 0;

    /// <summary>Returns an OpenGL string (NULL without a context).</summary>
    [Export]
    public static uint glGetString(uint name) => 0;

    /// <summary>OpenGL glHint (no-op: there is never a current context).</summary>
    [Export]
    public static void glHint(uint target, uint mode)
    {
    }

    /// <summary>OpenGL glLoadIdentity (no-op: there is never a current context).</summary>
    [Export]
    public static void glLoadIdentity()
    {
    }

    /// <summary>OpenGL glMatrixMode (no-op: there is never a current context).</summary>
    [Export]
    public static void glMatrixMode(uint mode)
    {
    }

    /// <summary>OpenGL glOrtho (no-op: there is never a current context).</summary>
    [Export]
    public static void glOrtho(double left, double right, double bottom, double top, double near, double far)
    {
    }

    /// <summary>OpenGL glPixelStorei (no-op: there is never a current context).</summary>
    [Export]
    public static void glPixelStorei(uint name, int value)
    {
    }

    /// <summary>OpenGL glTexCoord2f (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexCoord2f(float s, float t)
    {
    }

    /// <summary>OpenGL glTexImage1D (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexImage1D(uint target, int level, int internalFormat, int width, int border, uint format, uint type, uint pixels)
    {
    }

    /// <summary>OpenGL glTexImage2D (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexImage2D(uint target, int level, int internalFormat, int width, int height, int border, uint format, uint type, uint pixels)
    {
    }

    /// <summary>OpenGL glTexParameteri (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexParameteri(uint target, uint name, int value)
    {
    }

    /// <summary>OpenGL glTexSubImage1D (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexSubImage1D(uint target, int level, int xoffset, int width, uint format, uint type, uint pixels)
    {
    }

    /// <summary>OpenGL glTexSubImage2D (no-op: there is never a current context).</summary>
    [Export]
    public static void glTexSubImage2D(uint target, int level, int xoffset, int yoffset, int width, int height, uint format, uint type, uint pixels)
    {
    }

    /// <summary>OpenGL glVertex2i (no-op: there is never a current context).</summary>
    [Export]
    public static void glVertex2i(int x, int y)
    {
    }

    /// <summary>OpenGL glViewport (no-op: there is never a current context).</summary>
    [Export]
    public static void glViewport(int x, int y, int width, int height)
    {
    }

    /// <summary>Creates an OpenGL context (not implemented yet: NULL).</summary>
    [Export]
    public static uint wglCreateContext(uint hdc)
    {
        E.Log("sharp86: wglCreateContext: OpenGL is not implemented yet – no context is created.");
        return Fail(2000); // ERROR_INVALID_PIXEL_FORMAT
    }

    /// <summary>Deletes an OpenGL context.</summary>
    [Export]
    public static bool wglDeleteContext(uint hglrc) => false;

    /// <summary>Returns the current OpenGL context (none).</summary>
    [Export]
    public static uint wglGetCurrentContext() => 0;

    /// <summary>Returns the DC of the current OpenGL context (none).</summary>
    [Export]
    public static uint wglGetCurrentDC() => 0;

    /// <summary>Returns an OpenGL extension function (none).</summary>
    [Export]
    public static uint wglGetProcAddress(uint name) => 0;

    /// <summary>Makes an OpenGL context current (only "none" works).</summary>
    [Export]
    public static bool wglMakeCurrent(uint hdc, uint hglrc) => hglrc == 0;

    /// <summary>Swaps the buffers of an OpenGL window.</summary>
    [Export]
    public static bool wglSwapBuffers(uint hdc) => false;
}

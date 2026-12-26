using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// The window: shows the latest frame scaled to the window (keeping the aspect ratio, sharp pixels) and turns
/// keyboard and mouse input into events for the emulator. Keys of MonoGame (XNA) use the Windows virtual-key codes.
/// </summary>
internal sealed class Sharp86Game : Game
{
    private static readonly bool MouseLog = Environment.GetEnvironmentVariable("SHARP86_MOUSELOG") == "1"; // window/mouse geometry

    private readonly MonoGameDisplay display;
    private readonly ManualResetEventSlim finished;
    private readonly GraphicsDeviceManager graphics;

    private readonly bool windowed;     // --windowed: never follow the program's fullscreen request

    private SpriteBatch? batch;
    private Texture2D? texture;
    private uint[] pixels = [];
    private int version = -1;
    private int frameW;
    private int frameH;
    private Rectangle dest;
    private KeyboardState keys;
    private MouseState mouse;
    private bool mouseInitialized;
    private bool mouseActive;           // the window was active at the last mouse poll
    private int pressedButtons;         // bit mask of the buttons whose press was sent to the program

    private bool fullscreen;
    private bool? userFullscreen;       // set by Alt+Enter; overrides the program's request
    private bool programFullscreen;
    private bool relative;

    // sub-pixel rest of relative movements (frame pixels)
    private float fracX;
    private float fracY;

    private RenderTarget2D? prescaled; // frame enlarged by an integer factor (for non-integer upscaling)

    /// <summary>Initializes a new instance of the <see cref="Sharp86Game"/> class and sets up the window.</summary>
    /// <param name="display">Source of the frames and target of the input events.</param>
    /// <param name="finished">Set when the program has ended; the window then closes.</param>
    /// <param name="windowed">Ignore fullscreen requests of the program.</param>
    public Sharp86Game(MonoGameDisplay display, ManualResetEventSlim finished, bool windowed)
    {
        this.display = display;
        this.finished = finished;
        this.windowed = windowed;
        this.graphics = new GraphicsDeviceManager(this) { SynchronizeWithVerticalRetrace = true, HardwareModeSwitch = false };
        this.IsMouseVisible = true;
        this.IsFixedTimeStep = false;
        this.Window.AllowUserResizing = true;
        this.Window.Title = "Sharp86";
        this.Window.TextInput += (_, e) =>
        {
            // control characters (Backspace, Enter, Tab, Escape) are produced from the key events instead
            if (e.Character >= ' ' && e.Character != '\x7F')
            {
                this.display.Enqueue(new InputEvent(InputKind.Char, Char: e.Character));
            }
        };
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        this.batch = new SpriteBatch(this.GraphicsDevice);
        if (this.display.Icon is var (pixels, width, height))
        {
            SdlDisplay.SetWindowIcon(this.Window.Handle, pixels, width, height);
        }
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        if (this.finished.IsSet)
        {
            this.Exit();
            return;
        }

        this.TakeFrame();
        this.UpdateFullscreen();
        if (this.IsActive)
        {
            this.PollKeyboard();
        }

        this.PollMouse();
        base.Update(gameTime);
    }

    /// <summary>
    /// Scales the frame to the window keeping the aspect ratio:
    /// integer factor: sharp pixels (nearest neighbour);
    /// larger non-integer factor: "sharp bilinear" – enlarge by the next integer factor with nearest neighbour, then
    /// shrink linearly to the final size (even pixel sizes, only the pixel edges are smoothed);
    /// shrinking (frame larger than the window, e.g. 1920x1080 in fullscreen on a smaller display): linear filtering,
    /// so no pixel rows or columns are dropped.
    /// </summary>
    /// <param name="gameTime">Timing information of MonoGame (not used).</param>
    protected override void Draw(GameTime gameTime)
    {
        if (this.texture != null && this.batch != null)
        {
            var vp = this.GraphicsDevice.Viewport;
            float s = Math.Min((float)vp.Width / this.frameW, (float)vp.Height / this.frameH);
            int w = (int)Math.Round(this.frameW * s), h = (int)Math.Round(this.frameH * s);
            this.dest = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);
            int k = (int)Math.Ceiling(s);
            bool integer = w == this.frameW * k && h == this.frameH * k;
            Texture2D source = this.texture;
            if (!integer && k >= 2)
            {
                int pw = this.frameW * k, ph = this.frameH * k;
                if (this.prescaled == null || this.prescaled.Width != pw || this.prescaled.Height != ph)
                {
                    this.prescaled?.Dispose();
                    this.prescaled = new RenderTarget2D(this.GraphicsDevice, pw, ph);
                }

                this.GraphicsDevice.SetRenderTarget(this.prescaled);
                this.batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
                this.batch.Draw(this.texture, new Rectangle(0, 0, pw, ph), Color.White);
                this.batch.End();
                this.GraphicsDevice.SetRenderTarget(null);
                source = this.prescaled;
            }

            this.GraphicsDevice.Clear(Color.Black);
            this.batch.Begin(blendState: BlendState.Opaque, samplerState: integer ? SamplerState.PointClamp : SamplerState.LinearClamp);
            this.batch.Draw(source, this.dest, Color.White);
            this.batch.End();
        }
        else
        {
            this.GraphicsDevice.Clear(Color.Black);
        }

        base.Draw(gameTime);
    }

    /// <summary>Follows the program's fullscreen request (DirectDraw exclusive mode) unless the user decided.</summary>
    private void UpdateFullscreen()
    {
        if (this.display.WantFullscreen != this.programFullscreen)
        {
            this.programFullscreen = this.display.WantFullscreen;
            this.userFullscreen = null; // a new request of the program wins over an earlier Alt+Enter
        }

        bool want = this.userFullscreen ?? (this.programFullscreen && !this.windowed);
        if (want == this.fullscreen || this.frameW == 0)
        {
            return;
        }

        this.fullscreen = want;
        if (want)
        {
            // borderless window covering the desktop, no change of the display mode
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            this.graphics.PreferredBackBufferWidth = mode.Width;
            this.graphics.PreferredBackBufferHeight = mode.Height;
            this.graphics.IsFullScreen = true;
        }
        else
        {
            this.graphics.IsFullScreen = false;
            this.SetWindowSize();
        }

        this.graphics.ApplyChanges();
    }

    /// <summary>Window size for the current frame: largest integer scale (up to 3) that fits 85 % of the screen.</summary>
    private void SetWindowSize()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        int scale = Math.Clamp(Math.Min((int)(mode.Width * 0.85 / this.frameW), (int)(mode.Height * 0.85 / this.frameH)), 1, 3);
        this.graphics.PreferredBackBufferWidth = this.frameW * scale;
        this.graphics.PreferredBackBufferHeight = this.frameH * scale;
    }

    private void TakeFrame()
    {
        if (!this.display.TryTakeFrame(ref this.version, ref this.pixels, out int w, out int h, out string title))
        {
            return;
        }

        if (w != this.frameW || h != this.frameH || this.texture == null)
        {
            this.frameW = w;
            this.frameH = h;
            this.texture?.Dispose();
            this.texture = new Texture2D(this.GraphicsDevice, w, h, false, SurfaceFormat.Color);
            if (!this.fullscreen)
            {
                this.SetWindowSize();
                this.graphics.ApplyChanges();
            }
        }

        this.texture.SetData(this.pixels);
        string caption = string.IsNullOrEmpty(title) ? "Sharp86" : title;
        if (this.Window.Title != caption)
        {
            this.Window.Title = caption;
        }
    }

    private void PollKeyboard()
    {
        var now = Keyboard.GetState();
        bool alt = now.IsKeyDown(Keys.LeftAlt) || now.IsKeyDown(Keys.RightAlt);
        foreach (var k in now.GetPressedKeys())
        {
            if (!this.keys.IsKeyDown(k))
            {
                if (alt && k == Keys.Enter)
                {
                    this.userFullscreen = !this.fullscreen;
                    continue;
                } // Alt+Enter: window <-> fullscreen

                this.display.Enqueue(new InputEvent(InputKind.KeyDown, (int)k));
                char c = k switch { Keys.Back => '\b', Keys.Enter => '\r', Keys.Tab => '\t', Keys.Escape => '\x1B', _ => '\0' };
                if (c != '\0')
                {
                    this.display.Enqueue(new InputEvent(InputKind.Char, Char: c));
                }
            }
        }

        foreach (var k in this.keys.GetPressedKeys())
        {
            if (!now.IsKeyDown(k) && !(k == Keys.Enter && alt))
            {
                this.display.Enqueue(new InputEvent(InputKind.KeyUp, (int)k));
            }
        }

        this.keys = now;
    }

    private void PollMouse()
    {
        var m = Mouse.GetState();
        if (!this.mouseInitialized)
        {
            this.mouse = m;
            this.mouseInitialized = true;
        }

        if (this.dest.Width <= 0 || this.frameW == 0)
        {
            this.mouse = m;
            return;
        }

        bool relative = this.display.WantRelativeMouse && this.IsActive;
        if (relative != this.relative)
        {
            this.relative = relative;
            this.IsMouseVisible = !relative;
            this.fracX = this.fracY = 0;
        }

        // Mouse.GetState also reports clicks that go to other programs. The click that activates the window is
        // not sent either: the first poll after the activation only takes over the current state.
        if (!this.IsActive || !this.mouseActive)
        {
            this.mouseActive = this.IsActive;
            this.ReleaseButtons();
            this.fracX = this.fracY = 0;
            this.mouse = m;
            return;
        }

        var (fx, fy) = this.FramePosition(m);
        var client = this.Window.ClientBounds;
        if (MouseLog && (m.X != this.mouse.X || m.Y != this.mouse.Y))
        {
            Console.Error.WriteLine($"mouse {m.X},{m.Y} client {client} back {this.GraphicsDevice.PresentationParameters.BackBufferWidth}x{this.GraphicsDevice.PresentationParameters.BackBufferHeight} dest {this.dest} full {this.fullscreen} mode {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width}x{GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}");
        }

        bool inside = relative || (m.X >= 0 && m.Y >= 0 && m.X < client.Width && m.Y < client.Height);
        if (m.X != this.mouse.X || m.Y != this.mouse.Y)
        {
            // movement in frame pixels (sub-pixel rest kept for slow movements on a scaled window)
            this.fracX += (m.X - this.mouse.X) * (float)this.frameW / this.dest.Width;
            this.fracY += (m.Y - this.mouse.Y) * (float)this.frameH / this.dest.Height;
            int dx = (int)this.fracX, dy = (int)this.fracY;
            this.fracX -= dx;
            this.fracY -= dy;
            if (inside && (!relative || dx != 0 || dy != 0))
            {
                this.display.Enqueue(new InputEvent(InputKind.MouseMove, 0, fx, fy, DX: dx, DY: dy));
            }
        }

        void Button(ButtonState now, ButtonState before, int index)
        {
            if (now == before)
            {
                return;
            }

            // a release is only sent if the program also got the press
            bool pressed = now == ButtonState.Pressed;
            int bit = 1 << index;
            if (pressed ? !inside : (this.pressedButtons & bit) == 0)
            {
                return;
            }

            this.pressedButtons ^= bit;
            this.display.Enqueue(new InputEvent(pressed ? InputKind.MouseDown : InputKind.MouseUp, index, fx, fy));
        }

        Button(m.LeftButton, this.mouse.LeftButton, 0);
        Button(m.RightButton, this.mouse.RightButton, 1);
        Button(m.MiddleButton, this.mouse.MiddleButton, 2);
        if (m.ScrollWheelValue != this.mouse.ScrollWheelValue && inside)
        {
            this.display.Enqueue(new InputEvent(InputKind.Wheel, m.ScrollWheelValue - this.mouse.ScrollWheelValue, fx, fy));
        }

        this.mouse = m;
        if (relative)
        {
            // keep the hidden cursor away from the window edges, so movements never stop
            int cx = client.Width / 2, cy = client.Height / 2;
            if (Math.Abs(m.X - cx) > client.Width / 4 || Math.Abs(m.Y - cy) > client.Height / 4)
            {
                Mouse.SetPosition(cx, cy);
                this.mouse = Mouse.GetState();
            }
        }
    }

    /// <summary>Converts a mouse position in the window to frame pixels, limited to the frame.</summary>
    private (int X, int Y) FramePosition(MouseState m) =>
        (Math.Clamp((m.X - this.dest.X) * this.frameW / this.dest.Width, 0, this.frameW - 1),
         Math.Clamp((m.Y - this.dest.Y) * this.frameH / this.dest.Height, 0, this.frameH - 1));

    /// <summary>Releases the buttons the program still sees as pressed, at the last position it knows.</summary>
    private void ReleaseButtons()
    {
        var (fx, fy) = this.FramePosition(this.mouse);
        for (int index = 0; this.pressedButtons != 0; index++)
        {
            int bit = 1 << index;
            if ((this.pressedButtons & bit) != 0)
            {
                this.pressedButtons &= ~bit;
                this.display.Enqueue(new InputEvent(InputKind.MouseUp, index, fx, fy));
            }
        }
    }
}

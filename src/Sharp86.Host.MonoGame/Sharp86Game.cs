using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// The window: shows the latest frame scaled to the window (keeping the aspect ratio, sharp pixels) and turns
/// keyboard and mouse input into events for the emulator. Keys of MonoGame (XNA) use the Windows virtual-key codes.
/// </summary>
sealed class Sharp86Game : Game
{
    readonly MonoGameDisplay _display;
    readonly ManualResetEventSlim _finished;
    readonly GraphicsDeviceManager _graphics;
    SpriteBatch? _batch;
    Texture2D? _texture;
    uint[] _pixels = [];
    int _version = -1;
    int _frameW;
    int _frameH;
    Rectangle _dest;
    KeyboardState _keys;
    MouseState _mouse;
    bool _mouseInitialized;
    readonly bool _windowed;     // --windowed: never follow the program's fullscreen request
    bool _fullscreen;
    bool? _userFullscreen;       // set by Alt+Enter; overrides the program's request
    bool _programFullscreen;
    bool _relative;
    // sub-pixel rest of relative movements (frame pixels)
    float _fracX;
    float _fracY;
    static readonly bool MouseLog = Environment.GetEnvironmentVariable("SHARP86_MOUSELOG") == "1"; // window/mouse geometry

    public Sharp86Game(MonoGameDisplay display, ManualResetEventSlim finished, bool windowed)
    {
        this._display = display;
        this._finished = finished;
        this._windowed = windowed;
        this._graphics = new GraphicsDeviceManager(this) { SynchronizeWithVerticalRetrace = true, HardwareModeSwitch = false };
        this.IsMouseVisible = true;
        this.IsFixedTimeStep = false;
        this.Window.AllowUserResizing = true;
        this.Window.Title = "Sharp86";
        this.Window.TextInput += (_, e) =>
        {
            // control characters (Backspace, Enter, Tab, Escape) are produced from the key events instead
            if (e.Character >= ' ' && e.Character != '\x7F')
            {
                this._display.Enqueue(new InputEvent(InputKind.Char, Char: e.Character));
            }
        };
    }

    protected override void LoadContent() => this._batch = new SpriteBatch(this.GraphicsDevice);

    protected override void Update(GameTime gameTime)
    {
        if (this._finished.IsSet)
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

    /// <summary>Follows the program's fullscreen request (DirectDraw exclusive mode) unless the user decided.</summary>
    void UpdateFullscreen()
    {
        if (this._display.WantFullscreen != this._programFullscreen)
        {
            this._programFullscreen = this._display.WantFullscreen;
            this._userFullscreen = null; // a new request of the program wins over an earlier Alt+Enter
        }
        bool want = this._userFullscreen ?? (this._programFullscreen && !this._windowed);
        if (want == this._fullscreen || this._frameW == 0)
        {
            return;
        }

        this._fullscreen = want;
        if (want)
        {
            // borderless window covering the desktop, no change of the display mode
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            this._graphics.PreferredBackBufferWidth = mode.Width;
            this._graphics.PreferredBackBufferHeight = mode.Height;
            this._graphics.IsFullScreen = true;
        }
        else
        {
            this._graphics.IsFullScreen = false;
            this.SetWindowSize();
        }
        this._graphics.ApplyChanges();
    }

    /// <summary>Window size for the current frame: largest integer scale (up to 3) that fits 85 % of the screen.</summary>
    void SetWindowSize()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        int scale = Math.Clamp(Math.Min((int)(mode.Width * 0.85 / this._frameW), (int)(mode.Height * 0.85 / this._frameH)), 1, 3);
        this._graphics.PreferredBackBufferWidth = this._frameW * scale;
        this._graphics.PreferredBackBufferHeight = this._frameH * scale;
    }

    void TakeFrame()
    {
        if (!this._display.TryTakeFrame(ref this._version, ref this._pixels, out int w, out int h, out string title))
        {
            return;
        }

        if (w != this._frameW || h != this._frameH || this._texture == null)
        {
            this._frameW = w;
            this._frameH = h;
            this._texture?.Dispose();
            this._texture = new Texture2D(this.GraphicsDevice, w, h, false, SurfaceFormat.Color);
            if (!this._fullscreen)
            {
                this.SetWindowSize();
                this._graphics.ApplyChanges();
            }
        }
        this._texture.SetData(this._pixels);
        string caption = string.IsNullOrEmpty(title) ? "Sharp86" : title + " – Sharp86";
        if (this.Window.Title != caption)
        {
            this.Window.Title = caption;
        }
    }

    void PollKeyboard()
    {
        var now = Keyboard.GetState();
        bool alt = now.IsKeyDown(Keys.LeftAlt) || now.IsKeyDown(Keys.RightAlt);
        foreach (var k in now.GetPressedKeys())
        {
            if (!this._keys.IsKeyDown(k))
            {
                if (alt && k == Keys.Enter)
                {
                    this._userFullscreen = !this._fullscreen;
                    continue;
                } // Alt+Enter: window <-> fullscreen
                this._display.Enqueue(new InputEvent(InputKind.KeyDown, (int)k));
                char c = k switch { Keys.Back => '\b', Keys.Enter => '\r', Keys.Tab => '\t', Keys.Escape => '\x1B', _ => '\0' };
                if (c != '\0')
                {
                    this._display.Enqueue(new InputEvent(InputKind.Char, Char: c));
                }
            }
        }

        foreach (var k in this._keys.GetPressedKeys())
        {
            if (!now.IsKeyDown(k) && !(k == Keys.Enter && alt))
            {
                this._display.Enqueue(new InputEvent(InputKind.KeyUp, (int)k));
            }
        }

        this._keys = now;
    }

    void PollMouse()
    {
        var m = Mouse.GetState();
        if (!this._mouseInitialized)
        {
            this._mouse = m;
            this._mouseInitialized = true;
        }
        if (this._dest.Width <= 0 || this._frameW == 0)
        {
            this._mouse = m;
            return;
        }
        bool relative = this._display.WantRelativeMouse && this.IsActive;
        if (relative != this._relative)
        {
            this._relative = relative;
            this.IsMouseVisible = !relative;
            this._fracX = this._fracY = 0;
        }
        int fx = Math.Clamp((m.X - this._dest.X) * this._frameW / this._dest.Width, 0, this._frameW - 1);
        int fy = Math.Clamp((m.Y - this._dest.Y) * this._frameH / this._dest.Height, 0, this._frameH - 1);
        var client = this.Window.ClientBounds;
        if (MouseLog && (m.X != this._mouse.X || m.Y != this._mouse.Y))
        {
            Console.Error.WriteLine($"mouse {m.X},{m.Y} client {client} back {this.GraphicsDevice.PresentationParameters.BackBufferWidth}x{this.GraphicsDevice.PresentationParameters.BackBufferHeight} dest {this._dest} full {this._fullscreen} mode {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width}x{GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}");
        }

        bool inside = relative || (m.X >= 0 && m.Y >= 0 && m.X < client.Width && m.Y < client.Height);
        if (m.X != this._mouse.X || m.Y != this._mouse.Y)
        {
            // movement in frame pixels (sub-pixel rest kept for slow movements on a scaled window)
            this._fracX += (m.X - this._mouse.X) * (float)this._frameW / this._dest.Width;
            this._fracY += (m.Y - this._mouse.Y) * (float)this._frameH / this._dest.Height;
            int dx = (int)this._fracX, dy = (int)this._fracY;
            this._fracX -= dx;
            this._fracY -= dy;
            if (inside && (!relative || dx != 0 || dy != 0))
            {
                this._display.Enqueue(new InputEvent(InputKind.MouseMove, 0, fx, fy, DX: dx, DY: dy));
            }
        }
        void Button(ButtonState now, ButtonState before, int index)
        {
            if (now == before)
            {
                return;
            }

            if (now == ButtonState.Pressed && !inside)
            {
                return;
            }

            this._display.Enqueue(new InputEvent(now == ButtonState.Pressed ? InputKind.MouseDown : InputKind.MouseUp, index, fx, fy));
        }
        Button(m.LeftButton, this._mouse.LeftButton, 0);
        Button(m.RightButton, this._mouse.RightButton, 1);
        Button(m.MiddleButton, this._mouse.MiddleButton, 2);
        if (m.ScrollWheelValue != this._mouse.ScrollWheelValue && inside)
        {
            this._display.Enqueue(new InputEvent(InputKind.Wheel, m.ScrollWheelValue - this._mouse.ScrollWheelValue, fx, fy));
        }

        this._mouse = m;
        if (relative)
        {
            // keep the hidden cursor away from the window edges, so movements never stop
            int cx = client.Width / 2, cy = client.Height / 2;
            if (Math.Abs(m.X - cx) > client.Width / 4 || Math.Abs(m.Y - cy) > client.Height / 4)
            {
                Mouse.SetPosition(cx, cy);
                this._mouse = Mouse.GetState();
            }
        }
    }

    RenderTarget2D? _prescaled; // frame enlarged by an integer factor (for non-integer upscaling)

    /// <summary>
    /// Scales the frame to the window keeping the aspect ratio:
    /// integer factor: sharp pixels (nearest neighbour);
    /// larger non-integer factor: "sharp bilinear" – enlarge by the integer part with nearest neighbour, then filter
    /// the small rest linearly (even pixel sizes without blurring);
    /// shrinking (frame larger than the window, e.g. 1920x1080 in fullscreen on a smaller display): linear filtering,
    /// so no pixel rows or columns are dropped.
    /// </summary>
    protected override void Draw(GameTime gameTime)
    {
        if (this._texture != null && this._batch != null)
        {
            var vp = this.GraphicsDevice.Viewport;
            float s = Math.Min((float)vp.Width / this._frameW, (float)vp.Height / this._frameH);
            int w = (int)Math.Round(this._frameW * s), h = (int)Math.Round(this._frameH * s);
            this._dest = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);
            int k = (int)s;
            bool integer = k >= 1 && w == this._frameW * k && h == this._frameH * k;
            Texture2D source = this._texture;
            if (!integer && k >= 2)
            {
                int pw = this._frameW * k, ph = this._frameH * k;
                if (this._prescaled == null || this._prescaled.Width != pw || this._prescaled.Height != ph)
                {
                    this._prescaled?.Dispose();
                    this._prescaled = new RenderTarget2D(this.GraphicsDevice, pw, ph);
                }
                this.GraphicsDevice.SetRenderTarget(this._prescaled);
                this._batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
                this._batch.Draw(this._texture, new Rectangle(0, 0, pw, ph), Color.White);
                this._batch.End();
                this.GraphicsDevice.SetRenderTarget(null);
                source = this._prescaled;
            }
            this.GraphicsDevice.Clear(Color.Black);
            this._batch.Begin(blendState: BlendState.Opaque, samplerState: integer ? SamplerState.PointClamp : SamplerState.LinearClamp);
            this._batch.Draw(source, this._dest, Color.White);
            this._batch.End();
        }
        else
        {
            this.GraphicsDevice.Clear(Color.Black);
        }

        base.Draw(gameTime);
    }
}

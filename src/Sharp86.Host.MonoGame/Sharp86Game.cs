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
        _display = display;
        _finished = finished;
        _windowed = windowed;
        _graphics = new GraphicsDeviceManager(this) { SynchronizeWithVerticalRetrace = true, HardwareModeSwitch = false };
        IsMouseVisible = true;
        IsFixedTimeStep = false;
        Window.AllowUserResizing = true;
        Window.Title = "Sharp86";
        Window.TextInput += (_, e) =>
        {
            // control characters (Backspace, Enter, Tab, Escape) are produced from the key events instead
            if (e.Character >= ' ' && e.Character != '\x7F')
            {
                _display.Enqueue(new InputEvent(InputKind.Char, Char: e.Character));
            }
        };
    }

    protected override void LoadContent() => _batch = new SpriteBatch(GraphicsDevice);

    protected override void Update(GameTime gameTime)
    {
        if (_finished.IsSet)
        {
            Exit();
            return;
        }
        TakeFrame();
        UpdateFullscreen();
        if (IsActive)
        {
            PollKeyboard();
        }

        PollMouse();
        base.Update(gameTime);
    }

    /// <summary>Follows the program's fullscreen request (DirectDraw exclusive mode) unless the user decided.</summary>
    void UpdateFullscreen()
    {
        if (_display.WantFullscreen != _programFullscreen)
        {
            _programFullscreen = _display.WantFullscreen;
            _userFullscreen = null; // a new request of the program wins over an earlier Alt+Enter
        }
        bool want = _userFullscreen ?? (_programFullscreen && !_windowed);
        if (want == _fullscreen || _frameW == 0)
        {
            return;
        }

        _fullscreen = want;
        if (want)
        {
            // borderless window covering the desktop, no change of the display mode
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.PreferredBackBufferWidth = mode.Width;
            _graphics.PreferredBackBufferHeight = mode.Height;
            _graphics.IsFullScreen = true;
        }
        else
        {
            _graphics.IsFullScreen = false;
            SetWindowSize();
        }
        _graphics.ApplyChanges();
    }

    /// <summary>Window size for the current frame: largest integer scale (up to 3) that fits 85 % of the screen.</summary>
    void SetWindowSize()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        int scale = Math.Clamp(Math.Min((int)(mode.Width * 0.85 / _frameW), (int)(mode.Height * 0.85 / _frameH)), 1, 3);
        _graphics.PreferredBackBufferWidth = _frameW * scale;
        _graphics.PreferredBackBufferHeight = _frameH * scale;
    }

    void TakeFrame()
    {
        if (!_display.TryTakeFrame(ref _version, ref _pixels, out int w, out int h, out string title))
        {
            return;
        }

        if (w != _frameW || h != _frameH || _texture == null)
        {
            _frameW = w;
            _frameH = h;
            _texture?.Dispose();
            _texture = new Texture2D(GraphicsDevice, w, h, false, SurfaceFormat.Color);
            if (!_fullscreen)
            {
                SetWindowSize();
                _graphics.ApplyChanges();
            }
        }
        _texture.SetData(_pixels);
        string caption = string.IsNullOrEmpty(title) ? "Sharp86" : title + " – Sharp86";
        if (Window.Title != caption)
        {
            Window.Title = caption;
        }
    }

    void PollKeyboard()
    {
        var now = Keyboard.GetState();
        bool alt = now.IsKeyDown(Keys.LeftAlt) || now.IsKeyDown(Keys.RightAlt);
        foreach (var k in now.GetPressedKeys())
        {
            if (!_keys.IsKeyDown(k))
            {
                if (alt && k == Keys.Enter)
                {
                    _userFullscreen = !_fullscreen;
                    continue;
                } // Alt+Enter: window <-> fullscreen
                _display.Enqueue(new InputEvent(InputKind.KeyDown, (int)k));
                char c = k switch { Keys.Back => '\b', Keys.Enter => '\r', Keys.Tab => '\t', Keys.Escape => '\x1B', _ => '\0' };
                if (c != '\0')
                {
                    _display.Enqueue(new InputEvent(InputKind.Char, Char: c));
                }
            }
        }

        foreach (var k in _keys.GetPressedKeys())
        {
            if (!now.IsKeyDown(k) && !(k == Keys.Enter && alt))
            {
                _display.Enqueue(new InputEvent(InputKind.KeyUp, (int)k));
            }
        }

        _keys = now;
    }

    void PollMouse()
    {
        var m = Mouse.GetState();
        if (!_mouseInitialized)
        {
            _mouse = m;
            _mouseInitialized = true;
        }
        if (_dest.Width <= 0 || _frameW == 0)
        {
            _mouse = m;
            return;
        }
        bool relative = _display.WantRelativeMouse && IsActive;
        if (relative != _relative)
        {
            _relative = relative;
            IsMouseVisible = !relative;
            _fracX = _fracY = 0;
        }
        int fx = Math.Clamp((m.X - _dest.X) * _frameW / _dest.Width, 0, _frameW - 1);
        int fy = Math.Clamp((m.Y - _dest.Y) * _frameH / _dest.Height, 0, _frameH - 1);
        var client = Window.ClientBounds;
        if (MouseLog && (m.X != _mouse.X || m.Y != _mouse.Y))
        {
            Console.Error.WriteLine($"mouse {m.X},{m.Y} client {client} back {GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight} dest {_dest} full {_fullscreen} mode {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width}x{GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}");
        }

        bool inside = relative || (m.X >= 0 && m.Y >= 0 && m.X < client.Width && m.Y < client.Height);
        if (m.X != _mouse.X || m.Y != _mouse.Y)
        {
            // movement in frame pixels (sub-pixel rest kept for slow movements on a scaled window)
            _fracX += (m.X - _mouse.X) * (float)_frameW / _dest.Width;
            _fracY += (m.Y - _mouse.Y) * (float)_frameH / _dest.Height;
            int dx = (int)_fracX, dy = (int)_fracY;
            _fracX -= dx;
            _fracY -= dy;
            if (inside && (!relative || dx != 0 || dy != 0))
            {
                _display.Enqueue(new InputEvent(InputKind.MouseMove, 0, fx, fy, DX: dx, DY: dy));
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

            _display.Enqueue(new InputEvent(now == ButtonState.Pressed ? InputKind.MouseDown : InputKind.MouseUp, index, fx, fy));
        }
        Button(m.LeftButton, _mouse.LeftButton, 0);
        Button(m.RightButton, _mouse.RightButton, 1);
        Button(m.MiddleButton, _mouse.MiddleButton, 2);
        if (m.ScrollWheelValue != _mouse.ScrollWheelValue && inside)
        {
            _display.Enqueue(new InputEvent(InputKind.Wheel, m.ScrollWheelValue - _mouse.ScrollWheelValue, fx, fy));
        }

        _mouse = m;
        if (relative)
        {
            // keep the hidden cursor away from the window edges, so movements never stop
            int cx = client.Width / 2, cy = client.Height / 2;
            if (Math.Abs(m.X - cx) > client.Width / 4 || Math.Abs(m.Y - cy) > client.Height / 4)
            {
                Mouse.SetPosition(cx, cy);
                _mouse = Mouse.GetState();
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
        if (_texture != null && _batch != null)
        {
            var vp = GraphicsDevice.Viewport;
            float s = Math.Min((float)vp.Width / _frameW, (float)vp.Height / _frameH);
            int w = (int)Math.Round(_frameW * s), h = (int)Math.Round(_frameH * s);
            _dest = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);
            int k = (int)s;
            bool integer = k >= 1 && w == _frameW * k && h == _frameH * k;
            Texture2D source = _texture;
            if (!integer && k >= 2)
            {
                int pw = _frameW * k, ph = _frameH * k;
                if (_prescaled == null || _prescaled.Width != pw || _prescaled.Height != ph)
                {
                    _prescaled?.Dispose();
                    _prescaled = new RenderTarget2D(GraphicsDevice, pw, ph);
                }
                GraphicsDevice.SetRenderTarget(_prescaled);
                _batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
                _batch.Draw(_texture, new Rectangle(0, 0, pw, ph), Color.White);
                _batch.End();
                GraphicsDevice.SetRenderTarget(null);
                source = _prescaled;
            }
            GraphicsDevice.Clear(Color.Black);
            _batch.Begin(blendState: BlendState.Opaque, samplerState: integer ? SamplerState.PointClamp : SamplerState.LinearClamp);
            _batch.Draw(source, _dest, Color.White);
            _batch.End();
        }
        else
        {
            GraphicsDevice.Clear(Color.Black);
        }

        base.Draw(gameTime);
    }
}

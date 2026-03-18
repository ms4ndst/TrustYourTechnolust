using System.Runtime.InteropServices;
using TytScreensaver.Models;

namespace TytScreensaver.Forms;

// Lightweight particle used by MatrixDrift and ParticleFall animations.
// Kept as a struct so the pool avoids heap allocations per frame.
internal struct Particle
{
    public float X;
    public float Y;
    public float Speed;
    public float Alpha;
    public int CharIndex;
}

public sealed class ScreensaverForm : Form
{
    private readonly ScreensaverSettings _settings;
    private readonly bool _previewMode;
    private readonly IntPtr _previewHandle;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Random _rng = new();

    private Point _lastMousePosition;
    private bool _inputTrackingInitialized;

    // Primary text animation state
    private PointF _position;
    private PointF _velocity = new(2f, 2f);
    private float _theta;
    private float _fadePhase;

    // Spiral animation state
    private float _spiralAngle;
    private float _spiralRadius;
    private bool _spiralExpanding = true;

    // Matrix drift / particle fall state (pooled array, no per-frame allocation)
    private Particle[] _particles = [];
    private Font? _matrixFont;
    private static readonly string MatrixChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*<>?/";

    // Typewriter
    private int   _typeCharCount;
    private bool  _typeDeleting;
    private float _typeAccum;

    // Zoom
    private float _zoomScale   = 1f;
    private bool  _zoomGrowing = true;

    // Glitch
    private bool  _glitchActive;
    private float _glitchOffsetX;
    private float _glitchTimer;

    // Rainbow
    private float _hue;

    // Pendulum (reuses _theta as pendulum angle)
    private float _pendulumVelocity;

    // Pinball
    private PointF[] _pinballPositions  = [];
    private PointF[] _pinballVelocities = [];

    // Starfield
    private Particle[] _stars = [];

    // TerminalHack
    private int    _termPhase;
    private int    _termLineIdx;
    private int    _termCharIdx;
    private float  _termTypingAccum;
    private float  _termBlinkAccum;
    private float  _termResultTimer;
    private bool   _termBlink;
    private readonly List<string> _termDoneLines = [];

    private static readonly string[] TerminalLines =
    [
        "$ ./init --system technolust",
        "Initializing trust engine v3.14...",
        "",
        "import { TrustEngine } from '@core/engine';",
        "import { TECHNOLUST } from '@tyt/constants';",
        "",
        "const config = {",
        "    version : '3.14.15',",
        "    verbose : true,",
        "    trust   : 0xDEADBEEF",
        "};",
        "",
        "function run(cfg) {",
        "    const engine = TrustEngine.create(cfg);",
        "    engine.calibrate();",
        "    return engine.execute();",
        "}",
        "",
        "$ run(config)",
        "[BUILD] Compiling sources........ OK",
        "[BUILD] Linking modules.......... OK",
        "[BUILD] Optimizing (1/3)......... OK",
        "[BUILD] Optimizing (2/3)......... OK",
        "[BUILD] Optimizing (3/3)......... OK",
        "[BUILD] Signing binary........... OK",
        "",
        "[SUCCESS] Build completed in 0.001ms",
        "[SUCCESS] Output ready.",
        "",
        "$ ./run --display",
        "Launching display engine...",
    ];

    private const string Message = ScreensaverSettings.DefaultText;

    public ScreensaverForm(Rectangle bounds, ScreensaverSettings settings, bool previewMode, IntPtr previewHandle)
    {
        _settings = settings;
        _previewMode = previewMode;
        _previewHandle = previewHandle;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        BackColor = _settings.BackgroundColor;
        ForeColor = _settings.TextColor;
        KeyPreview = true;

        if (_previewMode)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(0, 0, 320, 200);
            ShowInTaskbar = false;
            TopMost = false;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            ShowInTaskbar = false;
            TopMost = true;
            Cursor.Hide();
        }

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += (_, _) =>
        {
            UpdateAnimation();
            Invalidate();
        };

        KeyDown += (_, _) => CloseIfAllowed();
        MouseDown += (_, _) => CloseIfAllowed();
        MouseMove += OnMouseMoved;
        Deactivate += (_, _) => CloseIfAllowed();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        if (_previewMode && _previewHandle != IntPtr.Zero)
        {
            SetParent(Handle, _previewHandle);
            SetWindowLong(Handle, GwlStyle, WsChild | WsVisible);
            GetClientRect(_previewHandle, out var rect);
            Bounds = new Rectangle(0, 0, rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        InitializeAnimationState();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.Clear(_settings.BackgroundColor);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        switch (_settings.AnimationStyle)
        {
            case AnimationStyle.MatrixDrift:  DrawMatrixDrift(e.Graphics);  break;
            case AnimationStyle.ParticleFall: DrawParticleFall(e.Graphics); break;
            case AnimationStyle.Typewriter:   DrawTypewriter(e.Graphics);   break;
            case AnimationStyle.Wave:         DrawWave(e.Graphics);         break;
            case AnimationStyle.Glitch:       DrawGlitch(e.Graphics);       break;
            case AnimationStyle.Zoom:         DrawZoom(e.Graphics);         break;
            case AnimationStyle.Pendulum:     DrawPendulum(e.Graphics);     break;
            case AnimationStyle.Rainbow:      DrawRainbow(e.Graphics);      break;
            case AnimationStyle.Starfield:    DrawStarfield(e.Graphics);    break;
            case AnimationStyle.Neon:         DrawNeon(e.Graphics);         break;
            case AnimationStyle.Pinball:      DrawPinball(e.Graphics);      break;
            case AnimationStyle.Vortex:       DrawVortex(e.Graphics);       break;
            case AnimationStyle.TerminalHack: DrawTerminalHack(e.Graphics); break;
            default:                          DrawMainText(e.Graphics);     break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _matrixFont?.Dispose();
            if (!_previewMode)
            {
                Cursor.Show();
            }
        }

        base.Dispose(disposing);
    }

    // -------------------------------------------------------------------------
    // Initialisation
    // -------------------------------------------------------------------------

    private void InitializeAnimationState()
    {
        using var graphics = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize = graphics.MeasureString(Message, font);

        _position = new PointF(
            Math.Max(0, (ClientSize.Width - textSize.Width) / 2f),
            Math.Max(0, (ClientSize.Height - textSize.Height) / 2f));

        _spiralRadius = Math.Min(ClientSize.Width, ClientSize.Height) * 0.15f;

        _matrixFont = new Font("Courier New", 14, FontStyle.Regular, GraphicsUnit.Point);

        var style = _settings.AnimationStyle;
        var count = style == AnimationStyle.MatrixDrift ? 60 : 80;
        _particles = new Particle[count];

        for (var i = 0; i < count; i++)
        {
            ResetParticle(ref _particles[i], style, true);
        }

        // ── New animation state ───────────────────────────────────────────
        _typeCharCount    = 0;
        _typeDeleting     = false;
        _typeAccum        = 0f;
        _zoomScale        = 0.1f;
        _zoomGrowing      = true;
        _glitchActive     = false;
        _glitchTimer      = 0f;
        _hue              = 0f;
        _pendulumVelocity = 0f;
        _fadePhase        = 0f;

        // Pinball: 3 copies at staggered start positions and angles
        _pinballPositions  = new PointF[3];
        _pinballVelocities = new PointF[3];
        float[] pinAngles = [0.8f, 2.1f, 4.5f];
        float[] pinSpeeds = [1.7f, 2.1f, 1.4f];
        for (var pi = 0; pi < 3; pi++)
        {
            _pinballPositions[pi]  = new PointF(ClientSize.Width * (0.15f + pi * 0.3f), ClientSize.Height * 0.35f);
            _pinballVelocities[pi] = new PointF(
                (float)Math.Cos(pinAngles[pi]) * pinSpeeds[pi],
                (float)Math.Sin(pinAngles[pi]) * pinSpeeds[pi]);
        }

        // Starfield: 120 stars spread across virtual 3-D space
        _stars = new Particle[120];
        for (var si = 0; si < _stars.Length; si++)
            ResetStar(ref _stars[si], true);

        // TerminalHack
        _termDoneLines.Clear();
        _termPhase       = 0;
        _termLineIdx     = 0;
        _termCharIdx     = 0;
        _termTypingAccum = 0f;
        _termBlinkAccum  = 0f;
        _termResultTimer = 0f;
        _termBlink       = false;

        _lastMousePosition = MousePosition;
    }

    private void ResetStar(ref Particle star, bool randomZ = false)
    {
        star.X     = (_rng.NextSingle() - 0.5f) * 2000f;
        star.Y     = (_rng.NextSingle() - 0.5f) * 1500f;
        star.Alpha = randomZ ? _rng.Next(50, 800) : _rng.Next(500, 800); // encodes z-depth
        star.Speed = _rng.Next(3, 14);
    }

    private void ResetParticle(ref Particle p, AnimationStyle style, bool randomY = false)
    {
        if (style == AnimationStyle.MatrixDrift)
        {
            p.X = _rng.Next(0, Math.Max(1, ClientSize.Width));
            p.Y = randomY ? _rng.Next(-ClientSize.Height, 0) : -_rng.Next(20, 200);
            p.Speed = _rng.Next(2, 8);
            p.Alpha = _rng.Next(100, 255);
            p.CharIndex = _rng.Next(0, MatrixChars.Length);
        }
        else
        {
            p.X = _rng.Next(0, Math.Max(1, ClientSize.Width));
            p.Y = randomY ? _rng.Next(-ClientSize.Height, 0) : -10f;
            p.Speed = 0.5f + (float)_rng.NextDouble() * 2.5f;
            p.Alpha = _rng.Next(60, 220);
            p.CharIndex = 0;
        }
    }

    // -------------------------------------------------------------------------
    // Update
    // -------------------------------------------------------------------------

    private void UpdateAnimation()
    {
        var speed = Math.Max(1f, _settings.Speed) * 0.75f;

        switch (_settings.AnimationStyle)
        {
            case AnimationStyle.Bounce:       UpdateBounce(speed);                                break;
            case AnimationStyle.Marquee:      UpdateMarquee(speed);                               break;
            case AnimationStyle.Orbit:        UpdateOrbit(speed);                                 break;
            case AnimationStyle.FadePulse:    UpdateFadePulse(speed);                             break;
            case AnimationStyle.Spiral:       UpdateSpiral(speed);                                break;
            case AnimationStyle.MatrixDrift:  UpdateParticles(speed, AnimationStyle.MatrixDrift);  break;
            case AnimationStyle.ParticleFall: UpdateParticles(speed, AnimationStyle.ParticleFall); break;
            case AnimationStyle.Typewriter:   UpdateTypewriter(speed);                            break;
            case AnimationStyle.Wave:         UpdateWave(speed);                                  break;
            case AnimationStyle.Glitch:       UpdateGlitch(speed);                                break;
            case AnimationStyle.Zoom:         UpdateZoom(speed);                                  break;
            case AnimationStyle.Pendulum:     UpdatePendulum(speed);                              break;
            case AnimationStyle.Rainbow:      UpdateRainbow(speed);                               break;
            case AnimationStyle.Starfield:    UpdateStarfield(speed);                             break;
            case AnimationStyle.Neon:         UpdateNeon(speed);                                  break;
            case AnimationStyle.Pinball:      UpdatePinball(speed);                               break;
            case AnimationStyle.Vortex:       UpdateVortex(speed);                                break;
            case AnimationStyle.TerminalHack: UpdateTerminalHack(speed);                          break;
        }
    }

    private void UpdateBounce(float speed)
    {
        using var g = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize = g.MeasureString(Message, font);

        _position.X += _velocity.X * speed;
        _position.Y += _velocity.Y * speed;

        if (_position.X <= 0 || _position.X + textSize.Width >= ClientSize.Width)
            _velocity.X = -_velocity.X;
        if (_position.Y <= 0 || _position.Y + textSize.Height >= ClientSize.Height)
            _velocity.Y = -_velocity.Y;

        _position.X = Math.Clamp(_position.X, 0, Math.Max(0, ClientSize.Width - textSize.Width));
        _position.Y = Math.Clamp(_position.Y, 0, Math.Max(0, ClientSize.Height - textSize.Height));
    }

    private void UpdateMarquee(float speed)
    {
        _position.X -= speed * 1.8f;
        _position.Y = ClientSize.Height * 0.5f + (float)Math.Sin(_theta) * (ClientSize.Height * 0.2f);
        _theta += 0.03f * speed;
        if (_position.X < -ClientSize.Width)
            _position.X = ClientSize.Width;
    }

    private void UpdateOrbit(float speed)
    {
        _theta += 0.018f * speed;
        var radius = Math.Min(ClientSize.Width, ClientSize.Height) * 0.22f;

        using var g = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize = g.MeasureString(Message, font);

        _position.X = Math.Clamp(
            ClientSize.Width / 2f + (float)Math.Cos(_theta) * radius - textSize.Width / 2f,
            0, Math.Max(0, ClientSize.Width - textSize.Width));
        _position.Y = Math.Clamp(
            ClientSize.Height / 2f + (float)Math.Sin(_theta) * radius - textSize.Height / 2f,
            0, Math.Max(0, ClientSize.Height - textSize.Height));
    }

    private void UpdateFadePulse(float speed)
    {
        _fadePhase += 0.04f * speed;

        using var g = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize = g.MeasureString(Message, font);
        _position = new PointF(
            (ClientSize.Width - textSize.Width) / 2f,
            (ClientSize.Height - textSize.Height) / 2f);
    }

    // Spiral: text traces an Archimedean spiral expanding then contracting
    private void UpdateSpiral(float speed)
    {
        var maxRadius = Math.Min(ClientSize.Width, ClientSize.Height) * 0.38f;
        var growRate = speed * 0.4f;

        _spiralAngle += 0.045f * speed;

        if (_spiralExpanding)
        {
            _spiralRadius += growRate;
            if (_spiralRadius >= maxRadius) _spiralExpanding = false;
        }
        else
        {
            _spiralRadius -= growRate;
            if (_spiralRadius <= 12f) _spiralExpanding = true;
        }

        using var g = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize = g.MeasureString(Message, font);

        _position.X = Math.Clamp(
            ClientSize.Width / 2f + (float)Math.Cos(_spiralAngle) * _spiralRadius - textSize.Width / 2f,
            0, Math.Max(0, ClientSize.Width - textSize.Width));
        _position.Y = Math.Clamp(
            ClientSize.Height / 2f + (float)Math.Sin(_spiralAngle) * _spiralRadius - textSize.Height / 2f,
            0, Math.Max(0, ClientSize.Height - textSize.Height));
    }

    private void UpdateParticles(float speed, AnimationStyle style)
    {
        for (var i = 0; i < _particles.Length; i++)
        {
            _particles[i].Y += _particles[i].Speed * speed;

            if (style == AnimationStyle.MatrixDrift)
            {
                // Randomly mutate character for a flickering effect (every ~30 frames)
                if (_rng.Next(0, 30) == 0)
                    _particles[i].CharIndex = _rng.Next(0, MatrixChars.Length);
            }

            if (_particles[i].Y > ClientSize.Height + 20)
            {
                ResetParticle(ref _particles[i], style);
            }
        }
    }

    // ── Typewriter: characters appear one by one then delete ─────────────────
    private void UpdateTypewriter(float speed)
    {
        _typeAccum += speed * 0.5f;
        if (_typeAccum < 6f) return;
        _typeAccum = 0f;

        if (!_typeDeleting)
        {
            _typeCharCount++;
            if (_typeCharCount > Message.Length) { _typeDeleting = true; _typeAccum = -20f; }
        }
        else
        {
            _typeCharCount--;
            if (_typeCharCount < 0) { _typeDeleting = false; _typeAccum = -20f; }
        }
        _typeCharCount = Math.Clamp(_typeCharCount, 0, Message.Length);
    }

    // ── Wave: each character oscillates vertically ────────────────────────────
    private void UpdateWave(float speed) => _theta += 0.04f * speed;

    // ── Glitch: random horizontal chromatic aberration bursts ─────────────────
    private void UpdateGlitch(float speed)
    {
        _glitchTimer += speed;
        if (!_glitchActive && _rng.Next(0, Math.Max(1, (int)(90 / speed))) == 0)
        {
            _glitchActive  = true;
            _glitchOffsetX = _rng.Next(4, 22);
            _glitchTimer   = 0f;
        }
        if (_glitchActive && _glitchTimer > 6f)
            _glitchActive = false;
    }

    // ── Zoom: text scales from tiny to full size in a loop ────────────────────
    private void UpdateZoom(float speed)
    {
        var rate = speed * 0.007f;
        if (_zoomGrowing) { _zoomScale += rate; if (_zoomScale >= 1.5f) _zoomGrowing = false; }
        else              { _zoomScale -= rate; if (_zoomScale <= 0.06f) _zoomGrowing = true; }
    }

    // ── Pendulum: simple gravity pendulum ─────────────────────────────────────
    private void UpdatePendulum(float speed)
    {
        _pendulumVelocity += (float)(-Math.Sin(_theta) * 0.015 * speed);
        _theta            += _pendulumVelocity * speed;
        // Re-energise if the swing decays too much
        if (Math.Abs(_theta) < 0.08f && Math.Abs(_pendulumVelocity) < 0.003f)
            _pendulumVelocity = 0.18f;
    }

    // ── Rainbow: colour cycles through the hue spectrum ──────────────────────
    private void UpdateRainbow(float speed) => _hue = (_hue + speed * 0.5f) % 360f;

    // ── Starfield: stars fly toward the viewer (Alpha encodes z-depth) ────────
    private void UpdateStarfield(float speed)
    {
        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i].Alpha -= _stars[i].Speed * speed;
            if (_stars[i].Alpha < 1f) ResetStar(ref _stars[i]);
        }
    }

    // ── Neon: pulsing glow halo ───────────────────────────────────────────────
    private void UpdateNeon(float speed) => _theta += 0.05f * speed;

    // ── Pinball: 3 independent bouncing copies ────────────────────────────────
    private void UpdatePinball(float speed)
    {
        using var g    = CreateGraphics();
        using var font = _settings.CreateFont();
        var textSize   = g.MeasureString(Message, font);
        var maxX = Math.Max(0, ClientSize.Width  - textSize.Width);
        var maxY = Math.Max(0, ClientSize.Height - textSize.Height);

        for (var i = 0; i < _pinballPositions.Length; i++)
        {
            _pinballPositions[i].X += _pinballVelocities[i].X * speed;
            _pinballPositions[i].Y += _pinballVelocities[i].Y * speed;

            if (_pinballPositions[i].X < 0 || _pinballPositions[i].X > maxX)
            {
                _pinballVelocities[i].X = -_pinballVelocities[i].X;
                _pinballPositions[i].X  = Math.Clamp(_pinballPositions[i].X, 0, maxX);
            }
            if (_pinballPositions[i].Y < 0 || _pinballPositions[i].Y > maxY)
            {
                _pinballVelocities[i].Y = -_pinballVelocities[i].Y;
                _pinballPositions[i].Y  = Math.Clamp(_pinballPositions[i].Y, 0, maxY);
            }
        }
    }

    // ── Vortex: orbits center while slowly spinning on its own axis ───────────
    private void UpdateVortex(float speed)
    {
        _theta     += 0.022f * speed;  // orbital angle
        _fadePhase += 0.005f * speed;  // self-rotation angle (radians)
    }

    // ── TerminalHack: fake terminal typing then blinking reveal ───────────────
    private void UpdateTerminalHack(float speed)
    {
        switch (_termPhase)
        {
            case 0: // Typing code line by line
                _termTypingAccum += speed;
                const float typeThreshold = 16f;
                while (_termTypingAccum >= typeThreshold)
                {
                    _termTypingAccum -= typeThreshold;
                    if (_termLineIdx >= TerminalLines.Length)
                    {
                        _termPhase      = 1;
                        _termBlinkAccum = 0f;
                        return;
                    }
                    var line = TerminalLines[_termLineIdx];
                    if (line.Length == 0)
                    {
                        _termDoneLines.Add(string.Empty);
                        _termLineIdx++;
                        _termCharIdx = 0;
                        continue;
                    }
                    _termCharIdx++;
                    if (_termCharIdx >= line.Length)
                    {
                        _termDoneLines.Add(line);
                        _termLineIdx++;
                        _termCharIdx = 0;
                    }
                }
                break;

            case 1: // Brief pause before revealing result
                _termBlinkAccum += speed;
                if (_termBlinkAccum >= 80f)
                {
                    _termPhase       = 2;
                    _termResultTimer = 0f;
                    _termBlinkAccum  = 0f;
                    _termBlink       = true;
                }
                break;

            case 2: // Blinking TRUST YOUR TECHNOLUST
                _termBlinkAccum  += speed;
                _termResultTimer += speed;
                if (_termBlinkAccum >= 22f)
                {
                    _termBlink      = !_termBlink;
                    _termBlinkAccum = 0f;
                }
                // Restart the full cycle after ~8 seconds
                if (_termResultTimer >= 500f)
                {
                    _termDoneLines.Clear();
                    _termPhase       = 0;
                    _termLineIdx     = 0;
                    _termCharIdx     = 0;
                    _termTypingAccum = 0f;
                    _termBlinkAccum  = 0f;
                    _termResultTimer = 0f;
                    _termBlink       = false;
                }
                break;
        }
    }

    // -------------------------------------------------------------------------
    // Draw helpers
    // -------------------------------------------------------------------------

    private void DrawMainText(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var alpha = ComputeAlpha();
        using var brush = new SolidBrush(Color.FromArgb(alpha, _settings.TextColor));
        g.DrawString(Message, font, brush, _position.X, _position.Y);
    }

    // Matrix rain columns, with the main message drawn centered on top
    private void DrawMatrixDrift(System.Drawing.Graphics g)
    {
        var mf = _matrixFont ?? SystemFonts.DefaultFont;
        for (var i = 0; i < _particles.Length; i++)
        {
            var c = MatrixChars[Math.Clamp(_particles[i].CharIndex, 0, MatrixChars.Length - 1)];
            var alpha = (int)Math.Clamp(_particles[i].Alpha, 0, 255);
            using var brush = new SolidBrush(Color.FromArgb(alpha, _settings.TextColor));
            g.DrawString(c.ToString(), mf, brush, _particles[i].X, _particles[i].Y);
        }

        // Main message centred, full opacity
        using var mainFont = _settings.CreateFont();
        var textSize = g.MeasureString(Message, mainFont);
        using var mainBrush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, mainFont, mainBrush,
            (ClientSize.Width - textSize.Width) / 2f,
            (ClientSize.Height - textSize.Height) / 2f);
    }

    // Particle dot rain with the main message drawn at its animated position
    private void DrawParticleFall(System.Drawing.Graphics g)
    {
        for (var i = 0; i < _particles.Length; i++)
        {
            var alpha = (int)Math.Clamp(_particles[i].Alpha, 0, 255);
            using var brush = new SolidBrush(Color.FromArgb(alpha, _settings.TextColor));
            g.FillEllipse(brush, _particles[i].X - 2, _particles[i].Y - 2, 4, 4);
        }

        // Draw main text at current bouncing position
        using var font = _settings.CreateFont();
        using var textBrush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, font, textBrush, _position.X, _position.Y);
    }

    // ── Typewriter ────────────────────────────────────────────────────────────
    private void DrawTypewriter(System.Drawing.Graphics g)
    {
        using var font    = _settings.CreateFont();
        var fullSize      = g.MeasureString(Message, font);
        var partial       = Message[..Math.Clamp(_typeCharCount, 0, Message.Length)];
        var partialSize   = g.MeasureString(partial.Length > 0 ? partial : " ", font);

        var x = (ClientSize.Width  - fullSize.Width)    / 2f;
        var y = (ClientSize.Height - partialSize.Height) / 2f;

        using var brush = new SolidBrush(_settings.TextColor);
        if (partial.Length > 0)
            g.DrawString(partial, font, brush, x, y);

        // Blinking cursor (toggles every 500 ms)
        if ((DateTime.UtcNow.Millisecond / 500) % 2 == 0)
        {
            var cursorX = x + (partial.Length > 0 ? g.MeasureString(partial, font).Width : 0f);
            using var cb = new SolidBrush(Color.FromArgb(200, _settings.TextColor));
            g.FillRectangle(cb, cursorX, y, 3, partialSize.Height);
        }
    }

    // ── Wave ──────────────────────────────────────────────────────────────────
    private void DrawWave(System.Drawing.Graphics g)
    {
        using var font  = _settings.CreateFont();
        using var brush = new SolidBrush(_settings.TextColor);
        var amplitude   = ClientSize.Height * 0.08f;
        var totalWidth  = g.MeasureString(Message, font).Width;
        var x           = (ClientSize.Width - totalWidth) / 2f;
        var baseY       = ClientSize.Height / 2f;
        var spacing     = totalWidth / Message.Length;

        for (var i = 0; i < Message.Length; i++)
        {
            var c  = Message[i].ToString();
            var ch = g.MeasureString(c, font).Height;
            var cy = baseY - ch / 2f + (float)Math.Sin(_theta + i * 0.45f) * amplitude;
            g.DrawString(c, font, brush, x, cy);
            x += spacing;
        }
    }

    // ── Glitch ────────────────────────────────────────────────────────────────
    private void DrawGlitch(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts = g.MeasureString(Message, font);
        var x  = (ClientSize.Width  - ts.Width)  / 2f;
        var y  = (ClientSize.Height - ts.Height) / 2f;

        if (_glitchActive)
        {
            using var red  = new SolidBrush(Color.FromArgb(90, 255, 40, 40));
            using var blue = new SolidBrush(Color.FromArgb(80, 40, 100, 255));
            g.DrawString(Message, font, red,  x + _glitchOffsetX,        y);
            g.DrawString(Message, font, blue, x - _glitchOffsetX * 0.6f, y + 2);
        }
        using var brush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, font, brush, x, y);
    }

    // ── Zoom ──────────────────────────────────────────────────────────────────
    private void DrawZoom(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts    = g.MeasureString(Message, font);
        var state = g.Save();
        g.TranslateTransform(ClientSize.Width / 2f, ClientSize.Height / 2f);
        g.ScaleTransform(_zoomScale, _zoomScale);
        var alpha = (int)Math.Clamp(_zoomScale / 1.5f * 255, 30, 255);
        using var brush = new SolidBrush(Color.FromArgb(alpha, _settings.TextColor));
        g.DrawString(Message, font, brush, -ts.Width / 2f, -ts.Height / 2f);
        g.Restore(state);
    }

    // ── Pendulum ──────────────────────────────────────────────────────────────
    private void DrawPendulum(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts        = g.MeasureString(Message, font);
        var pivotX    = ClientSize.Width  / 2f;
        var pivotY    = ClientSize.Height * 0.04f;
        var armLength = ClientSize.Height * 0.52f;
        var tipX      = pivotX + (float)Math.Sin(_theta) * armLength;
        var tipY      = pivotY + (float)Math.Cos(_theta) * armLength;

        using var armPen = new Pen(Color.FromArgb(40, _settings.TextColor), 1f);
        g.DrawLine(armPen, pivotX, pivotY, tipX, tipY);

        using var brush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, font, brush, tipX - ts.Width / 2f, tipY - ts.Height / 2f);
    }

    // ── Rainbow ───────────────────────────────────────────────────────────────
    private void DrawRainbow(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts = g.MeasureString(Message, font);
        using var brush = new SolidBrush(HsvToColor(_hue, 1f, 1f));
        g.DrawString(Message, font, brush,
            (ClientSize.Width  - ts.Width)  / 2f,
            (ClientSize.Height - ts.Height) / 2f);
    }

    // ── Starfield: perspective-projected dots, text centred ───────────────────
    private void DrawStarfield(System.Drawing.Graphics g)
    {
        const float focal = 500f;
        var cx = ClientSize.Width  / 2f;
        var cy = ClientSize.Height / 2f;

        for (var i = 0; i < _stars.Length; i++)
        {
            var z          = Math.Max(1f, _stars[i].Alpha); // z-depth
            var sx         = _stars[i].X / z * focal + cx;
            var sy         = _stars[i].Y / z * focal + cy;
            var size       = Math.Max(1f, focal / z * 2.5f);
            var brightness = (int)Math.Clamp((1f - z / 800f) * 255, 40, 255);
            using var b = new SolidBrush(Color.FromArgb(brightness, _settings.TextColor));
            g.FillEllipse(b, sx - size / 2, sy - size / 2, size, size);
        }

        using var font  = _settings.CreateFont();
        using var brush = new SolidBrush(_settings.TextColor);
        var ts = g.MeasureString(Message, font);
        g.DrawString(Message, font, brush,
            (ClientSize.Width  - ts.Width)  / 2f,
            (ClientSize.Height - ts.Height) / 2f);
    }

    // ── Neon: multi-pass glow halo under sharp text ───────────────────────────
    private void DrawNeon(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts = g.MeasureString(Message, font);
        var x  = (ClientSize.Width  - ts.Width)  / 2f;
        var y  = (ClientSize.Height - ts.Height) / 2f;

        var pulse     = (float)((Math.Sin(_theta) + 1.0) / 2.0); // 0..1
        var glowAlpha = (int)(25 + pulse * 55);
        var r         = (int)(8 + pulse * 6);

        // 8-direction sample glow (9 calls total incl. sharp)
        using var glowBrush = new SolidBrush(Color.FromArgb(glowAlpha, _settings.TextColor));
        int[] offs = [-r, 0, r];
        foreach (var ox in offs)
        foreach (var oy in offs)
        {
            if (ox == 0 && oy == 0) continue;
            g.DrawString(Message, font, glowBrush, x + ox, y + oy);
        }
        using var sharpBrush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, font, sharpBrush, x, y);
    }

    // ── Pinball: 3 copies at different opacities ──────────────────────────────
    private void DrawPinball(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        int[] alphas   = [255, 110, 55];
        for (var i = 0; i < _pinballPositions.Length; i++)
        {
            using var brush = new SolidBrush(Color.FromArgb(alphas[i], _settings.TextColor));
            g.DrawString(Message, font, brush, _pinballPositions[i].X, _pinballPositions[i].Y);
        }
    }

    // ── Vortex: orbits center while spinning on its own axis ──────────────────
    private void DrawVortex(System.Drawing.Graphics g)
    {
        using var font = _settings.CreateFont();
        var ts     = g.MeasureString(Message, font);
        var orbitR = Math.Min(ClientSize.Width, ClientSize.Height) * 0.25f;
        var cx     = ClientSize.Width  / 2f + (float)Math.Cos(_theta) * orbitR;
        var cy     = ClientSize.Height / 2f + (float)Math.Sin(_theta) * orbitR;

        var state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(_fadePhase * (180f / MathF.PI));
        using var brush = new SolidBrush(_settings.TextColor);
        g.DrawString(Message, font, brush, -ts.Width / 2f, -ts.Height / 2f);
        g.Restore(state);
    }

    // ── TerminalHack: dark terminal typing → blinking result ─────────────────
    private void DrawTerminalHack(System.Drawing.Graphics g)
    {
        if (_termPhase < 2)
        {
            // Override background with terminal dark green
            g.Clear(Color.FromArgb(8, 16, 8));
            using var termFont    = new Font("Courier New", 15, FontStyle.Regular, GraphicsUnit.Point);
            using var doneBrush   = new SolidBrush(Color.FromArgb(0, 155, 55));
            using var activeBrush = new SolidBrush(Color.FromArgb(0, 230, 80));

            var lineH    = termFont.GetHeight(g) + 3f;
            var margin   = 24f;
            var maxVis   = (int)((ClientSize.Height - margin * 2f) / lineH);
            var startIdx = Math.Max(0, _termDoneLines.Count - maxVis + 1);

            var y = margin;
            for (var i = startIdx; i < _termDoneLines.Count; i++)
            {
                g.DrawString(_termDoneLines[i], termFont, doneBrush, margin, y);
                y += lineH;
            }

            // Current line being typed (phase 0 only)
            if (_termPhase == 0 && _termLineIdx < TerminalLines.Length)
            {
                var line    = TerminalLines[_termLineIdx];
                var partial = line[..Math.Min(_termCharIdx, line.Length)];

                if (partial.Length > 0)
                    g.DrawString(partial, termFont, activeBrush, margin, y);

                // Blinking block cursor
                if ((DateTime.UtcNow.Millisecond / 450) % 2 == 0)
                {
                    var cw = partial.Length > 0
                        ? g.MeasureString(partial, termFont).Width
                        : 0f;
                    using var cur = new SolidBrush(Color.FromArgb(200, 0, 230, 80));
                    g.FillRectangle(cur, margin + cw, y + 2, 10, lineH - 4);
                }
            }
        }
        else
        {
            // Result phase: use user's background and text colour, blinking
            g.Clear(_settings.BackgroundColor);
            if (_termBlink)
            {
                using var font  = _settings.CreateFont();
                using var brush = new SolidBrush(_settings.TextColor);
                var ts = g.MeasureString(Message, font);
                g.DrawString(Message, font, brush,
                    (ClientSize.Width  - ts.Width)  / 2f,
                    (ClientSize.Height - ts.Height) / 2f);
            }
        }
    }

    // ── HSV → Color conversion ────────────────────────────────────────────────
    private static Color HsvToColor(float h, float s, float v)
    {
        var hi = (int)(h / 60f) % 6;
        var f  = h / 60f - MathF.Floor(h / 60f);
        var p  = v * (1f - s);
        var q  = v * (1f - f * s);
        var t  = v * (1f - (1f - f) * s);
        var (r, gg, b) = hi switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q)
        };
        return Color.FromArgb((int)(r * 255), (int)(gg * 255), (int)(b * 255));
    }

    private int ComputeAlpha()
    {
        if (_settings.AnimationStyle != AnimationStyle.FadePulse)
            return 255;

        var normalized = ((float)Math.Sin(_fadePhase) + 1f) / 2f;
        return (int)(80 + normalized * 175);
    }

    // -------------------------------------------------------------------------
    // Input handling
    // -------------------------------------------------------------------------

    private void OnMouseMoved(object? sender, MouseEventArgs e)
    {
        if (_previewMode) return;

        if (!_inputTrackingInitialized)
        {
            _lastMousePosition = MousePosition;
            _inputTrackingInitialized = true;
            return;
        }

        var currentPosition = MousePosition;
        if (Math.Abs(currentPosition.X - _lastMousePosition.X) > 5 ||
            Math.Abs(currentPosition.Y - _lastMousePosition.Y) > 5)
        {
            Close();
        }
    }

    private void CloseIfAllowed()
    {
        if (_previewMode) return;
        Close();
    }

    // -------------------------------------------------------------------------
    // Win32 interop (preview panel embedding)
    // -------------------------------------------------------------------------

    private const int GwlStyle = -16;
    private const int WsChild = 0x40000000;
    private const int WsVisible = 0x10000000;

    [DllImport("user32.dll")]
    private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}

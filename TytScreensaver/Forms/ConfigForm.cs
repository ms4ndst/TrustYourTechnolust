using System.Drawing.Text;
using TytScreensaver.Models;
using TytScreensaver.Services;

namespace TytScreensaver.Forms;

public sealed class ConfigForm : Form
{
    // ── Palette ─────────────────────────────────────────────────────────────
    private static readonly Color ColBgDark   = Color.FromArgb(18,  18,  24);
    private static readonly Color ColBgPanel  = Color.FromArgb(28,  28,  38);
    private static readonly Color ColAccent   = Color.FromArgb(0,   200, 150);
    private static readonly Color ColAccentHi = Color.FromArgb(0,   230, 180);
    private static readonly Color ColFg       = Color.FromArgb(230, 230, 235);
    private static readonly Color ColFgDim    = Color.FromArgb(140, 140, 150);
    private static readonly Color ColBorder   = Color.FromArgb(50,  50,  60);
    private static readonly Color ColBtnBg    = Color.FromArgb(38,  38,  52);
    private static readonly Color ColBtnHover = Color.FromArgb(52,  52,  72);

    // ── State ────────────────────────────────────────────────────────────────
    private readonly SettingsService     _settingsService;
    private readonly LocalizationService _loc = new();
    private readonly ScreensaverSettings _settings;

    private Label     _previewLabel = null!;
    private Panel     _previewPanel = null!;
    private ComboBox  _animationCombo = null!;
    private TrackBar  _speedTrack = null!;
    private Label     _speedValueLabel = null!;
    private ComboBox  _languageCombo = null!;
    private ToolTip   _toolTip = null!;

    // Top-level controls rebound when language changes
    private Button _fontBtn = null!;
    private Button _textColorBtn = null!;
    private Button _bgColorBtn = null!;
    private Label  _animLabel = null!;
    private Label  _speedLabel = null!;
    private Label  _langLabel = null!;
    private Button _testBtn = null!;
    private Button _saveBtn = null!;
    private Button _cancelBtn = null!;

    public ConfigForm(SettingsService settingsService, ScreensaverSettings settings)
    {
        _settingsService = settingsService;
        _settings        = settings;

        SuspendLayout();
        BuildUi();
        ResumeLayout(false);
        PerformLayout();

        ApplyLanguage();
        LoadCurrentSettings();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // UI construction
    // ─────────────────────────────────────────────────────────────────────────

    private void BuildUi()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        ClientSize      = new Size(980, 740);
        BackColor       = ColBgDark;
        ForeColor       = ColFg;
        Font            = new Font("Segoe UI", 9.5f);
        _toolTip        = new ToolTip { AutoPopDelay = 5000, InitialDelay = 400 };

        // ── Header band ──────────────────────────────────────────────────────
        var header = new Panel
        {
            Dock      = DockStyle.None,
            Location  = new Point(0, 0),
            Size      = new Size(980, 90),
            BackColor = ColBgPanel
        };
        header.Paint += HeaderPaint;

        var titleLabel = new Label
        {
            AutoSize  = true,
            Text      = "TRUST YOUR TECHNOLUST",
            Font      = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = ColAccent,
            BackColor = Color.Transparent,
            Location  = new Point(20, 16)
        };
        header.Controls.Add(titleLabel);

        var subtitleLabel = new Label
        {
            AutoSize  = true,
            Text      = "Screensaver Settings",
            Font      = new Font("Segoe UI", 9),
            ForeColor = ColFgDim,
            BackColor = Color.Transparent,
            Location  = new Point(22, 52)
        };
        header.Controls.Add(subtitleLabel);

        // ── Section: Appearance ──────────────────────────────────────────────
        var appearanceBox = MakeGroupBox("APPEARANCE", new Point(20, 106), new Size(940, 76));

        _fontBtn = MakeAccentButton(string.Empty, new Point(12, 32), new Size(130, 32));
        _fontBtn.Click += (_, _) => ChooseFont();

        _textColorBtn = MakeAccentButton(string.Empty, new Point(152, 32), new Size(130, 32));
        _textColorBtn.Click += (_, _) => ChooseTextColor();

        _bgColorBtn = MakeAccentButton(string.Empty, new Point(292, 32), new Size(140, 32));
        _bgColorBtn.Click += (_, _) => ChooseBackgroundColor();

        appearanceBox.Controls.AddRange([ _fontBtn, _textColorBtn, _bgColorBtn ]);

        // ── Section: Animation ───────────────────────────────────────────────
        var animBox = MakeGroupBox("ANIMATION", new Point(20, 196), new Size(940, 96));

        _animLabel = MakeLabel(string.Empty, new Point(12, 20));

        _animationCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location      = new Point(12, 38),
            Width         = 280,
            BackColor     = ColBgPanel,
            ForeColor     = ColFg,
            FlatStyle     = FlatStyle.Flat
        };
        _animationCombo.Items.AddRange(Enum.GetNames<AnimationStyle>());
        _animationCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_animationCombo.SelectedItem is string name &&
                Enum.TryParse<AnimationStyle>(name, out var style))
            {
                _settings.AnimationStyle = style;
                RefreshPreview();
            }
        };

        _speedLabel = MakeLabel(string.Empty, new Point(320, 20));

        _speedTrack = new TrackBar
        {
            Minimum        = 1,
            Maximum        = 20,
            TickFrequency  = 2,
            Value          = Math.Clamp(_settings.Speed, 1, 20),
            Location       = new Point(320, 36),
            Width          = 520,
            BackColor      = ColBgPanel
        };

        _speedValueLabel = new Label
        {
            AutoSize  = true,
            ForeColor = ColAccent,
            Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location  = new Point(848, 44)
        };

        _speedTrack.Scroll += (_, _) =>
        {
            _settings.Speed          = _speedTrack.Value;
            _speedValueLabel.Text    = _speedTrack.Value.ToString();
        };

        animBox.Controls.AddRange([ _animLabel, _animationCombo, _speedLabel, _speedTrack, _speedValueLabel ]);

        // ── Section: Language ────────────────────────────────────────────────
        var langBox = MakeGroupBox("LANGUAGE", new Point(20, 318), new Size(460, 74));

        _langLabel = MakeLabel(string.Empty, new Point(12, 20));

        _languageCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location      = new Point(12, 38),
            Width         = 200,
            BackColor     = ColBgPanel,
            ForeColor     = ColFg,
            FlatStyle     = FlatStyle.Flat
        };
        _languageCombo.Items.AddRange(Enum.GetNames<AppLanguage>());
        _languageCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_languageCombo.SelectedItem is string name &&
                Enum.TryParse<AppLanguage>(name, out var lang))
            {
                _settings.Language = lang;
                ApplyLanguage();
            }
        };

        langBox.Controls.AddRange([ _langLabel, _languageCombo ]);

        // ── Preview panel ────────────────────────────────────────────────────
        var previewBox = MakeGroupBox("PREVIEW", new Point(20, 404), new Size(940, 250));

        _previewPanel = new Panel
        {
            Location    = new Point(12, 24),
            Size        = new Size(916, 214),
            BackColor   = _settings.BackgroundColor
        };
        _previewPanel.Paint += PreviewPanelPaint;

        _previewLabel = new Label
        {
            AutoSize  = true,
            Text      = ScreensaverSettings.DefaultText,
            Location  = new Point(12, 18)
        };

        _previewPanel.Controls.Add(_previewLabel);
        previewBox.Controls.Add(_previewPanel);

        // ── Button row ───────────────────────────────────────────────────────
        _testBtn = MakeAccentButton(string.Empty, new Point(20, 676), new Size(170, 34));
        _testBtn.Click += (_, _) => RunPreviewTest();

        _saveBtn   = MakePrimaryButton(string.Empty, new Point(710, 676), new Size(130, 34));
        _saveBtn.Click += (_, _) => SaveAndClose();

        _cancelBtn = MakeDimButton(string.Empty, new Point(850, 676), new Size(110, 34));
        _cancelBtn.Click += (_, _) => Close();

        Controls.AddRange([
            header, appearanceBox, animBox, langBox,
            previewBox, _testBtn, _saveBtn, _cancelBtn
        ]);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Language helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void ApplyLanguage()
    {
        var s = _loc.Get(_settings.Language);
        Text = s.WindowTitle;

        _fontBtn.Text      = s.ButtonFont;
        _textColorBtn.Text = s.ButtonTextColor;
        _bgColorBtn.Text   = s.ButtonBgColor;
        _animLabel.Text    = s.LabelAnimation;
        _speedLabel.Text   = s.LabelSpeed;
        _langLabel.Text    = s.LabelLanguage;
        _testBtn.Text      = s.ButtonTest;
        _saveBtn.Text      = s.ButtonSave;
        _cancelBtn.Text    = s.ButtonCancel;

        _toolTip.SetToolTip(_fontBtn,      s.TooltipFont);
        _toolTip.SetToolTip(_textColorBtn, s.TooltipTextColor);
        _toolTip.SetToolTip(_bgColorBtn,   s.TooltipBgColor);
        _toolTip.SetToolTip(_animationCombo, s.TooltipAnimation);
        _toolTip.SetToolTip(_speedTrack,   s.TooltipSpeed);

        if (_languageCombo.SelectedItem?.ToString() != _settings.Language.ToString())
        {
            _languageCombo.SelectedItem = _settings.Language.ToString();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Custom painting
    // ─────────────────────────────────────────────────────────────────────────

    private static void HeaderPaint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel panel) return;
        using var pen = new Pen(ColAccent, 2f);
        e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
    }

    private void PreviewPanelPaint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(ColBorder, 1f);
        e.Graphics.DrawRectangle(pen, 0, 0, _previewPanel.Width - 1, _previewPanel.Height - 1);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Factory helpers for controls
    // ─────────────────────────────────────────────────────────────────────────

    private Panel MakeGroupBox(string header, Point location, Size size)
    {
        var panel = new Panel
        {
            Location  = location,
            Size      = size,
            BackColor = ColBgPanel
        };

        var lbl = new Label
        {
            AutoSize  = true,
            Text      = header,
            Font      = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = ColFgDim,
            Location  = new Point(12, 5)
        };
        panel.Controls.Add(lbl);
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(ColBorder, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        Controls.Add(panel);
        return panel;
    }

    private static Button MakeAccentButton(string text, Point location, Size size)
    {
        var btn = new Button
        {
            Text      = text,
            Location  = location,
            Size      = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColBtnBg,
            ForeColor = ColAccent,
            Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor    = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderColor = ColAccent;
        btn.FlatAppearance.BorderSize  = 1;
        btn.FlatAppearance.MouseOverBackColor = ColBtnHover;
        return btn;
    }

    private static Button MakePrimaryButton(string text, Point location, Size size)
    {
        var btn = new Button
        {
            Text      = text,
            Location  = location,
            Size      = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColAccent,
            ForeColor = Color.Black,
            Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor    = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize  = 0;
        btn.FlatAppearance.MouseOverBackColor = ColAccentHi;
        return btn;
    }

    private static Button MakeDimButton(string text, Point location, Size size)
    {
        var btn = new Button
        {
            Text      = text,
            Location  = location,
            Size      = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColBtnBg,
            ForeColor = ColFgDim,
            Font      = new Font("Segoe UI", 9.5f),
            Cursor    = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderColor = ColBorder;
        btn.FlatAppearance.BorderSize  = 1;
        btn.FlatAppearance.MouseOverBackColor = ColBtnHover;
        return btn;
    }

    private static Label MakeLabel(string text, Point location) => new()
    {
        AutoSize  = true,
        Text      = text,
        ForeColor = ColFgDim,
        Font      = new Font("Segoe UI", 8f),
        Location  = location,
        BackColor = Color.Transparent
    };

    // ─────────────────────────────────────────────────────────────────────────
    // Settings logic
    // ─────────────────────────────────────────────────────────────────────────

    private void LoadCurrentSettings()
    {
        _animationCombo.SelectedItem  = _settings.AnimationStyle.ToString();
        _languageCombo.SelectedItem   = _settings.Language.ToString();
        _speedTrack.Value             = Math.Clamp(_settings.Speed, 1, 20);
        _speedValueLabel.Text         = _speedTrack.Value.ToString();
        RefreshPreview();
    }

    private void ChooseFont()
    {
        using var dialog = new FontDialog
        {
            Font         = _settings.CreateFont(),
            ShowColor    = false,
            FontMustExist = true
        };

        if (dialog.ShowDialog() != DialogResult.OK) return;

        _settings.FontFamilyName  = dialog.Font.FontFamily.Name;
        _settings.FontSize        = dialog.Font.Size;
        _settings.FontStyleValue  = (int)dialog.Font.Style;
        RefreshPreview();
    }

    private void ChooseTextColor()
    {
        using var dialog = new ColorDialog { Color = _settings.TextColor, FullOpen = true };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        _settings.TextColorArgb = dialog.Color.ToArgb();
        RefreshPreview();
    }

    private void ChooseBackgroundColor()
    {
        using var dialog = new ColorDialog { Color = _settings.BackgroundColor, FullOpen = true };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        _settings.BackgroundColorArgb = dialog.Color.ToArgb();
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        _previewPanel.BackColor  = _settings.BackgroundColor;
        _previewLabel.ForeColor  = _settings.TextColor;
        _previewLabel.Font       = CreateFittedPreviewFont();

        var x = Math.Max(8, (_previewPanel.Width - _previewLabel.Width) / 2);
        var y = Math.Max(4, (_previewPanel.Height - _previewLabel.Height) / 2);
        _previewLabel.Location = new Point(x, y);
        _previewPanel.Invalidate();

        using var installed = new InstalledFontCollection();
        if (!installed.Families.Any(f =>
                string.Equals(f.Name, _settings.FontFamilyName, StringComparison.OrdinalIgnoreCase)))
        {
            _settings.FontFamilyName = "Segoe UI";
        }
    }

    private Font CreateFittedPreviewFont()
    {
        var desired = _settings.CreateFont();
        using var g = _previewPanel.CreateGraphics();

        const int horizontalPadding = 16;
        const int verticalPadding = 10;
        var maxWidth = Math.Max(30, _previewPanel.Width - horizontalPadding);
        var maxHeight = Math.Max(20, _previewPanel.Height - verticalPadding);

        var testSize = desired.Size;
        while (testSize > 8f)
        {
            try
            {
                using var testFont = new Font(desired.FontFamily, testSize, desired.Style, GraphicsUnit.Point);
                var size = g.MeasureString(ScreensaverSettings.DefaultText, testFont);
                if (size.Width <= maxWidth && size.Height <= maxHeight)
                {
                    return new Font(desired.FontFamily, testSize, desired.Style, GraphicsUnit.Point);
                }
            }
            catch
            {
                break;
            }

            testSize -= 1f;
        }

        return new Font("Segoe UI", 24f, desired.Style, GraphicsUnit.Point);
    }

    private void RunPreviewTest()
    {
        _settingsService.Save(_settings);

        using var previewForm = new ScreensaverForm(
            new Rectangle(0, 0, 1000, 620), _settings, false, IntPtr.Zero)
        {
            StartPosition = FormStartPosition.CenterScreen,
            TopMost       = true
        };

        previewForm.ShowDialog(this);
    }

    private void SaveAndClose()
    {
        _settingsService.Save(_settings);
        DialogResult = DialogResult.OK;
        Close();
    }
}

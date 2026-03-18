using System.Drawing;
using System.Text.Json.Serialization;

namespace TytScreensaver.Models;

public enum AnimationStyle
{
    Bounce,
    Marquee,
    Orbit,
    FadePulse,
    Spiral,
    MatrixDrift,
    ParticleFall,
    Typewriter,
    Wave,
    Glitch,
    Zoom,
    Pendulum,
    Rainbow,
    Starfield,
    Neon,
    Pinball,
    Vortex,
    TerminalHack
}

public enum AppLanguage
{
    English,
    Swedish,
    German,
    French,
    Spanish
}

public sealed class ScreensaverSettings
{
    public const string DefaultText = "TRUST YOUR TECHNOLUST";

    public string Message { get; set; } = DefaultText;

    public string FontFamilyName { get; set; } = "Segoe UI";

    public float FontSize { get; set; } = 64f;

    public int FontStyleValue { get; set; } = (int)FontStyle.Bold;

    public int TextColorArgb { get; set; } = Color.White.ToArgb();

    public int BackgroundColorArgb { get; set; } = Color.Black.ToArgb();

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AnimationStyle AnimationStyle { get; set; } = AnimationStyle.Bounce;

    public int Speed { get; set; } = 8;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AppLanguage Language { get; set; } = AppLanguage.English;

    [JsonIgnore]
    public Color TextColor => Color.FromArgb(TextColorArgb);

    [JsonIgnore]
    public Color BackgroundColor => Color.FromArgb(BackgroundColorArgb);

    [JsonIgnore]
    public FontStyle FontStyle => (FontStyle)FontStyleValue;

    public Font CreateFont()
    {
        try
        {
            return new Font(FontFamilyName, FontSize, FontStyle, GraphicsUnit.Point);
        }
        catch
        {
            return new Font("Segoe UI", 64f, FontStyle.Bold, GraphicsUnit.Point);
        }
    }
}

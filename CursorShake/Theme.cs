using System.Windows.Media;
using Color = System.Windows.Media.Color;
using System.Windows.Media.Effects;

namespace CursorShake;

/// <summary>
/// Phosphor CRT palette from A1152 Performance (frontend/src/styles.css, app/accent.ts).
/// Brushes are shared singletons mutated by <see cref="Apply"/>, so open windows repaint when the accent changes.
/// </summary>
public static class Theme
{
    public const string DefaultAccent = "amber";

    private static readonly Dictionary<string, Color> Accents = new(StringComparer.Ordinal)
    {
        ["amber"] = Color.FromRgb(0xFF, 0xB0, 0x00),
        ["green"] = Color.FromRgb(0x33, 0xFF, 0x66),
        ["cyan"] = Color.FromRgb(0x3E, 0xE7, 0xFF),
        ["magenta"] = Color.FromRgb(0xFF, 0x4F, 0xD8),
        ["white"] = Color.FromRgb(0xE6, 0xED, 0xF5),
    };

    private static readonly Color ScreenBase = Color.FromRgb(0x07, 0x06, 0x04);

    public static readonly SolidColorBrush Alert = new(Color.FromRgb(0xFF, 0x6A, 0x3D));
    public static readonly SolidColorBrush Screen = new();
    public static readonly SolidColorBrush ScreenRaise = new();
    public static readonly SolidColorBrush ScreenGlass = new();
    public static readonly SolidColorBrush Accent = new();
    public static readonly SolidColorBrush AccentHi = new();
    public static readonly SolidColorBrush AccentDim = new();
    public static readonly SolidColorBrush AccentLow = new();
    public static readonly SolidColorBrush AccentFaint = new();
    public static readonly SolidColorBrush AccentWash = new();

    /// <summary>Phosphor glow for headings; color follows the accent.</summary>
    public static readonly DropShadowEffect Glow = new() { BlurRadius = 7, ShadowDepth = 0, Opacity = 0.55 };

    static Theme() => Apply(DefaultAccent);

    /// <summary>Applies an accent key (amber, green, cyan, magenta, white). Unknown keys fall back to amber.</summary>
    public static void Apply(string? accentKey)
    {
        if (!Accents.TryGetValue(accentKey ?? string.Empty, out var accent))
            accent = Accents[DefaultAccent];

        // Same ratios as styles.css: color-mix(in srgb, accent N%, base).
        var screen = Mix(accent, 0.06, ScreenBase);
        var screenRaise = Mix(accent, 0.09, ScreenBase);

        Screen.Color = screen;
        ScreenRaise.Color = screenRaise;
        ScreenGlass.Color = Color.FromArgb(0x99, screen.R, screen.G, screen.B);
        Accent.Color = accent;
        AccentHi.Color = Mix(accent, 0.55, Colors.White);
        AccentDim.Color = Mix(accent, 0.72, Colors.Black);
        AccentLow.Color = Mix(accent, 0.40, screen);
        AccentFaint.Color = Color.FromArgb(0x14, accent.R, accent.G, accent.B);
        AccentWash.Color = Color.FromArgb(0x2E, accent.R, accent.G, accent.B);
        Glow.Color = accent;
    }

    private static Color Mix(Color a, double weightA, Color b) => Color.FromRgb(
        Channel(a.R, weightA, b.R),
        Channel(a.G, weightA, b.G),
        Channel(a.B, weightA, b.B));

    private static byte Channel(byte a, double weightA, byte b) =>
        (byte)Math.Round(a * weightA + b * (1 - weightA));
}

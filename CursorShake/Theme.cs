using System.Windows.Media;
using Color = System.Windows.Media.Color;
using System.Windows.Media.Effects;

namespace CursorShake;

/// <summary>
/// Phosphor CRT palette from A1152 Performance (frontend/src/styles.css, app/accent.ts).
/// <see cref="Apply"/> publishes fresh brushes under the Phosphor.xaml keys, so open windows repaint.
/// Brushes are replaced, never mutated: WPF freezes resource brushes on lookup.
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
    public static SolidColorBrush Screen { get; private set; } = new();
    public static SolidColorBrush ScreenRaise { get; private set; } = new();
    public static SolidColorBrush ScreenGlass { get; private set; } = new();
    public static SolidColorBrush Accent { get; private set; } = new();
    public static SolidColorBrush AccentHi { get; private set; } = new();
    public static SolidColorBrush AccentDim { get; private set; } = new();
    public static SolidColorBrush AccentLow { get; private set; } = new();
    public static SolidColorBrush AccentFaint { get; private set; } = new();
    public static SolidColorBrush AccentWash { get; private set; } = new();

    /// <summary>Phosphor glow for headings; color follows the accent.</summary>
    public static DropShadowEffect Glow { get; private set; } = new() { BlurRadius = 7, ShadowDepth = 0, Opacity = 0.55 };

    static Theme() => Apply(DefaultAccent);

    /// <summary>Applies an accent key (amber, green, cyan, magenta, white). Unknown keys fall back to amber.</summary>
    public static void Apply(string? accentKey)
    {
        if (!Accents.TryGetValue(accentKey ?? string.Empty, out var accent))
            accent = Accents[DefaultAccent];

        // Same ratios as styles.css: color-mix(in srgb, accent N%, base).
        var screen = Mix(accent, 0.06, ScreenBase);
        var screenRaise = Mix(accent, 0.09, ScreenBase);

        Screen = Publish("ScreenBrush", screen);
        ScreenRaise = Publish("ScreenRaiseBrush", screenRaise);
        ScreenGlass = Publish("ScreenGlassBrush", Color.FromArgb(0x99, screen.R, screen.G, screen.B));
        Accent = Publish("AccentBrush", accent);
        AccentHi = Publish("AccentHiBrush", Mix(accent, 0.55, Colors.White));
        AccentDim = Publish("AccentDimBrush", Mix(accent, 0.72, Colors.Black));
        AccentLow = Publish("AccentLowBrush", Mix(accent, 0.40, screen));
        AccentFaint = Publish("AccentFaintBrush", Color.FromArgb(0x14, accent.R, accent.G, accent.B));
        AccentWash = Publish("AccentWashBrush", Color.FromArgb(0x2E, accent.R, accent.G, accent.B));
        Glow = new DropShadowEffect { BlurRadius = 7, ShadowDepth = 0, Opacity = 0.55, Color = accent };
        PublishResource("PhosphorGlow", Glow);
    }

    private static SolidColorBrush Publish(string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        PublishResource(key, brush);
        return brush;
    }

    private static void PublishResource(string key, object resource)
    {
        if (System.Windows.Application.Current is { } app)
            app.Resources[key] = resource;
    }

    private static Color Mix(Color a, double weightA, Color b) => Color.FromRgb(
        Channel(a.R, weightA, b.R),
        Channel(a.G, weightA, b.G),
        Channel(a.B, weightA, b.B));

    private static byte Channel(byte a, double weightA, byte b) =>
        (byte)Math.Round(a * weightA + b * (1 - weightA));
}

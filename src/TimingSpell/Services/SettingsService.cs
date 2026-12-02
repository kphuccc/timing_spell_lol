using System.IO;
using System.Text.Json;

namespace TimingSpell.Services;

public sealed record OverlaySettings(
    double? Left = null,
    double? Top = null,
    bool IsLocked = false,
    double Scale = 1.0);

/// <summary>
/// Persists overlay window position and lock state as JSON.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _settingsPath;

    public SettingsService(string? customPath = null)
    {
        _settingsPath = customPath ?? ResolveDefaultPath();
    }

    public OverlaySettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return new OverlaySettings();
            }

            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<OverlaySettings>(json) ?? new OverlaySettings();
        }
        catch
        {
            return new OverlaySettings();
        }
    }

    public void Save(OverlaySettings settings)
    {
        try
        {
            var dir = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch
        {
            // Ignore persistence errors so gameplay overlay never crashes on read-only paths.
        }
    }

    public const double MinScale = 0.45;
    public const double MaxScale = 2.5;

    public static double ClampScale(double scale)
    {
        if (double.IsNaN(scale) || double.IsInfinity(scale) || scale <= 0)
        {
            return 1.0;
        }

        return Math.Clamp(scale, MinScale, MaxScale);
    }

    public static (double Left, double Top) ClampToBounds(
        double left,
        double top,
        double windowWidth,
        double windowHeight,
        double virtualLeft,
        double virtualTop,
        double virtualWidth,
        double virtualHeight)
    {
        var maxLeft = Math.Max(virtualLeft, virtualLeft + virtualWidth - windowWidth);
        var maxTop = Math.Max(virtualTop, virtualTop + virtualHeight - windowHeight);

        var clampedLeft = Math.Clamp(left, virtualLeft, maxLeft);
        var clampedTop = Math.Clamp(top, virtualTop, maxTop);
        return (clampedLeft, clampedTop);
    }

    private static string ResolveDefaultPath()
    {
        var localPath = Path.Combine(AppContext.BaseDirectory, "overlay-settings.json");
        if (CanWriteToDirectory(AppContext.BaseDirectory))
        {
            return localPath;
        }

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TimingSpell");
        return Path.Combine(appDataDir, "overlay-settings.json");
    }

    private static bool CanWriteToDirectory(string directory)
    {
        try
        {
            var probeFile = Path.Combine(directory, $".write-probe-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probeFile, string.Empty);
            File.Delete(probeFile);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

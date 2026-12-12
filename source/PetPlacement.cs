using System;
using System.IO;
using System.Text.Json;

namespace CodexQuotaPet;

internal sealed class PetPlacement
{
    readonly string path;
    public bool FollowCodex { get; set; }
    public double Right { get; set; } = 18;
    public double Bottom { get; set; } = 118;
    public double Scale { get; set; } = 1;
    public int? DesktopX { get; set; }
    public int? DesktopY { get; set; }

    public PetPlacement(string path)
    {
        this.path = path;
        try
        {
            if (!File.Exists(path)) return;
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var settings = document.RootElement;
            Right = ReadNumber(settings, "right", Right, 0, 5000);
            Bottom = ReadNumber(settings, "bottom", Bottom, 0, 5000);
            Scale = ReadNumber(settings, "scale", Scale, .5, 2);
            FollowCodex = settings.TryGetProperty("followCodex", out var mode) &&
                mode.ValueKind == JsonValueKind.True;
            DesktopX = ReadCoordinate(settings, "desktopX");
            DesktopY = ReadCoordinate(settings, "desktopY");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { }
    }

    public void Save()
    {
        var temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(new
            {
                right = Right, bottom = Bottom, scale = Scale, followCodex = FollowCodex,
                desktopX = DesktopX, desktopY = DesktopY
            }));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    static double ReadNumber(JsonElement settings, string key, double fallback, double min, double max) =>
        settings.TryGetProperty(key, out var property) && property.ValueKind == JsonValueKind.Number &&
        property.TryGetDouble(out var number) && double.IsFinite(number) ? Math.Clamp(number, min, max) : fallback;

    static int? ReadCoordinate(JsonElement settings, string key) =>
        settings.TryGetProperty(key, out var property) && property.ValueKind == JsonValueKind.Number &&
        property.TryGetInt32(out var coordinate) ? coordinate : null;
}

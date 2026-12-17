using System.IO;
using System.Text.Json;

namespace Molokozavod.Services;

public sealed class Settings
{
    public string ConnectionString { get; set; } = "";
    public static Settings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new Settings();
    }
}

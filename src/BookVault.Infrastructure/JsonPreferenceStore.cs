using System.Text.Json;
using BookVault.Application;

namespace BookVault.Infrastructure;

public sealed class JsonPreferenceStore(string directory) : IPreferenceStore
{
    private readonly string path = Path.Combine(directory, "preferences.json");

    public Preferences Load()
    {
        try
        {
            var value = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path));
            if (value != null && Enum.IsDefined(value.Theme) && Enum.IsDefined(value.StartPage))
                return value;
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException) { }
        return new();
    }

    public void Save(Preferences preferences)
    {
        Directory.CreateDirectory(directory);
        var temporary = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(preferences));
            File.Move(temporary, path, true);
        }
        finally { File.Delete(temporary); }
    }
}

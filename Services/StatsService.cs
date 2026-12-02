using System.Text.Json;
using Regicide.Models;

namespace Regicide.Services;

public class StatsService
{
    private readonly string _statsPath = Path.Combine(FileSystem.AppDataDirectory, "kingskiller_stats.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public GameStats Load()
    {
        try
        {
            if (!File.Exists(_statsPath))
                return new GameStats();

            string json = File.ReadAllText(_statsPath);
            return JsonSerializer.Deserialize<GameStats>(json, JsonOptions) ?? new GameStats();
        } catch
        {
            return new GameStats();
        }
    }

    public void Save(GameStats stats)
    {
        try
        {
            string json = JsonSerializer.Serialize(stats, JsonOptions);
            File.WriteAllText(_statsPath, json);
        } catch
        {
        }
    }

    public GameStats Reset()
    {
        var fresh = new GameStats();
        Save(fresh);
        return fresh;
    }
}
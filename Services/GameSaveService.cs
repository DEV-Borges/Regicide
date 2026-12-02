using System.Text.Json;
using Regicide.Models;

namespace Regicide.Services;

public class GameSaveService
{
    private readonly string _savePath = Path.Combine(FileSystem.AppDataDirectory, "kingskiller_save.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public void Save(GameStateSnapshot snapshot)
    {
        try
        {
            string json = JsonSerializer.Serialize(snapshot, JsonOptions);
            File.WriteAllText(_savePath, json);
        } catch
        {
            // Evita travar a partida caso haja erro momentâneo de I/O
        }
    }

    public GameStateSnapshot? Load()
    {
        try
        {
            if (!File.Exists(_savePath))
                return null;

            string json = File.ReadAllText(_savePath);
            return JsonSerializer.Deserialize<GameStateSnapshot>(json, JsonOptions);
        } catch
        {
            DeleteSave();
            return null;
        }
    }

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(_savePath))
                File.Delete(_savePath);
        } catch
        {
        }
    }
}
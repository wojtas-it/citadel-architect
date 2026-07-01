using System.IO;
using UnityEngine;

/// <summary>
/// P6 — warstwa plikowa zapisu/wczytywania (JsonUtility -> plik JSON w Application.persistentDataPath).
/// JEDEN plik na scenariusz: save_{scenarioId}.json. Dzieki temu "Nowa gra" na innym scenariuszu NIE
/// kasuje zapisow pozostalych. Wszystkie operacje null-safe + try/catch (brak/uszkodzony plik nie crashuje).
/// </summary>
public static class SaveSystem
{
    static string PathFor(string scenarioId)
    {
        string safe = string.IsNullOrEmpty(scenarioId) ? "default" : scenarioId;
        return Path.Combine(Application.persistentDataPath, $"save_{safe}.json");
    }

    public static bool Exists(string scenarioId) => File.Exists(PathFor(scenarioId));

    public static void Save(SaveGame data)
    {
        if (data == null) return;
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(PathFor(data.scenarioId), json);
            Debug.Log($"SaveSystem: zapisano '{PathFor(data.scenarioId)}'.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SaveSystem: błąd zapisu - {e.Message}");
        }
    }

    public static SaveGame Load(string scenarioId)
    {
        string path = PathFor(scenarioId);
        if (!File.Exists(path)) return null;
        try
        {
            string json = File.ReadAllText(path);
            SaveGame data = JsonUtility.FromJson<SaveGame>(json);
            Debug.Log($"SaveSystem: wczytano '{path}'.");
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SaveSystem: błąd odczytu - {e.Message}");
            return null;
        }
    }

    public static void Delete(string scenarioId)
    {
        string path = PathFor(scenarioId);
        try { if (File.Exists(path)) File.Delete(path); }
        catch (System.Exception e) { Debug.LogWarning($"SaveSystem: nie usunięto - {e.Message}"); }
    }
}

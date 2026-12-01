using System.Collections.Generic;
using UnityEngine;

// Mantiene las claves antiguas de mejor marca y victorias. Cada combinación
// de dificultad y tamaño tiene además su propia lista de hasta cinco tiempos.
public static class Hashi3DRecords
{
    private const int OldEmpty = 215999;
    private const int Capacity = 5;

    private static bool Valid(int difficulty, int size)
    {
        return difficulty >= 1 && difficulty <= 3 && (size == 3 || size == 4);
    }

    private static string Name(int difficulty)
    {
        return difficulty == 1 ? "easy" : difficulty == 2 ? "medium" : "hard";
    }

    private static string LegacyPrefix(int difficulty, int size)
    {
        return Name(difficulty) + (size == 4 ? "4x4" : "");
    }

    private static string Prefix(int difficulty, int size)
    {
        return "hashi3d.top5.v1." + size + "." + difficulty + ".";
    }

    public static List<int> GetTimes(int difficulty, int size)
    {
        var result = new List<int>();
        if (!Valid(difficulty, size)) return result;
        string key = Prefix(difficulty, size);
        if (!PlayerPrefs.HasKey(key + "count"))
        {
            // La versión antigua solo guardaba un tiempo; 215999 era el
            // marcador vacío, no una marca real recuperable.
            int old = PlayerPrefs.GetInt(LegacyPrefix(difficulty, size) + "Record", 0);
            if (old > 0 && old < OldEmpty) result.Add(old);
            WriteList(key, result);
            PlayerPrefs.Save();
            return result;
        }
        int count = Mathf.Clamp(PlayerPrefs.GetInt(key + "count"), 0, Capacity);
        for (int i = 0; i < count; i++)
        {
            int value = PlayerPrefs.GetInt(key + i, -1);
            if (value >= 0) result.Add(value);
        }
        result.Sort();
        return result;
    }

    private static void WriteList(string key, List<int> values)
    {
        PlayerPrefs.SetInt(key + "count", values.Count);
        for (int i = 0; i < Capacity; i++)
        {
            if (i < values.Count) PlayerPrefs.SetInt(key + i, values[i]);
            else PlayerPrefs.DeleteKey(key + i);
        }
    }

    // Devuelve true solo para una mejor marca absoluta, como hacía el juego.
    public static bool RecordVictory(int difficulty, int size, int seconds)
    {
        if (!Valid(difficulty, size) || seconds < 0) return false;
        List<int> times = GetTimes(difficulty, size);
        bool best = times.Count == 0 || seconds < times[0];
        times.Add(seconds);
        times.Sort();
        if (times.Count > Capacity) times.RemoveRange(Capacity, times.Count - Capacity);
        WriteList(Prefix(difficulty, size), times);
        string oldKey = LegacyPrefix(difficulty, size);
        PlayerPrefs.SetInt(oldKey + "Record", times[0]);
        PlayerPrefs.SetInt(oldKey, PlayerPrefs.GetInt(oldKey, 0) + 1);
        PlayerPrefs.Save();
        return best;
    }

    public static int Victories(int difficulty, int size)
    {
        return Valid(difficulty, size) ? PlayerPrefs.GetInt(LegacyPrefix(difficulty, size), 0) : 0;
    }

    public static string Format(int seconds)
    {
        int hours = seconds / 3600;
        int minutes = (seconds / 60) % 60;
        return hours.ToString("D2") + ":" + minutes.ToString("D2") + ":" + (seconds % 60).ToString("D2");
    }
}

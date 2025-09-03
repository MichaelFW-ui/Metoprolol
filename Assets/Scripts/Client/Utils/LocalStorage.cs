using UnityEngine;
using System;

public static class LocalStorage
{
    public static string GetOrCreate(string key, Func<string> generator)
    {
        if (PlayerPrefs.HasKey(key))
            return PlayerPrefs.GetString(key);

        var value = generator();
        PlayerPrefs.SetString(key, value);
        return value;
    }
}

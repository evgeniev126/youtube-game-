using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Первый префаб в папке Chunks по типу ячейки (детерминированно по пути).</summary>
public static class ChunkPrefabResolver
{
    static readonly Dictionary<PatternCellType, string> TypeToFolder = new Dictionary<PatternCellType, string>
    {
        { PatternCellType.Up, "Assets/Chunks/Up" },
        { PatternCellType.Dn, "Assets/Chunks/Dn" },
        { PatternCellType.L, "Assets/Chunks/L" },
        { PatternCellType.R, "Assets/Chunks/R" },
        { PatternCellType.Brk, "Assets/Chunks/Brk" },
        { PatternCellType.Coin1, "Assets/Chunks/Money_1" },
        { PatternCellType.Coin2, "Assets/Chunks/Money_2" },
        { PatternCellType.Coin3, "Assets/Chunks/Money_3" },
    };

    public static GameObject Resolve(PatternCellType type)
    {
        if (type == PatternCellType.Null)
            return null;

        if (!TypeToFolder.TryGetValue(type, out string folder))
            return null;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning($"[ChunkPrefabResolver] В папке нет префабов: {folder} (тип {type}).");
            return null;
        }

        var paths = new List<string>(guids.Length);
        foreach (string guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(p))
                paths.Add(p);
        }

        paths.Sort(StringComparer.Ordinal);
        return AssetDatabase.LoadAssetAtPath<GameObject>(paths[0]);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Один ряд чанка: до 8 ячеек.</summary>
[Serializable]
public class ChunkRow
{
    public List<PatternCellType> cells = new List<PatternCellType>();
}

/// <summary>
/// Паттерн препятствий для <see cref="ChunkPatternSpawner"/>.
/// Список <see cref="spawnPrefabsInOrder"/> заполняется из редактора (<c>PatternChunkBakeUtility</c>).
/// </summary>
[CreateAssetMenu(fileName = "ChunkPatternData", menuName = "YouTube/Chunk Pattern Data")]
public class ChunkPatternData : ScriptableObject
{
    [SerializeField]
    List<ChunkRow> rows = new List<ChunkRow> { new ChunkRow() };

    [SerializeField]
    [Tooltip("Шаг следующего объекта вдоль оси бега (метры).")]
    float objectSpawnStepZ = 40f;

    [SerializeField]
    [Tooltip("Смещение первого объекта вдоль оси бега от текущей позиции бегуна (метры).")]
    float startPositionZ = 20f;

    [SerializeField]
    [Tooltip("Уплощённая очередь префабов (без Null), слева направо по рядам.")]
    List<GameObject> spawnPrefabsInOrder = new List<GameObject>();

    public IReadOnlyList<ChunkRow> Rows => rows;
    public List<ChunkRow> RowsMutable => rows;

    public float ObjectSpawnStepZ
    {
        get => objectSpawnStepZ;
        set => objectSpawnStepZ = value;
    }

    public float StartPositionZ
    {
        get => startPositionZ;
        set => startPositionZ = value;
    }

    public IReadOnlyList<GameObject> SpawnPrefabsInOrder => spawnPrefabsInOrder;

    public List<GameObject> SpawnPrefabsInOrderMutable => spawnPrefabsInOrder;

    /// <summary>Гарантирует хотя бы один ряд и не-null списки (для загрузки старых ассетов).</summary>
    public void EnsureValidStructure()
    {
        if (rows == null)
            rows = new List<ChunkRow>();
        if (rows.Count == 0)
            rows.Add(new ChunkRow());
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i] == null)
                rows[i] = new ChunkRow();
            if (rows[i].cells == null)
                rows[i].cells = new List<PatternCellType>();
        }

        if (spawnPrefabsInOrder == null)
            spawnPrefabsInOrder = new List<GameObject>();
    }
}

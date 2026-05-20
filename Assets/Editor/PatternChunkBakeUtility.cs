using UnityEngine;

/// <summary>Единая точка пересборки baked-очереди префабов из <see cref="ChunkPatternData.rows"/>.</summary>
public static class PatternChunkBakeUtility
{
    public static void Rebuild(ChunkPatternData data)
    {
        if (data == null)
            return;

        var baked = data.SpawnPrefabsInOrderMutable;
        baked.Clear();

        foreach (ChunkRow row in data.RowsMutable)
        {
            if (row?.cells == null)
                continue;

            foreach (PatternCellType cell in row.cells)
            {
                if (cell == PatternCellType.Null)
                    continue;

                baked.Add(ChunkPrefabResolver.Resolve(cell));
            }
        }
    }
}

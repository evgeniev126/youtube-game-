using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Окно редактирования паттерна чанков (YouTube Tools → Pattern Editor).</summary>
public class PatternEditorWindow : EditorWindow
{
    public const string DefaultAssetPath = "Assets/GameData/ChunkPatternData.asset";

    const string EditorPrefsAssetPathKey = "YouTubeTools.PatternEditor.ChunkPatternDataPath";

    static readonly Color[] TypeColors =
    {
        new Color(0.35f, 0.35f, 0.35f), // Null
        new Color(0.55f, 0.12f, 0.12f), // Up
        new Color(0.12f, 0.22f, 0.55f), // Dn
        new Color(0.45f, 0.42f, 0.2f), // L
        new Color(0.42f, 0.28f, 0.15f), // R
        new Color(0.35f, 0.22f, 0.12f), // Brk
        new Color(0.25f, 0.45f, 0.2f), // 1
        new Color(0.2f, 0.5f, 0.28f), // 2
        new Color(0.35f, 0.5f, 0.22f), // 3
    };

    ChunkPatternData _data;
    Vector2 _scroll;

    [MenuItem("YouTube Tools/Pattern Editor")]
    public static void Open()
    {
        GetWindow<PatternEditorWindow>("Pattern Editor");
    }

    void OnEnable()
    {
        _data = LoadOrCreateDataAsset();
        if (_data != null)
        {
            _data.EnsureValidStructure();
            PatternChunkBakeUtility.Rebuild(_data);
            SaveData();
        }
    }

    static ChunkPatternData LoadOrCreateDataAsset()
    {
        string path = EditorPrefs.GetString(EditorPrefsAssetPathKey, DefaultAssetPath);
        var existing = AssetDatabase.LoadAssetAtPath<ChunkPatternData>(path);
        if (existing != null)
            return existing;

        EnsureFoldersForAssetPath(path);

        var created = CreateInstance<ChunkPatternData>();
        AssetDatabase.CreateAsset(created, path);
        EditorPrefs.SetString(EditorPrefsAssetPathKey, path);
        AssetDatabase.SaveAssetIfDirty(created);
        return created;
    }

    static void EnsureFoldersForAssetPath(string assetPath)
    {
        string dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir))
            return;

        string[] parts = dir.Split('/');
        if (parts.Length == 0)
            return;

        string accum = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = accum + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(accum, parts[i]);
            accum = next;
        }
    }

    void SaveData()
    {
        if (_data == null)
            return;
        EditorUtility.SetDirty(_data);
        AssetDatabase.SaveAssetIfDirty(_data);
    }

    void RebuildAndSave()
    {
        if (_data == null)
            return;
        _data.EnsureValidStructure();
        PatternChunkBakeUtility.Rebuild(_data);
        SaveData();
    }

    void OnGUI()
    {
        if (_data == null)
        {
            EditorGUILayout.HelpBox("Не удалось загрузить ChunkPatternData.", MessageType.Error);
            if (GUILayout.Button("Создать заново"))
            {
                _data = LoadOrCreateDataAsset();
                RebuildAndSave();
            }

            return;
        }

        _data.EnsureValidStructure();

        var title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        GUILayout.Label("PATTERN EDITOR", title);
        EditorGUILayout.Space(4);

        EditorGUILayout.HelpBox(
            "Паттерн используется компонентом ChunkPatternSpawner в сцене. После правок ассет сохраняется автоматически.",
            MessageType.Info);

        int eventCount = 0;
        foreach (ChunkRow row in _data.RowsMutable)
        {
            if (row?.cells != null)
                eventCount += row.cells.Count;
        }

        int chunkCount = _data.RowsMutable.Count;
        EditorGUILayout.LabelField($"Events: {eventCount} | Chunks: {chunkCount} (до 8 событий на chunk)");
        EditorGUILayout.Space(6);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        for (int r = 0; r < _data.RowsMutable.Count; r++)
        {
            ChunkRow row = _data.RowsMutable[r];
            if (row.cells == null)
                row.cells = new System.Collections.Generic.List<PatternCellType>();

            EditorGUILayout.LabelField($"Chunk {r}", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < row.cells.Count; c++)
            {
                DrawCellButton(r, c);
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(4);
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(8);
        DrawLegend();

        EditorGUILayout.Space(6);
        EditorGUI.BeginChangeCheck();
        float step = EditorGUILayout.FloatField("Object spawn step Z:", _data.ObjectSpawnStepZ);
        float start = EditorGUILayout.FloatField("Start position Z:", _data.StartPositionZ);
        if (EditorGUI.EndChangeCheck())
        {
            _data.ObjectSpawnStepZ = step;
            _data.StartPositionZ = start;
            if (_data.ObjectSpawnStepZ <= 0f)
                Debug.LogWarning("[Pattern Editor] Object spawn step Z должен быть > 0 для корректной цепочки.");
            RebuildAndSave();
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Add event"))
        {
            AddEvent();
            RebuildAndSave();
        }

        if (GUILayout.Button("Reset ALL to Default"))
        {
            ResetAll();
            RebuildAndSave();
        }

        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Reset CURRENT to Default"))
        {
            ResetCurrent();
            RebuildAndSave();
        }
    }

    void DrawCellButton(int rowIndex, int cellIndex)
    {
        ChunkRow row = _data.RowsMutable[rowIndex];
        PatternCellType t = row.cells[cellIndex];
        Color bg = TypeColors[(int)t];
        GUI.backgroundColor = bg;
        string label = LabelForType(t);
        if (GUILayout.Button(label, GUILayout.Width(44), GUILayout.Height(44)))
        {
            row.cells[cellIndex] = (PatternCellType)(((int)t + 1) % 9);
            RebuildAndSave();
        }

        GUI.backgroundColor = Color.white;
    }

    static string LabelForType(PatternCellType t)
    {
        switch (t)
        {
            case PatternCellType.Null: return "-";
            case PatternCellType.Coin1: return "1";
            case PatternCellType.Coin2: return "2";
            case PatternCellType.Coin3: return "3";
            default: return t.ToString();
        }
    }

    void DrawLegend()
    {
        EditorGUILayout.LabelField("Click a cell to change type:", EditorStyles.miniLabel);
        EditorGUI.BeginDisabledGroup(true);
        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < 9; i++)
        {
            GUI.backgroundColor = TypeColors[i];
            GUILayout.Button(LabelForType((PatternCellType)i), GUILayout.Height(22), GUILayout.MinWidth(36));
            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.EndHorizontal();
        EditorGUI.EndDisabledGroup();
    }

    void AddEvent()
    {
        var rows = _data.RowsMutable;
        if (rows.Count == 0)
            rows.Add(new ChunkRow());

        ChunkRow last = rows[rows.Count - 1];
        if (last.cells == null)
            last.cells = new System.Collections.Generic.List<PatternCellType>();

        if (last.cells.Count >= 8)
        {
            var next = new ChunkRow();
            next.cells.Add(PatternCellType.Null);
            rows.Add(next);
        }
        else
            last.cells.Add(PatternCellType.Null);
    }

    void ResetAll()
    {
        _data.RowsMutable.Clear();
        _data.RowsMutable.Add(new ChunkRow());
    }

    void ResetCurrent()
    {
        var rows = _data.RowsMutable;
        if (rows.Count == 0)
            rows.Add(new ChunkRow());
        ChunkRow last = rows[rows.Count - 1];
        if (last.cells != null)
            last.cells.Clear();
    }
}

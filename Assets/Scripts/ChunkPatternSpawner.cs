using UnityEngine;

/// <summary>
/// Спавнит препятствия из <see cref="ChunkPatternData"/> вдоль оси <see cref="ForwardRunner"/>:
/// первый объект - <see cref="ChunkPatternData.StartPositionZ"/> от бегуна, далее - шаг после достижения последнего.
/// </summary>
public class ChunkPatternSpawner : MonoBehaviour
{
    [SerializeField]
    ChunkPatternData data;

    [SerializeField]
    [Tooltip("Объект, позиция которого сравнивается с препятствиями (часто корень с ForwardRunner).")]
    Transform movementTransform;

    [SerializeField]
    [Tooltip("Поворот при инстансе; если пусто — movementTransform. Позиция X/Y (плоскость вдоль бега) берётся из префаба.")]
    Transform spawnAnchor;

    [SerializeField]
    Transform spawnParent;

    [SerializeField]
    ForwardRunner forwardRunner;

    [SerializeField]
    [Tooltip("Насколько бегун должен пройти вдоль оси после последнего спавна, чтобы взять следующий.")]
    float reachEpsilon = 0.35f;

    int _nextPrefabIndex;
    Transform _lastSpawned;
    bool _firstWaveDone;

    void Awake()
    {
        if (movementTransform == null)
            movementTransform = transform;
        if (spawnAnchor == null)
            spawnAnchor = movementTransform;
        if (forwardRunner == null)
            forwardRunner = movementTransform.GetComponent<ForwardRunner>();
    }

    void OnEnable()
    {
        _nextPrefabIndex = 0;
        _lastSpawned = null;
        _firstWaveDone = false;
    }

    void Update()
    {
        if (data == null || forwardRunner == null)
            return;

        var prefabs = data.SpawnPrefabsInOrder;
        if (prefabs == null || prefabs.Count == 0)
            return;

        Vector3 axis = forwardRunner.GetAxisDirection();
        if (axis.sqrMagnitude < 1e-6f)
            return;

        axis.Normalize();

        float step = Mathf.Max(0.01f, data.ObjectSpawnStepZ);

        if (!_firstWaveDone)
        {
            TrySpawnFirst(axis, prefabs);
            return;
        }

        if (_lastSpawned == null)
            return;

        int guard = 0;
        while (_nextPrefabIndex < prefabs.Count && guard++ < 64)
        {
            float moverS = Vector3.Dot(movementTransform.position, axis);
            float lastS = Vector3.Dot(_lastSpawned.position, axis);
            if (moverS < lastS - reachEpsilon)
                break;

            GameObject prefab = prefabs[_nextPrefabIndex];
            _nextPrefabIndex++;
            if (prefab == null)
            {
                Debug.LogWarning("[ChunkPatternSpawner] Пропуск отсутствующего префаба в baked-цепочке. Создайте пустой объект в Pattern Editor или просто поменяйте заново текущий, чтобы обновить привязку префабов");
                continue;
            }

            float newS = lastS + step;
            Vector3 pos = WorldPositionFromPrefabOrthogonal(prefab, axis, newS);
            _lastSpawned = Instantiate(prefab, pos, spawnAnchor.rotation, spawnParent != null ? spawnParent : null).transform;
        }
    }

    void TrySpawnFirst(Vector3 axis, System.Collections.Generic.IReadOnlyList<GameObject> prefabs)
    {
        while (_nextPrefabIndex < prefabs.Count)
        {
            GameObject prefab = prefabs[_nextPrefabIndex];
            if (prefab == null)
            {
                Debug.LogWarning("[ChunkPatternSpawner] Пропуск отсутствующего префаба в начале цепочки. Создайте пустой объект в Pattern Editor или просто поменяйте заново текущий, чтобы обновить привязку префабов");
                _nextPrefabIndex++;
                continue;
            }

            float moverS = Vector3.Dot(movementTransform.position, axis);
            float sAlong = moverS + data.StartPositionZ;
            Vector3 pos = WorldPositionFromPrefabOrthogonal(prefab, axis, sAlong);
            _lastSpawned = Instantiate(prefab, pos, spawnAnchor.rotation, spawnParent != null ? spawnParent : null).transform;
            _nextPrefabIndex++;
            _firstWaveDone = true;
            return;
        }

        _firstWaveDone = true;
    }

    /// <summary>
    /// Мировая позиция спавна: вдоль <paramref name="axisUnit"/> - <paramref name="sAlongAxis"/>;
    /// на плоскости, перпендикулярной оси бега, - как у корня <paramref name="prefab"/> (значения из префаба, без подстановки якоря).
    /// </summary>
    public static Vector3 WorldPositionFromPrefabOrthogonal(GameObject prefab, Vector3 axisUnit, float sAlongAxis)
    {
        Vector3 p = prefab.transform.position;
        float parallel = Vector3.Dot(p, axisUnit);
        Vector3 ortho = p - parallel * axisUnit;
        return ortho + sAlongAxis * axisUnit;
    }
}

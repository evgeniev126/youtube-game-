using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Каждые <see cref="stepMeters"/> метров движения камеры вперёд по мировой Z
/// следующий по кругу объект из списка плавно сдвигается на <see cref="zOffsetPerMove"/> по Z.
/// Перемещения выполняются поочерёдно: новый сдвиг начинается после завершения предыдущего.
/// </summary>
[DisallowMultipleComponent]
public class CameraZStepCardsManager : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Камера (или объект), чью мировую Z отслеживаем.")]
    Transform cameraTransform;

    [SerializeField]
    [Tooltip("Карты по порядку: 1-й, 2-й, 3-й, снова 1-й…")]
    List<Transform> cards = new List<Transform>();

    [SerializeField]
    [Tooltip("Накопленный путь камеры по +Z между сдвигами одной карты, в метрах (N).")]
    float stepMeters = 90f;

    [SerializeField]
    [Tooltip("Добавка к мировой Z карты при срабатывании шага.")]
    float zOffsetPerMove = 247.5f;

    [SerializeField]
    [Tooltip("Длительность одного плавного сдвига по Z, в секундах.")]
    float moveDuration = 0.35f;

    [SerializeField]
    [Tooltip("Если выключено — накопление шагов и анимации не идут.")]
    bool active = true;

    float _lastCameraZ;
    float _metersSinceLastStep;
    int _nextCardIndex;
    readonly Queue<int> _pendingCardIndices = new Queue<int>();
    Coroutine _runQueueRoutine;

    void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void OnEnable()
    {
        if (cameraTransform != null)
            _lastCameraZ = cameraTransform.position.z;
        _metersSinceLastStep = 0f;
    }

    void LateUpdate()
    {
        if (!active || cameraTransform == null || cards == null || cards.Count == 0) return;

        float z = cameraTransform.position.z;
        float dz = z - _lastCameraZ;
        _lastCameraZ = z;

        if (dz <= 0f) return;

        _metersSinceLastStep += dz;
        float step = Mathf.Max(0.001f, stepMeters);
        while (_metersSinceLastStep >= step)
        {
            _metersSinceLastStep -= step;
            int idx = _nextCardIndex % cards.Count;
            _nextCardIndex++;
            _pendingCardIndices.Enqueue(idx);
        }

        if (_runQueueRoutine == null && _pendingCardIndices.Count > 0)
            _runQueueRoutine = StartCoroutine(RunMoveQueue());
    }

    IEnumerator RunMoveQueue()
    {
        while (_pendingCardIndices.Count > 0)
        {
            int idx = _pendingCardIndices.Dequeue();
            Transform t = cards[idx];
            if (t != null)
                yield return SmoothShiftZ(t, zOffsetPerMove, Mathf.Max(0.01f, moveDuration));
            else
                yield return null;
        }

        _runQueueRoutine = null;
    }

    static IEnumerator SmoothShiftZ(Transform target, float deltaZ, float duration)
    {
        Vector3 p0 = target.position;
        float z0 = p0.z;
        float z1 = z0 + deltaZ;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);
            p0.z = Mathf.Lerp(z0, z1, smoothT);
            target.position = p0;
            yield return null;
        }

        p0 = target.position;
        p0.z = z1;
        target.position = p0;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        stepMeters = Mathf.Max(0.001f, stepMeters);
        moveDuration = Mathf.Max(0.01f, moveDuration);
    }
#endif
}

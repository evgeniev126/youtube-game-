using System.Collections;
using UnityEngine;

/// <summary>
/// Смещения Jump/Duck/Left/Right на CameraPivot; Stop_and_Wait через <see cref="ForwardRunner"/>.
/// Повесить на CameraPivot; на Runner — kinematic Rigidbody + Collider (не trigger).
/// </summary>
[DisallowMultipleComponent]
public class CameraActionController : MonoBehaviour
{
    public static CameraActionController Instance { get; private set; }

    [SerializeField]
    Transform cameraPivot;

    [SerializeField]
    ForwardRunner forwardRunner;

    [Header("Jump / Duck")]
    [SerializeField]
    [Tooltip("На сколько метров (local Y) поднимается CameraPivot в пике прыжка.")]
    float jumpHeight = 0.35f;

    [SerializeField]
    [Tooltip("На сколько метров (local Y) опускается CameraPivot в нижней точке приседания.")]
    float duckDepth = 0.25f;

    [SerializeField]
    [Tooltip(
        "Скорость вертикального движения при прыжке, м/с (по модулю). " +
        "Если > 0 — время фаз считается как «высота / скорость» (см. Jump Duration). " +
        "Если 0 — используется только Jump Duration.")]
    float jumpVerticalSpeed;

    [SerializeField]
    [Tooltip(
        "Скорость вертикального движения при приседании, м/с. " +
        "Если > 0 — время фаз считается как «глубина / скорость». " +
        "Если 0 — используется только Duck Duration.")]
    float duckVerticalSpeed;

    [SerializeField]
    [Tooltip(
        "Полное время одного прыжка, секунды: фаза вверх (0 → jumpHeight) + фаза вниз (jumpHeight → 0). " +
        "Каждая фаза занимает половину этого значения. " +
        "Игнорируется, если Jump Vertical Speed > 0 (тогда длительность = 2 × jumpHeight / скорость).")]
    float jumpDuration = 0.28f;

    [SerializeField]
    [Tooltip(
        "Полное время одного приседания, секунды: фаза вниз (0 → −duckDepth) + фаза вверх обратно. " +
        "Каждая фаза — половина значения. " +
        "Игнорируется, если Duck Vertical Speed > 0 (тогда длительность = 2 × duckDepth / скорость).")]
    float duckDuration = 0.28f;

    [Header("Left / Right")]
    [SerializeField]
    float lateralOffset = 2f;

    Coroutine _activeRoutine;
    Vector3 _baseLocalPos;

    bool _stopActive;
    bool _savedRunning;
    float _savedSpeed;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"Дубликат {nameof(CameraActionController)} - оставлен первый.", this);
            return;
        }

        Instance = this;

        if (cameraPivot == null)
            cameraPivot = transform;

        if (forwardRunner == null)
            forwardRunner = GetComponentInParent<ForwardRunner>()
                ?? FindFirstObjectByType<ForwardRunner>();

        _baseLocalPos = cameraPivot.localPosition;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        _activeRoutine = null;

        if (_stopActive)
            RestoreRunner();

        ResetPivot();
    }

    /// <summary>Запускает действие. Stop_and_Wait прерывает текущее; остальные игнорируются, если занято.</summary>
    public bool TryPlay(CameraZoneAction action, float durationSeconds)
    {
        if (action == CameraZoneAction.Nothing)
            return false;

        if (cameraPivot == null)
            return false;

        if (action == CameraZoneAction.Stop_and_Wait)
        {
            BeginStopAndWait(durationSeconds);
            return true;
        }

        if (_activeRoutine != null)
            return false;

        _activeRoutine = StartCoroutine(PlayAction(action, durationSeconds));
        return true;
    }

    void BeginStopAndWait(float waitSeconds)
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }

        ResetPivot();

        if (forwardRunner != null)
        {
            _savedRunning = forwardRunner.Running;
            _savedSpeed = forwardRunner.ForwardSpeed;
            forwardRunner.Running = false;
            _stopActive = true;
        }

        _activeRoutine = StartCoroutine(StopAndWaitRoutine(waitSeconds));
    }

    IEnumerator StopAndWaitRoutine(float waitSeconds)
    {
        if (waitSeconds > 0f)
            yield return new WaitForSeconds(waitSeconds);

        RestoreRunner();
        _stopActive = false;
        _activeRoutine = null;
    }

    void RestoreRunner()
    {
        if (forwardRunner == null)
            return;

        forwardRunner.ForwardSpeed = _savedSpeed;
        forwardRunner.Running = _savedRunning;
    }

    IEnumerator PlayAction(CameraZoneAction action, float durationSeconds)
    {
        switch (action)
        {
            case CameraZoneAction.Jump:
                yield return JumpRoutine();
                break;
            case CameraZoneAction.Duck:
                yield return DuckRoutine();
                break;
            case CameraZoneAction.Left:
                yield return LateralRoutine(-lateralOffset, durationSeconds);
                break;
            case CameraZoneAction.Right:
                yield return LateralRoutine(lateralOffset, durationSeconds);
                break;
        }

        ResetPivot();
        _activeRoutine = null;
    }

    IEnumerator JumpRoutine()
    {
        float half = GetVerticalHalfDuration(jumpHeight, jumpVerticalSpeed, jumpDuration);
        yield return VerticalImpulse(jumpHeight, half);
        yield return VerticalImpulse(0f, half);
    }

    IEnumerator DuckRoutine()
    {
        float half = GetVerticalHalfDuration(duckDepth, duckVerticalSpeed, duckDuration);
        yield return VerticalImpulse(-duckDepth, half);
        yield return VerticalImpulse(0f, half);
    }

    /// <summary>Длительность одной фазы (вверх или вниз), сек.</summary>
    static float GetVerticalHalfDuration(float distance, float verticalSpeed, float totalDuration)
    {
        distance = Mathf.Max(0f, distance);
        if (verticalSpeed > 0f && distance > 0f)
            return Mathf.Max(0.01f, distance / verticalSpeed);

        return Mathf.Max(0.01f, totalDuration * 0.5f);
    }

    IEnumerator VerticalImpulse(float yOffset, float duration)
    {
        float elapsed = 0f;
        Vector3 start = cameraPivot.localPosition;
        Vector3 target = _baseLocalPos + Vector3.up * yOffset;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            cameraPivot.localPosition = Vector3.Lerp(start, target, t);
            yield return null;
        }

        cameraPivot.localPosition = target;
    }

    IEnumerator LateralRoutine(float xDelta, float holdSeconds)
    {
        Vector3 offset = _baseLocalPos;
        offset.x += xDelta;
        cameraPivot.localPosition = offset;

        if (holdSeconds > 0f)
            yield return new WaitForSeconds(holdSeconds);

        ResetPivot();
    }

    void ResetPivot()
    {
        if (cameraPivot != null)
            cameraPivot.localPosition = _baseLocalPos;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        jumpHeight = Mathf.Max(0f, jumpHeight);
        duckDepth = Mathf.Max(0f, duckDepth);
        jumpVerticalSpeed = Mathf.Max(0f, jumpVerticalSpeed);
        duckVerticalSpeed = Mathf.Max(0f, duckVerticalSpeed);
        jumpDuration = Mathf.Max(0.01f, jumpDuration);
        duckDuration = Mathf.Max(0.01f, duckDuration);
        lateralOffset = Mathf.Max(0f, lateralOffset);
    }
#endif
}

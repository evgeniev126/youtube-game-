using UnityEngine;

[CreateAssetMenu(fileName = "HeadBobConfig", menuName = "Game/Head Bob Config")]
public class HeadBobConfig : ScriptableObject
{
    [Header("Время")]
    public float frequencyHz = 2f;
    [Tooltip("Множитель времени для bob (1 = норма).")]
    public float timeScale = 1f;

    [Header("Амплитуда позиции (локально, м)")]
    public bool affectPosition = true;
    public float amplitudeY = 0.05f;

    [Header("Амплитуда поворота (градусы)")]
    public bool affectRotation = true;
    public float pitchAmplitude = 1.2f;
    public float yawAmplitude = 0.6f;
    public float rollAmplitude = 2f;

    [Header("Сглаживание")]
    [Range(0f, 1f)]
    public float smoothing = 0.25f;

    [Header("От скорости бега")]
    public bool scaleByRunSpeed;
    public AnimationCurve speedToBobScale = AnimationCurve.Linear(0f, 0.5f, 20f, 1f);

    [Header("Опционально")]
    public bool enableFovBreathe;
    [Range(0f, 10f)]
    public float fovBreatheDegrees = 0.5f;
}

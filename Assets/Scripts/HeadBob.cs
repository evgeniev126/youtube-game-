using UnityEngine;

/// <summary>
/// Локальное покачивание «головы» на дочернем объекте камеры. Родитель двигается - bob только local.
/// </summary>
[DisallowMultipleComponent]
public class HeadBob : MonoBehaviour
{
    [SerializeField]
    HeadBobConfig config;

    [SerializeField]
    ForwardRunner forwardRunner;

    [SerializeField]
    Camera targetCamera;

    [Header("Override (если config == null)")]
    public float frequencyHz = 2f;
    public float timeScale = 1f;
    public bool affectPosition = true;
    public float amplitudeY = 0.05f;
    public bool affectRotation = true;
    public float pitchAmplitude = 1.2f;
    public float yawAmplitude = 0.6f;
    public float rollAmplitude = 2f;
    [Range(0f, 1f)]
    public float smoothing = 0.25f;
    public bool scaleByRunSpeed;
    public AnimationCurve speedToBobScale = AnimationCurve.Linear(0f, 0.5f, 20f, 1f);
    public bool enableFovBreathe;
    [Range(0f, 10f)]
    public float fovBreatheDegrees = 0.5f;

    Vector3 _baseLocalPos;
    Quaternion _baseLocalRot;
    float _baseFov;
    Vector3 _smoothPosOffset;
    Vector3 _smoothEulerOffset;
    float _phase;

    void Awake()
    {
        _baseLocalPos = transform.localPosition;
        _baseLocalRot = transform.localRotation;
        if (targetCamera == null)
            targetCamera = GetComponentInChildren<Camera>();
        if (targetCamera != null)
            _baseFov = targetCamera.fieldOfView;
        if (forwardRunner == null)
            forwardRunner = FindFirstObjectByType<ForwardRunner>();
    }

    void LateUpdate()
    {
        float freq = config != null ? config.frequencyHz : frequencyHz;
        float tScale = config != null ? config.timeScale : timeScale;
        bool usePos = config != null ? config.affectPosition : affectPosition;
        float ampY = config != null ? config.amplitudeY : amplitudeY;
        bool useRot = config != null ? config.affectRotation : affectRotation;
        float pitch = config != null ? config.pitchAmplitude : pitchAmplitude;
        float yaw = config != null ? config.yawAmplitude : yawAmplitude;
        float roll = config != null ? config.rollAmplitude : rollAmplitude;
        float smooth = config != null ? config.smoothing : smoothing;
        bool scaleSpeed = config != null ? config.scaleByRunSpeed : scaleByRunSpeed;
        AnimationCurve curve = config != null ? config.speedToBobScale : speedToBobScale;
        bool fovOn = config != null ? config.enableFovBreathe : enableFovBreathe;
        float fovAmp = config != null ? config.fovBreatheDegrees : fovBreatheDegrees;

        float speedMul = 1f;
        if (scaleSpeed && forwardRunner != null)
            speedMul = curve.Evaluate(forwardRunner.ForwardSpeed);

        _phase += Time.deltaTime * Mathf.Max(0.01f, freq) * Mathf.Max(0f, tScale) * speedMul * Mathf.PI * 2f;

        float s = Mathf.Sin(_phase);
        float c = Mathf.Cos(_phase * 0.5f);

        Vector3 posTarget = Vector3.zero;
        if (usePos)
            posTarget = new Vector3(0f, ampY * s, 0f);

        Vector3 eulerTarget = Vector3.zero;
        if (useRot)
            eulerTarget = new Vector3(pitch * s, yaw * c, roll * s);

        float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(smooth), Time.deltaTime * 60f);
        _smoothPosOffset = Vector3.Lerp(_smoothPosOffset, posTarget, k);
        _smoothEulerOffset = Vector3.Lerp(_smoothEulerOffset, eulerTarget, k);

        transform.localPosition = _baseLocalPos + _smoothPosOffset;
        transform.localRotation = _baseLocalRot * Quaternion.Euler(_smoothEulerOffset);

        if (targetCamera != null && fovOn && fovAmp > 0f)
            targetCamera.fieldOfView = _baseFov + fovAmp * s;
        else if (targetCamera != null && !fovOn)
            targetCamera.fieldOfView = _baseFov;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        frequencyHz = Mathf.Max(0.01f, frequencyHz);
        timeScale = Mathf.Max(0f, timeScale);
    }
#endif
}

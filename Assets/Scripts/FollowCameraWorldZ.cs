using UnityEngine;

/// <summary>
/// Держит мировую координату Z объекта в соответствии с камерой. Обновление в LateUpdate - после движения камеры, без рывков из‑за порядка скриптов.
/// </summary>
[DisallowMultipleComponent]
public class FollowCameraWorldZ : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Камера (или другой объект), за мировой Z которого следуем.")]
    Transform cameraTransform;

    [SerializeField]
    [Tooltip("0 = мгновенно повторять Z камеры. Чуть больше 0 — плавное догоняние (подавляет мелкий джиттер).")]
    float smoothTime;

    float _smoothZ;
    float _zVelocity;

    void Awake()
    {
        if (cameraTransform == null)
        {
            Camera main = Camera.main;
            if (main != null)
                cameraTransform = main.transform;
        }

        _smoothZ = transform.position.z;
    }

    void OnEnable()
    {
        _smoothZ = transform.position.z;
        _zVelocity = 0f;
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        float targetZ = cameraTransform.position.z;

        if (smoothTime > 0.0001f)
            _smoothZ = Mathf.SmoothDamp(_smoothZ, targetZ, ref _zVelocity, smoothTime, Mathf.Infinity, Time.deltaTime);
        else
        {
            _smoothZ = targetZ;
            _zVelocity = 0f;
        }

        Vector3 p = transform.position;
        p.z = _smoothZ;
        transform.position = p;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        smoothTime = Mathf.Max(0f, smoothTime);
    }
#endif
}

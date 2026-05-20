using UnityEngine;

/// <summary>
/// Триггер-зона на префабе: при входе рига с <see cref="ForwardRunner"/> вызывает <see cref="CameraActionController"/>.
/// Collider зоны должен быть Is Trigger; на Runner - kinematic Rigidbody и не-trigger Collider.
/// </summary>
[DisallowMultipleComponent]
public class CameraActionZone : MonoBehaviour
{
    [SerializeField]
    CameraZoneAction action = CameraZoneAction.Nothing;

    [SerializeField]
    [Tooltip("N секунд для Left, Right, Stop_and_Wait.")]
    float durationSeconds = 1f;

    [SerializeField]
    [Tooltip("Если пусто — Collider на этом объекте или у дочерних.")]
    Collider zoneCollider;

    [SerializeField]
    bool triggerOnce = true;

    bool _triggered;

    void Awake()
    {
        ResolveCollider();

        if (zoneCollider != null && zoneCollider.gameObject != gameObject)
        {
            var relay = zoneCollider.GetComponent<CameraActionZoneRelay>();
            if (relay == null)
                relay = zoneCollider.gameObject.AddComponent<CameraActionZoneRelay>();
            relay.Bind(this);
        }
    }

    void ResolveCollider()
    {
        if (zoneCollider == null)
            zoneCollider = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
    }

    void OnTriggerEnter(Collider other) => HandleTriggerEnter(other);

    internal void HandleTriggerEnter(Collider other)
    {
        if (action == CameraZoneAction.Nothing)
            return;

        if (triggerOnce && _triggered)
            return;

        if (other.GetComponentInParent<ForwardRunner>() == null)
            return;

        var controller = CameraActionController.Instance;
        if (controller == null)
        {
            Debug.LogWarning(
                $"{nameof(CameraActionZone)} на «{name}»: в сцене нет {nameof(CameraActionController)} на CameraPivot.",
                this);
            return;
        }

        if (!controller.TryPlay(action, durationSeconds))
            return;

        if (triggerOnce)
            _triggered = true;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        durationSeconds = Mathf.Max(0f, durationSeconds);

        ResolveCollider();

        if (zoneCollider != null && !zoneCollider.isTrigger)
            Debug.LogWarning(
                $"{nameof(CameraActionZone)}: Collider «{zoneCollider.name}» должен быть Is Trigger.",
                this);
    }
#endif
}

/// <summary>Пересылает OnTriggerEnter с дочернего collider в <see cref="CameraActionZone"/>.</summary>
[DisallowMultipleComponent]
sealed class CameraActionZoneRelay : MonoBehaviour
{
    CameraActionZone _zone;

    public void Bind(CameraActionZone zone) => _zone = zone;

    void OnTriggerEnter(Collider other) => _zone?.HandleTriggerEnter(other);
}

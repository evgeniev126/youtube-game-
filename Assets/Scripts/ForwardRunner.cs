using UnityEngine;

public enum MoveAxis
{
    WorldZPositive = 0,
    WorldXPositive = 1,
    WorldZNegative = 2,
    WorldXNegative = 3,
}

/// <summary>
/// Двигает объект вперёд по выбранной мировой оси и добавляет метры в <see cref="RunProgress"/>.
/// </summary>
public class ForwardRunner : MonoBehaviour
{
    [SerializeField]
    RunProgress runProgress;

    [SerializeField]
    [Tooltip("М/с вдоль выбранной оси.")]
    float forwardSpeed = 8f;

    [SerializeField]
    MoveAxis moveAxis = MoveAxis.WorldZPositive;

    [SerializeField]
    [Tooltip("Если выключено — движение и счётчик не обновляются.")]
    bool running = true;

    public float ForwardSpeed
    {
        get => forwardSpeed;
        set => forwardSpeed = Mathf.Max(0f, value);
    }

    public bool Running
    {
        get => running;
        set => running = value;
    }

    public RunProgress Progress => runProgress;

    /// <summary>Единичный вектор в сторону движения по <see cref="MoveAxis"/>.</summary>
    public Vector3 GetAxisDirection() => AxisDirection;

    Vector3 AxisDirection
    {
        get
        {
            switch (moveAxis)
            {
                case MoveAxis.WorldXPositive: return Vector3.right;
                case MoveAxis.WorldXNegative: return Vector3.left;
                case MoveAxis.WorldZNegative: return Vector3.back;
                default: return Vector3.forward;
            }
        }
    }

    void Awake()
    {
        if (runProgress == null)
            runProgress = GetComponent<RunProgress>() ?? GetComponentInParent<RunProgress>();
    }

    void Update()
    {
        if (!running || forwardSpeed <= 0f || runProgress == null) return;

        float delta = forwardSpeed * Time.deltaTime;
        transform.position += AxisDirection * delta;
        runProgress.AddDistance(delta);
    }
}

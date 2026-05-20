using UnityEngine;

/// <summary>
/// Непрерывно вращает объект вокруг оси Y с заданной угловой скоростью.
/// </summary>
public class YAxisRotate : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Градусов в секунду вокруг оси Y. Положительное — по часовой стрелке при виде сверху (мир).")]
    float degreesPerSecond = 90f;

    [SerializeField]
    [Tooltip("World — вокруг мировой Y; Self — вокруг локальной Y объекта.")]
    Space rotationSpace = Space.World;

    [SerializeField]
    [Tooltip("Если выключено — вращение не применяется.")]
    bool rotating = true;

    public float DegreesPerSecond
    {
        get => degreesPerSecond;
        set => degreesPerSecond = value;
    }

    public bool Rotating
    {
        get => rotating;
        set => rotating = value;
    }

    void Update()
    {
        if (!rotating || degreesPerSecond == 0f) return;

        float angle = degreesPerSecond * Time.deltaTime;
        transform.Rotate(0f, angle, 0f, rotationSpace);
    }
}

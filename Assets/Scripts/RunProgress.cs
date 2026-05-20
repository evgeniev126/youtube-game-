using System;
using UnityEngine;

/// <summary>
/// Единый источник пройденной дистанции и лимита уровня. Подписывайте UI и логику на <see cref="OnDistanceChanged"/>.
/// </summary>
public class RunProgress : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Общая длина «забега» в метрах (для fill UI).")]
    float totalMeters = 3000f;

    [SerializeField]
    [Tooltip("Стартовое значение пройденного пути (обычно 0).")]
    float startMeters;

    float _currentMeters;

    /// <summary>Пройдено метров с начала забега.</summary>
    public float CurrentMeters => _currentMeters;

    /// <summary>Всего метров (для прогресс-бара).</summary>
    public float TotalMeters => totalMeters;

    /// <summary>01..1 для UI.</summary>
    public float Normalized => totalMeters > 0.001f ? Mathf.Clamp01(_currentMeters / totalMeters) : 0f;

    /// <summary>Вызывается при изменении дистанции: (current, total).</summary>
    public event Action<float, float> OnDistanceChanged;

    void Awake()
    {
        _currentMeters = startMeters;
    }

    void Start()
    {
        RaiseDistanceChanged();
    }

    /// <summary>Добавить пройденные метры (вызывает ForwardRunner).</summary>
    public void AddDistance(float deltaMeters)
    {
        if (deltaMeters <= 0f) return;
        _currentMeters += deltaMeters;
        RaiseDistanceChanged();
    }

    /// <summary>Сброс для нового забега.</summary>
    public void ResetProgress(float? newTotal = null)
    {
        _currentMeters = startMeters;
        if (newTotal.HasValue) totalMeters = Mathf.Max(0.01f, newTotal.Value);
        RaiseDistanceChanged();
    }

    public void SetTotalMeters(float meters)
    {
        totalMeters = Mathf.Max(0.01f, meters);
        RaiseDistanceChanged();
    }

    void RaiseDistanceChanged()
    {
        OnDistanceChanged?.Invoke(_currentMeters, totalMeters);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        totalMeters = Mathf.Max(0.01f, totalMeters);
        startMeters = Mathf.Max(0f, startMeters);
    }
#endif
}

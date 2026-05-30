using UnityEngine;

// Компонент для плавного следования камеры за целью с поддержкой ортографического режима
[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    // Настройки цели слежения
    [Header("Target")]
    [SerializeField] private Transform target; // Объект, за которым следует камера
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.2f, 0f); // Смещение точки фокусировки

    // Настройки расположения и движения камеры
    [Header("Side View")]
    [SerializeField] private Vector3 sideViewOffset = new Vector3(10f, 2f, 0f); // Смещение камеры относительно цели
    [SerializeField, Min(0f)] private float followSmoothTime = 0.12f; // Время сглаживания движения
    [SerializeField] private bool useOrthographicView = true; // Флаг использования ортографической проекции
    [SerializeField, Min(0.1f)] private float orthographicSize = 5f; // Размер ортографической камеры

    private Camera cameraComponent; // Ссылка на компонент камеры
    private Vector3 followVelocity; // Внутренняя переменная для расчета SmoothDamp

    // Инициализация при запуске
    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
        FindTargetIfNeeded();
        ApplyProjectionSettings();
    }

    // Обновление позиции после всех остальных вычислений в кадре
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateCameraPosition();
        UpdateCameraRotation();
    }

    // Применение настроек при изменении значений в инспекторе
    private void OnValidate()
    {
        if (cameraComponent == null) cameraComponent = GetComponent<Camera>();
        ApplyProjectionSettings();
    }

    // Плавное перемещение камеры к нужной позиции
    private void UpdateCameraPosition()
    {
        Vector3 desiredPosition = target.position + sideViewOffset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, followSmoothTime);
    }

    // Поворот камеры в сторону точки фокусировки
    private void UpdateCameraRotation()
    {
        Vector3 focusPoint = target.position + focusOffset;
        transform.LookAt(focusPoint, Vector3.up);
    }

    // Поиск игрока по тегу, если цель не задана вручную
    private void FindTargetIfNeeded()
    {
        if (target != null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            target = player.transform;
        }
    }

    // Настройка параметров проекции камеры
    private void ApplyProjectionSettings()
    {
        if (cameraComponent == null) return;

        cameraComponent.orthographic = useOrthographicView;
        if (useOrthographicView)
        {
            cameraComponent.orthographicSize = orthographicSize;
        }
    }
}
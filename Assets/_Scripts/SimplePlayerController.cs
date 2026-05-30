using UnityEngine;

// Компонент для управления физическим персонажем (перемещение, прыжки, респаун)
[RequireComponent(typeof(Rigidbody))]
public class SimplePlayerController : MonoBehaviour
{
    private const string GroundLayerName = "Ground"; // Имя слоя для земли

    // Настройки перемещения
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 5f; // Скорость движения по Z
    [SerializeField, Min(0f)] private float jumpForce = 6f; // Сила импульса прыжка
    [SerializeField, Min(1)] private int maxJumpCount = 2; // Максимальное количество прыжков подряд

    // Настройки проверки земли
    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask; // Маска слоя земли
    [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.25f; // Радиус сферы для проверки поверхности
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.2f; // Длина луча проверки

    // Настройки системы возрождения
    [Header("Respawn")]
    [SerializeField, Min(0.1f)] private float fallRespawnDistance = 6f; // Глубина падения до респауна
    [SerializeField, Min(0f)] private float respawnHeightOffset = 0.05f; // Высота над платформой при респауне
    [SerializeField] private bool respawnAtPlatformCenter = true; // Возрождать ли ровно по центру платформы

    private Rigidbody rb; // Физическое тело игрока
    private Collider[] ownColliders; // Все коллайдеры на объекте
    private Collider mainCollider; // Основной коллайдер

    private int resolvedGroundMask; // Вычисленная маска земли
    private float horizontalInput; // Считанный ввод по горизонтали
    private bool jumpRequested; // Запрос на прыжок в текущем кадре

    private float lockedX; // Заблокированная позиция по X
    private int jumpsRemaining; // Оставшиеся прыжки
    private Vector3 lastSafePosition; // Последняя позиция на земле

    private bool isGrounded; // Кэшированный статус нахождения на земле
    private RaycastHit currentGroundHit; // Данные о столкновении с землей

    // Инициализация компонентов и начальных состояний
    private void Awake()
    {
        ConfigureGroundMask();
        InitializeComponents();
    }

    private void Reset() => AssignGroundLayerMask();
    private void OnValidate() => AssignGroundLayerMask();

    // Сбор пользовательского ввода
    private void Update()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        if (Input.GetButtonDown("Jump")) jumpRequested = true;
    }

    // Применение физики и движения
    private void FixedUpdate()
    {
        UpdateGroundStatus();
        HandleMovement();

        if (jumpRequested)
        {
            TryJump();
            jumpRequested = false;
        }

        CheckRespawn();
    }

    // Настройка начальных параметров физики и кэширование компонентов
    private void InitializeComponents()
    {
        rb = GetComponent<Rigidbody>();
        ownColliders = GetComponentsInChildren<Collider>();
        mainCollider = GetComponent<Collider>();

        lockedX = transform.position.x;
        jumpsRemaining = maxJumpCount;
        lastSafePosition = transform.position;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezeRotation;
    }

    // Проверка нахождения на земле и обновление безопасной позиции
    private void UpdateGroundStatus()
    {
        isGrounded = CheckGroundHit(out currentGroundHit);

        if (isGrounded && rb.velocity.y <= 0.01f)
        {
            jumpsRemaining = maxJumpCount;
            UpdateLastSafePosition(currentGroundHit);
        }
    }

    // Применение скорости по оси Z и фиксация оси X
    private void HandleMovement()
    {
        Vector3 velocity = rb.velocity;
        velocity.x = 0f;
        velocity.z = horizontalInput * moveSpeed;
        rb.velocity = velocity;

        Vector3 position = rb.position;
        position.x = lockedX;
        rb.position = position;
    }

    // Попытка совершить прыжок
    private void TryJump()
    {
        if (jumpsRemaining <= 0) return;

        Vector3 velocity = rb.velocity;
        velocity.y = 0f;
        rb.velocity = velocity;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        jumpsRemaining--;
    }

    // Каст сферы для определения поверхности под игроком
    private bool CheckGroundHit(out RaycastHit hit)
    {
        if (resolvedGroundMask == 0)
        {
            hit = default;
            return false;
        }

        Bounds bounds = GetPlayerBounds();
        float castDistance = bounds.extents.y + groundCheckDistance;

        return Physics.SphereCast(bounds.center, groundCheckRadius, Vector3.down, out hit, castDistance, resolvedGroundMask, QueryTriggerInteraction.Ignore);
    }

    // Сохранение координат для последующего респауна
    private void UpdateLastSafePosition(RaycastHit groundHit)
    {
        Bounds playerBounds = GetPlayerBounds();
        Bounds groundBounds = groundHit.collider.bounds;

        float pivotToBottom = transform.position.y - playerBounds.min.y;
        float safeY = groundBounds.max.y + pivotToBottom + respawnHeightOffset;
        float safeZ = respawnAtPlatformCenter ? groundBounds.center.z : transform.position.z;

        lastSafePosition = new Vector3(lockedX, safeY, safeZ);
    }

    // Проверка падения ниже допустимого уровня
    private void CheckRespawn()
    {
        if (rb.position.y < lastSafePosition.y - fallRespawnDistance)
        {
            PerformRespawn();
        }
    }

    // Возврат игрока на последнюю безопасную точку
    private void PerformRespawn()
    {
        Vector3 respawnPosition = lastSafePosition;
        respawnPosition.x = lockedX;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = respawnPosition;
        transform.position = respawnPosition;

        jumpsRemaining = maxJumpCount;
        jumpRequested = false;
    }

    // Получение актуальных габаритов игрока
    private Bounds GetPlayerBounds()
    {
        if (mainCollider != null) return mainCollider.bounds;
        if (ownColliders.Length > 0) return ownColliders[0].bounds;
        return new Bounds(transform.position, Vector3.one);
    }

    // Настройка маски слоев для земли
    private void ConfigureGroundMask()
    {
        AssignGroundLayerMask();
        resolvedGroundMask = groundMask.value;

        if (resolvedGroundMask == 0)
        {
            Debug.LogWarning($"Слой {GroundLayerName} не найден или не задан.");
        }
    }

    // Конвертация имени слоя в битовую маску
    private void AssignGroundLayerMask()
    {
        int groundLayer = LayerMask.NameToLayer(GroundLayerName);
        if (groundLayer >= 0)
        {
            groundMask = 1 << groundLayer;
            resolvedGroundMask = groundMask.value;
        }
    }

    // Отрисовка сферы проверки земли в редакторе
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Bounds bounds = Application.isPlaying ? GetPlayerBounds() : new Bounds(transform.position, Vector3.one);
        Vector3 endPoint = bounds.center + Vector3.down * (bounds.extents.y + groundCheckDistance);
        Gizmos.DrawWireSphere(endPoint, groundCheckRadius);
    }
}
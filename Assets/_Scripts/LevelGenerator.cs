using System.Collections.Generic;
using UnityEngine;

// Класс для процедурной генерации уровней (конечных или бесконечных)
public class LevelGenerator : MonoBehaviour
{
    // Режимы генерации уровня
    public enum GenerationMode
    {
        Finite,
        Infinite
    }

    // Префабы для создания платформы
    [Header("Prefabs")]
    [SerializeField] private GameObject[] platformPrefabs; // Массив доступных платформ (первая - базовая)

    // Основные параметры генерации
    [Header("Generation Settings")]
    [SerializeField] private GenerationMode generationMode = GenerationMode.Infinite; // Текущий режим работы
    [SerializeField] private bool generateBothDirections = true; // Строить ли уровень в обе стороны по оси Z
    [SerializeField, Min(1)] private int levelLength = 10; // Длина уровня для конечного режима
    [SerializeField, Min(0.1f)] private float stepDistance = 2.5f; // Расстояние между центрами платформ
    [SerializeField] private float startZ = 0f; // Начальная позиция генерации по Z
    [SerializeField] private float startHeight = 0f; // Базовая высота платформ
    [SerializeField, Range(0f, 1f)] private float obstacleChance = 0.3f; // Вероятность появления платформы с препятствием
    [SerializeField] private float randomXOffset = 0f; // Случайное смещение платформ по оси X

    // Настройки вариативности высоты
    [Header("Height Variation")]
    [SerializeField] private bool keepFirstPlatformAtStartHeight = true; // Фиксация первой платформы на стартовой высоте
    [SerializeField] private float minHeightOffset = -1f; // Минимальное смещение по высоте
    [SerializeField] private float maxHeightOffset = 1f; // Максимальное смещение по высоте

    // Специфичные настройки бесконечного режима
    [Header("Infinite Mode")]
    [SerializeField] private Transform player; // Ссылка на трансформ игрока
    [SerializeField, Min(1)] private int initialPlatforms = 5; // Количество платформ при старте
    [SerializeField, Min(0.1f)] private float generationThreshold = 5f; // Дистанция для генерации новых платформ
    [SerializeField, Min(0.1f)] private float removeThreshold = 15f; // Дистанция удаления пройденных платформ

    private readonly Dictionary<int, GameObject> spawnedPlatforms = new Dictionary<int, GameObject>(); // Словарь активных платформ по их индексу
    private readonly List<int> indexesToRemove = new List<int>(); // Буфер индексов для удаления объектов

    // Инициализация при старте сцены
    private void Start()
    {
        if (!ValidateSetup()) return;

        if (generationMode == GenerationMode.Finite) GenerateFiniteLevel();
        else GenerateInitialInfiniteLevel();
    }

    // Регулярная проверка необходимости добавить или удалить платформы
    private void Update()
    {
        if (generationMode != GenerationMode.Infinite || player == null) return;

        float playerZ = player.position.z;
        EnsurePlatformsAround(playerZ);
        RemoveOldPlatforms(playerZ);
    }

    // Проверка корректности заполнения полей в инспекторе
    private bool ValidateSetup()
    {
        if (platformPrefabs == null || platformPrefabs.Length == 0 || platformPrefabs[0] == null)
        {
            Debug.LogError("Необходимо назначить базовый префаб платформы.");
            enabled = false;
            return false;
        }

        if (generationMode == GenerationMode.Infinite && player == null)
        {
            Debug.LogError("Для бесконечного режима необходима ссылка на игрока.");
            enabled = false;
            return false;
        }

        return true;
    }

    // Создание уровня фиксированной длины
    private void GenerateFiniteLevel()
    {
        GeneratePlatformAtIndex(0);

        for (int i = 1; i <= levelLength; i++)
        {
            GeneratePlatformAtIndex(i);
            if (generateBothDirections) GeneratePlatformAtIndex(-i);
        }
    }

    // Создание стартового куска бесконечного уровня
    private void GenerateInitialInfiniteLevel()
    {
        GeneratePlatformAtIndex(0);
        int count = Mathf.Max(1, initialPlatforms);

        for (int i = 1; i <= count; i++)
        {
            GeneratePlatformAtIndex(i);
            if (generateBothDirections) GeneratePlatformAtIndex(-i);
        }
    }

    // Поддержание достаточного количества платформ вокруг позиции игрока
    private void EnsurePlatformsAround(float currentZ)
    {
        float minZ = currentZ - generationThreshold;
        float maxZ = currentZ + generationThreshold;

        int minIndex = Mathf.FloorToInt((minZ - startZ) / stepDistance);
        int maxIndex = Mathf.CeilToInt((maxZ - startZ) / stepDistance);

        if (!generateBothDirections) minIndex = Mathf.Max(0, minIndex);

        for (int i = minIndex; i <= maxIndex; i++)
        {
            GeneratePlatformAtIndex(i);
        }
    }

    // Спавн отдельной платформы по её индексу
    private void GeneratePlatformAtIndex(int index)
    {
        if (spawnedPlatforms.ContainsKey(index)) return;

        Vector3 position = CalculatePlatformPosition(index);
        GameObject prefab = SelectPrefab(index);

        GameObject newPlatform = Instantiate(prefab, position, Quaternion.identity, transform);
        MakePlatformStatic(newPlatform);
        spawnedPlatforms.Add(index, newPlatform);
    }

    // Вычисление позиции платформы в пространстве
    private Vector3 CalculatePlatformPosition(int index)
    {
        float zPos = startZ + index * stepDistance;
        float xPos = randomXOffset > 0f ? Random.Range(-randomXOffset, randomXOffset) : 0f;
        float yPos = GetHeightForIndex(index);

        return new Vector3(xPos, yPos, zPos);
    }

    // Определение высоты для конкретной платформы
    private float GetHeightForIndex(int index)
    {
        if (index == 0 && keepFirstPlatformAtStartHeight) return startHeight;

        float min = Mathf.Min(minHeightOffset, maxHeightOffset);
        float max = Mathf.Max(minHeightOffset, maxHeightOffset);

        return startHeight + Random.Range(min, max);
    }

    // Выбор префаба платформы с учетом вероятности появления препятствий
    private GameObject SelectPrefab(int index)
    {
        if (index == 0 || platformPrefabs.Length == 1) return platformPrefabs[0];

        bool spawnObstacle = Random.value < obstacleChance;
        if (spawnObstacle && platformPrefabs[1] != null) return platformPrefabs[1];

        return platformPrefabs[0];
    }

    // Отключение физики у объектов платформы для оптимизации
    private void MakePlatformStatic(GameObject platform)
    {
        Rigidbody[] rigidbodies = platform.GetComponentsInChildren<Rigidbody>();
        foreach (var rb in rigidbodies)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // Удаление платформ, которые остались далеко позади
    private void RemoveOldPlatforms(float currentZ)
    {
        indexesToRemove.Clear();

        foreach (var pair in spawnedPlatforms)
        {
            GameObject platform = pair.Value;
            if (platform == null || Mathf.Abs(platform.transform.position.z - currentZ) > removeThreshold)
            {
                indexesToRemove.Add(pair.Key);
            }
        }

        foreach (int index in indexesToRemove)
        {
            Destroy(spawnedPlatforms[index]);
            spawnedPlatforms.Remove(index);
        }
    }
}
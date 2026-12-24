using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MapGenerator : MonoBehaviour
{
    [Header("Настройки генерации")]
    [SerializeField] private GameObject planePrefab; // Плоскость 10x10 с шейдером
    [SerializeField] private int cellSize = 5; // Размер клетки в юнити-метрах

    private const int MapSizeInCells = 128;
    private const float PlaneSize = 10f;

    [ContextMenu("Сгенерировать префаб карты")]
    public void GenerateMapPrefab()
    {
        // Валидация входных данных
        if (planePrefab == null)
        {
            Debug.LogError("❌ PlanePrefab не назначен в инспекторе!");
            return;
        }

        if (cellSize <= 0)
        {
            Debug.LogError("❌ CellSize должен быть больше 0!");
            return;
        }

        // Рассчитываем количество плоскостей по одной оси
        // Формула: (128 * CellSize) / 10
        int planesPerAxis = Mathf.CeilToInt(MapSizeInCells * cellSize / PlaneSize);

        if (planesPerAxis <= 0)
        {
            Debug.LogError($"❌ CellSize={cellSize} слишком мал! Нужно минимум 1 плоскость.");
            return;
        }

        Debug.Log($"🔧 Начинаю генерацию: {planesPerAxis}x{planesPerAxis} = {planesPerAxis * planesPerAxis} плоскостей");

        // Создаем родительский объект
        GameObject parent = new GameObject("MapRoot");

        // Создаем плоскости по сетке
        for (int z = 0; z < planesPerAxis; z++)
        {
            for (int x = 0; x < planesPerAxis; x++)
            {
                // Позиция центра плоскости
                // Первая: (5, 5), Вторая: (15, 5), Третья: (25, 5)...
                float posX = 5f + x * PlaneSize;
                float posZ = 5f + z * PlaneSize;

                Vector3 position = new Vector3(posX, 0, posZ);

                // Создаем экземпляр префаба
                GameObject plane = Instantiate(planePrefab, position, Quaternion.identity, parent.transform);
                plane.name = $"Plane_{x}_{z}";
            }
        }

#if UNITY_EDITOR
        // Сохраняем как префаб
        string path = "Assets/game/SceneGeneration/MapPrefab.prefab";

        // Проверяем, существует ли файл
        if (System.IO.File.Exists(path))
        {
            if (!EditorUtility.DisplayDialog(
                "Подтверждение",
                $"Файл {path} уже существует. Перезаписать?",
                "Да",
                "Отмена"))
            {
                DestroyImmediate(parent);
                Debug.Log("⚠️ Создание префаба отменено пользователем.");
                return;
            }
        }

        // Сохраняем префаб
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(parent, path);

        // Удаляем временный объект из сцены
        DestroyImmediate(parent);

        Debug.Log($"✅ Префаб карты создан! Путь: {path}");
        Debug.Log($"📊 Размер сетки: {planesPerAxis}x{planesPerAxis} = {planesPerAxis * planesPerAxis} плоскостей");
#else
        Debug.LogWarning("⚠️ Функция сохранения префаба работает только в редакторе Unity!");
        Debug.LogWarning($"Создано {planesPerAxis * planesPerAxis} плоскостей в объекте MapRoot");
#endif
    }

    // Вспомогательный метод для отображения информации в инспекторе
    private void OnValidate()
    {
        if (cellSize > 0)
        {
            int planesPerAxis = MapSizeInCells * cellSize / (int)PlaneSize;
            Debug.Log($"📐 При CellSize={cellSize} будет создано: {planesPerAxis}x{planesPerAxis} = {planesPerAxis * planesPerAxis} плоскостей");
        }
    }
}
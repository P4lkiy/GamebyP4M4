using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный генератор лабиринта в стиле PoE2/dungeon-crawler.
/// 
/// Алгоритм:
/// 1. Создаёт сетку ячеек, часть отключает (fillChance) для неправильной формы
/// 2. Вырезает комнаты (открытые зоны для головоломок/боёв)
/// 3. Прокладывает коридоры через Recursive Backtracking (DFS)
/// 4. Гарантирует путь от Start до Exit
/// 5. Braiding: убирает часть тупиков для создания петель (как в PoE2)
/// 6. Спавнит префабы: пол, стены, старт, выход
/// 
/// Использование:
/// - Повесить на пустой GameObject
/// - Назначить префабы в Inspector
/// - Play → лабиринт генерируется автоматически
/// - Seed = 0 → случайный лабиринт, Seed != 0 → воспроизводимый
/// </summary>
public class MazeGenerator : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════
    //  НАСТРОЙКИ В INSPECTOR
    // ═══════════════════════════════════════════════════════════

    [Header("Size")]
    public int width = 20;
    public int height = 12;
    public float cellSize = 4f;

    [Header("Shape")]
    [Range(0.3f, 1f)]
    public float fillChance = 0.7f;

    [Header("Seed")]
    [Tooltip("0 = случайный лабиринт каждый раз. Любое другое число = тот же лабиринт всегда.")]
    public int seed = 0;

    [Header("Rooms")]
    [Tooltip("Сколько комнат попытаться разместить (головоломки, арены)")]
    [Range(0, 10)]
    public int roomCount = 3;

    [Tooltip("Мин/макс размер комнаты в ячейках")]
    public Vector2Int roomSizeMin = new Vector2Int(3, 3);
    public Vector2Int roomSizeMax = new Vector2Int(5, 5);

    [Header("Braiding (петли)")]
    [Tooltip("0 = все тупики остаются. 1 = все тупики убираются (много петель, как PoE2)")]
    [Range(0f, 1f)]
    public float braidChance = 0.3f;

    [Header("Prefabs")]
    public GameObject floorPrefab;
    public GameObject wallPrefab;
    public GameObject startPrefab;
    public GameObject exitPrefab;

    [Header("Optional Prefabs")]
    [Tooltip("Префаб столба на стыках стен (оставьте пустым если не нужен)")]
    public GameObject pillarPrefab;

    [Tooltip("Префаб потолка (оставьте пустым для открытого верха)")]
    public GameObject ceilingPrefab;

    // ═══════════════════════════════════════════════════════════
    //  ВНУТРЕННИЕ ДАННЫЕ
    // ═══════════════════════════════════════════════════════════

    // Направления: Up(+Z), Right(+X), Down(-Z), Left(-X)
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up,    // 0 = Up    (+Z)
        Vector2Int.right, // 1 = Right (+X)
        Vector2Int.down,  // 2 = Down  (-Z)
        Vector2Int.left   // 3 = Left  (-X)
    };

    private Cell[,] grid;
    private System.Random rng;
    private List<RectInt> rooms = new List<RectInt>();

    // Публичные свойства для других скриптов
    /// <summary>Мировая позиция стартовой точки</summary>
    public Vector3 StartWorldPosition => CellToWorld(0, 0);

    /// <summary>Мировая позиция выхода</summary>
    public Vector3 ExitWorldPosition => CellToWorld(width - 1, height - 1);

    /// <summary>Текущий seed (полезно для UI / сохранения)</summary>
    public int CurrentSeed { get; private set; }

    /// <summary>Список комнат для размещения головоломок/врагов</summary>
    public IReadOnlyList<RectInt> Rooms => rooms.AsReadOnly();

    // ═══════════════════════════════════════════════════════════
    //  ЯЧЕЙКА ЛАБИРИНТА
    // ═══════════════════════════════════════════════════════════

    private class Cell
    {
        public bool active;   // Является ли ячейка частью лабиринта
        public bool visited;  // Посещена ли при генерации
        public bool isRoom;   // Часть комнаты (без стен внутри)

        // Стены: [0]=Up, [1]=Right, [2]=Down, [3]=Left
        public bool[] walls = { true, true, true, true };

        /// <summary>Является ли ячейка тупиком (только 1 открытый проход)</summary>
        public bool IsDeadEnd()
        {
            int openCount = 0;
            for (int i = 0; i < 4; i++)
                if (!walls[i]) openCount++;
            return openCount == 1;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  ГЛАВНЫЙ ЦИКЛ
    // ═══════════════════════════════════════════════════════════

    private void Start()
    {
        Generate();
    }

    /// <summary>
    /// Полная генерация: очистка → создание сетки → комнаты → 
    /// коридоры → braiding → гарантия пути → спавн префабов.
    /// Можно вызывать повторно для регенерации.
    /// </summary>
    public void Generate()
    {
        ClearMaze();
        InitRandom();
        CreateGrid();
        CarveRooms();
        CarvePaths();
        EnsurePathToExit();
        BraidDeadEnds();
        BuildMaze();
    }

    /// <summary>Удаляет все дочерние объекты (предыдущий лабиринт)</summary>
    public void ClearMaze()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(transform.GetChild(i).gameObject);
            else
                DestroyImmediate(transform.GetChild(i).gameObject);
        }
        rooms.Clear();
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 1: ИНИЦИАЛИЗАЦИЯ RANDOM
    // ═══════════════════════════════════════════════════════════

    private void InitRandom()
    {
        if (seed == 0)
            CurrentSeed = System.Environment.TickCount;
        else
            CurrentSeed = seed;

        rng = new System.Random(CurrentSeed);
        Debug.Log($"[MazeGenerator] Seed: {CurrentSeed} | Size: {width}x{height}");
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 2: СОЗДАНИЕ СЕТКИ
    // ═══════════════════════════════════════════════════════════

    private void CreateGrid()
    {
        grid = new Cell[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                grid[x, y] = new Cell();
                grid[x, y].active = (float)rng.NextDouble() < fillChance;
            }
        }

        // Старт и выход всегда активны
        grid[0, 0].active = true;
        grid[width - 1, height - 1].active = true;
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 3: ВЫРЕЗАНИЕ КОМНАТ
    // ═══════════════════════════════════════════════════════════

    /// <summary>
    /// Размещает прямоугольные комнаты в лабиринте.
    /// Внутри комнат стены убираются → открытые пространства
    /// для головоломок, сундуков, боссов.
    /// </summary>
    private void CarveRooms()
    {
        int attempts = 0;
        int maxAttempts = roomCount * 20; // Защита от бесконечного цикла

        while (rooms.Count < roomCount && attempts < maxAttempts)
        {
            attempts++;

            int rw = rng.Next(roomSizeMin.x, roomSizeMax.x + 1);
            int rh = rng.Next(roomSizeMin.y, roomSizeMax.y + 1);

            // Отступ от краёв минимум 1 ячейка
            int rx = rng.Next(1, width - rw - 1);
            int ry = rng.Next(1, height - rh - 1);

            RectInt newRoom = new RectInt(rx, ry, rw, rh);

            // Проверяем, не пересекается ли с другими комнатами (с отступом в 2 ячейки)
            bool overlaps = false;
            foreach (RectInt existingRoom in rooms)
            {
                RectInt expanded = new RectInt(
                    existingRoom.x - 2, existingRoom.y - 2,
                    existingRoom.width + 4, existingRoom.height + 4
                );
                if (expanded.Overlaps(newRoom))
                {
                    overlaps = true;
                    break;
                }
            }

            if (overlaps) continue;

            // Размещаем комнату
            for (int x = newRoom.xMin; x < newRoom.xMax; x++)
            {
                for (int y = newRoom.yMin; y < newRoom.yMax; y++)
                {
                    grid[x, y].active = true;
                    grid[x, y].isRoom = true;
                    grid[x, y].visited = true;

                    // Убираем стены внутри комнаты
                    if (x > newRoom.xMin) // Убрать левую стену
                    {
                        grid[x, y].walls[3] = false;
                        grid[x - 1, y].walls[1] = false;
                    }
                    if (y > newRoom.yMin) // Убрать нижнюю стену
                    {
                        grid[x, y].walls[2] = false;
                        grid[x, y - 1].walls[0] = false;
                    }
                }
            }

            rooms.Add(newRoom);
        }

        if (rooms.Count > 0)
            Debug.Log($"[MazeGenerator] Размещено комнат: {rooms.Count}");
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 4: ПРОКЛАДКА КОРИДОРОВ (Recursive Backtracking)
    // ═══════════════════════════════════════════════════════════

    private void CarvePaths()
    {
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(0, 0);

        grid[start.x, start.y].visited = true;
        stack.Push(start);

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            List<int> neighbors = GetUnvisitedNeighbors(current);

            if (neighbors.Count == 0)
            {
                stack.Pop();
                continue;
            }

            // Выбираем случайного соседа
            int dir = neighbors[rng.Next(neighbors.Count)];
            Vector2Int next = current + Directions[dir];
            int opposite = (dir + 2) % 4;

            // Убираем стену между текущей и выбранной ячейкой
            grid[current.x, current.y].walls[dir] = false;
            grid[next.x, next.y].walls[opposite] = false;

            grid[next.x, next.y].visited = true;
            stack.Push(next);
        }

        // Запускаем DFS из каждой непосещённой активной ячейки
        // (может быть если fillChance создал изолированные зоны)
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y].active && !grid[x, y].visited)
                {
                    CarveFrom(new Vector2Int(x, y));
                }
            }
        }
    }

    /// <summary>DFS из конкретной ячейки (для изолированных зон)</summary>
    private void CarveFrom(Vector2Int start)
    {
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        grid[start.x, start.y].visited = true;
        stack.Push(start);

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            List<int> neighbors = GetUnvisitedNeighbors(current);

            if (neighbors.Count == 0)
            {
                stack.Pop();
                continue;
            }

            int dir = neighbors[rng.Next(neighbors.Count)];
            Vector2Int next = current + Directions[dir];
            int opposite = (dir + 2) % 4;

            grid[current.x, current.y].walls[dir] = false;
            grid[next.x, next.y].walls[opposite] = false;

            grid[next.x, next.y].visited = true;
            stack.Push(next);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 5: ГАРАНТИЯ ПУТИ ОТ START ДО EXIT
    // ═══════════════════════════════════════════════════════════

    /// <summary>
    /// BFS от старта. Если Exit недостижим — прорубаем стены по пути.
    /// Это критично, потому что fillChance может изолировать выход.
    /// </summary>
    private void EnsurePathToExit()
    {
        Vector2Int startPos = new Vector2Int(0, 0);
        Vector2Int exitPos = new Vector2Int(width - 1, height - 1);

        // BFS для проверки достижимости
        if (BFS(startPos, exitPos) != null) return; // Путь уже есть

        Debug.Log("[MazeGenerator] Путь к выходу не найден — прорубаем...");

        // Прорубаем прямой путь, активируя ячейки и убирая стены
        Vector2Int current = startPos;
        while (current != exitPos)
        {
            // Двигаемся к выходу: сначала по X, потом по Y
            Vector2Int next;
            int dir;

            if (current.x < exitPos.x)
            {
                next = current + Vector2Int.right;
                dir = 1; // Right
            }
            else if (current.x > exitPos.x)
            {
                next = current + Vector2Int.left;
                dir = 3; // Left
            }
            else if (current.y < exitPos.y)
            {
                next = current + Vector2Int.up;
                dir = 0; // Up
            }
            else
            {
                next = current + Vector2Int.down;
                dir = 2; // Down
            }

            int opposite = (dir + 2) % 4;

            grid[next.x, next.y].active = true;
            grid[next.x, next.y].visited = true;

            grid[current.x, current.y].walls[dir] = false;
            grid[next.x, next.y].walls[opposite] = false;

            current = next;
        }
    }

    /// <summary>BFS поиск пути. Возвращает путь или null.</summary>
    private List<Vector2Int> BFS(Vector2Int from, Vector2Int to)
    {
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        queue.Enqueue(from);
        cameFrom[from] = from;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            if (current == to)
            {
                // Восстанавливаем путь
                List<Vector2Int> path = new List<Vector2Int>();
                Vector2Int step = to;
                while (step != from)
                {
                    path.Add(step);
                    step = cameFrom[step];
                }
                path.Add(from);
                path.Reverse();
                return path;
            }

            for (int i = 0; i < 4; i++)
            {
                // Проход есть только если стена убрана
                if (grid[current.x, current.y].walls[i]) continue;

                Vector2Int next = current + Directions[i];
                if (!InBounds(next)) continue;
                if (!grid[next.x, next.y].active) continue;
                if (cameFrom.ContainsKey(next)) continue;

                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }

        return null; // Путь не найден
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 6: BRAIDING (убирание тупиков → петли)
    // ═══════════════════════════════════════════════════════════

    /// <summary>
    /// Убирает часть тупиков, создавая альтернативные маршруты.
    /// В PoE2 лабиринт не линейный — всегда есть несколько путей.
    /// braidChance = 0.3 означает 30% тупиков станут проходами.
    /// </summary>
    private void BraidDeadEnds()
    {
        if (braidChance <= 0f) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!grid[x, y].active) continue;
                if (!grid[x, y].IsDeadEnd()) continue;
                if ((float)rng.NextDouble() > braidChance) continue;

                // Найти стену, которую можно убрать
                List<int> closedWalls = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    if (!grid[x, y].walls[i]) continue; // Уже открыта

                    Vector2Int neighbor = new Vector2Int(x, y) + Directions[i];
                    if (InBounds(neighbor) && grid[neighbor.x, neighbor.y].active)
                    {
                        closedWalls.Add(i);
                    }
                }

                if (closedWalls.Count == 0) continue;

                // Предпочитаем убирать стену к другому тупику (красивее)
                int wallToRemove = -1;
                foreach (int dir in closedWalls)
                {
                    Vector2Int n = new Vector2Int(x, y) + Directions[dir];
                    if (grid[n.x, n.y].IsDeadEnd())
                    {
                        wallToRemove = dir;
                        break;
                    }
                }

                if (wallToRemove == -1)
                    wallToRemove = closedWalls[rng.Next(closedWalls.Count)];

                Vector2Int target = new Vector2Int(x, y) + Directions[wallToRemove];
                int opposite = (wallToRemove + 2) % 4;

                grid[x, y].walls[wallToRemove] = false;
                grid[target.x, target.y].walls[opposite] = false;
            }
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  ШАГ 7: ПОСТРОЕНИЕ 3D-ЛАБИРИНТА (СПАВН ПРЕФАБОВ)
    // ═══════════════════════════════════════════════════════════

    public void BuildMaze()
    {
        // Контейнеры для организации Hierarchy
        Transform floorsParent = CreateContainer("Floors");
        Transform wallsParent = CreateContainer("Walls");
        Transform pillarsParent = pillarPrefab != null ? CreateContainer("Pillars") : null;
        Transform ceilingsParent = ceilingPrefab != null ? CreateContainer("Ceilings") : null;

        // Отслеживаем позиции стен чтобы не дублировать (общие стены соседних ячеек)
        HashSet<string> placedWalls = new HashSet<string>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!grid[x, y].active) continue;

                Vector3 cellCenter = CellToWorld(x, y);

                // ── ПОЛ ──
                if (floorPrefab != null)
                {
                    Instantiate(floorPrefab, cellCenter, Quaternion.identity, floorsParent);
                }

                // ── ПОТОЛОК ──
                if (ceilingPrefab != null)
                {
                    Vector3 ceilingPos = cellCenter + Vector3.up * cellSize * 0.75f;
                    Instantiate(ceilingPrefab, ceilingPos, Quaternion.identity, ceilingsParent);
                }

                float half = cellSize / 2f;
                float wallY = cellSize * 0.375f; // Высота центра стены

                // ── СТЕНЫ ──
                // Up wall (+Z)
                if (grid[x, y].walls[0])
                {
                    string key = WallKey(x, y, 0);
                    if (!placedWalls.Contains(key))
                    {
                        Vector3 pos = cellCenter + new Vector3(0f, wallY, half);
                        Instantiate(wallPrefab, pos, Quaternion.identity, wallsParent);
                        placedWalls.Add(key);
                    }
                }

                // Right wall (+X)
                if (grid[x, y].walls[1])
                {
                    string key = WallKey(x, y, 1);
                    if (!placedWalls.Contains(key))
                    {
                        Vector3 pos = cellCenter + new Vector3(half, wallY, 0f);
                        Instantiate(wallPrefab, pos, Quaternion.Euler(0f, 90f, 0f), wallsParent);
                        placedWalls.Add(key);
                    }
                }

                // Down wall (-Z)
                if (grid[x, y].walls[2])
                {
                    string key = WallKey(x, y, 2);
                    if (!placedWalls.Contains(key))
                    {
                        Vector3 pos = cellCenter + new Vector3(0f, wallY, -half);
                        Instantiate(wallPrefab, pos, Quaternion.identity, wallsParent);
                        placedWalls.Add(key);
                    }
                }

                // Left wall (-X)
                if (grid[x, y].walls[3])
                {
                    string key = WallKey(x, y, 3);
                    if (!placedWalls.Contains(key))
                    {
                        Vector3 pos = cellCenter + new Vector3(-half, wallY, 0f);
                        Instantiate(wallPrefab, pos, Quaternion.Euler(0f, 90f, 0f), wallsParent);
                        placedWalls.Add(key);
                    }
                }

                // ── СТОЛБЫ НА УГЛАХ ──
                if (pillarPrefab != null)
                {
                    SpawnCornerPillars(x, y, cellCenter, half, wallY, pillarsParent);
                }
            }
        }

        // ── СТАРТ И ВЫХОД ──
        if (startPrefab != null)
        {
            Instantiate(startPrefab, CellToWorld(0, 0), Quaternion.identity, transform);
        }

        if (exitPrefab != null)
        {
            Instantiate(
                exitPrefab,
                CellToWorld(width - 1, height - 1),
                Quaternion.identity,
                transform
            );
        }

        // Делаем все стены и полы Static для батчинга
        SetStaticRecursive(floorsParent.gameObject);
        SetStaticRecursive(wallsParent.gameObject);
        if (pillarsParent != null) SetStaticRecursive(pillarsParent.gameObject);

        Debug.Log($"[MazeGenerator] Лабиринт построен! " +
                  $"Ячеек: {CountActiveCells()}, Комнат: {rooms.Count}, " +
                  $"Seed: {CurrentSeed}");
    }

    // ═══════════════════════════════════════════════════════════
    //  УТИЛИТЫ
    // ═══════════════════════════════════════════════════════════

    /// <summary>Конвертация координат ячейки в мировые координаты</summary>
    public Vector3 CellToWorld(int x, int y)
    {
        return new Vector3(x * cellSize, 0f, y * cellSize);
    }

    /// <summary>Конвертация мировых координат в координаты ячейки</summary>
    public Vector2Int WorldToCell(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.z / cellSize)
        );
    }

    /// <summary>Проверка что координаты внутри сетки</summary>
    private bool InBounds(Vector2Int p)
    {
        return p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;
    }

    /// <summary>Список непосещённых активных соседей</summary>
    private List<int> GetUnvisitedNeighbors(Vector2Int cell)
    {
        List<int> result = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            Vector2Int next = cell + Directions[i];
            if (InBounds(next) && grid[next.x, next.y].active && !grid[next.x, next.y].visited)
            {
                result.Add(i);
            }
        }
        return result;
    }

    /// <summary>
    /// Уникальный ключ для стены (чтобы общая стена двух ячеек не спавнилась дважды).
    /// Стена между (2,3) справа = стена между (3,3) слева → один ключ.
    /// </summary>
    private string WallKey(int x, int y, int dir)
    {
        Vector2Int a = new Vector2Int(x, y);
        Vector2Int b = a + Directions[dir];

        // Всегда сортируем: меньшая координата первая
        if (a.x > b.x || (a.x == b.x && a.y > b.y))
        {
            Vector2Int temp = a;
            a = b;
            b = temp;
        }

        // Горизонтальная или вертикальная стена
        string orientation = (dir == 0 || dir == 2) ? "H" : "V";
        return $"{a.x},{a.y}-{b.x},{b.y}-{orientation}";
    }

    /// <summary>Создаёт пустой контейнер в Hierarchy для организации</summary>
    private Transform CreateContainer(string name)
    {
        GameObject container = new GameObject(name);
        container.transform.SetParent(transform);
        container.transform.localPosition = Vector3.zero;
        return container.transform;
    }

    /// <summary>Спавнит столбы на углах ячейки (где сходятся стены)</summary>
    private void SpawnCornerPillars(int x, int y, Vector3 center, float half, float wallY, Transform parent)
    {
        // 4 угла ячейки
        Vector3[] corners = {
            center + new Vector3(-half, wallY, -half), // нижний-левый
            center + new Vector3( half, wallY, -half), // нижний-правый
            center + new Vector3(-half, wallY,  half), // верхний-левый
            center + new Vector3( half, wallY,  half), // верхний-правый
        };

        // Ставим столб только если рядом есть хотя бы 1 стена
        // (иначе столбы будут посреди комнат)
        bool hasLeftOrDown = grid[x, y].walls[3] || grid[x, y].walls[2];
        bool hasRightOrDown = grid[x, y].walls[1] || grid[x, y].walls[2];
        bool hasLeftOrUp = grid[x, y].walls[3] || grid[x, y].walls[0];
        bool hasRightOrUp = grid[x, y].walls[1] || grid[x, y].walls[0];

        if (hasLeftOrDown)
            Instantiate(pillarPrefab, corners[0], Quaternion.identity, parent);
        if (hasRightOrDown)
            Instantiate(pillarPrefab, corners[1], Quaternion.identity, parent);
        if (hasLeftOrUp)
            Instantiate(pillarPrefab, corners[2], Quaternion.identity, parent);
        if (hasRightOrUp)
            Instantiate(pillarPrefab, corners[3], Quaternion.identity, parent);
    }

    /// <summary>Рекурсивно помечает все объекты как Static (для батчинга)</summary>
    private void SetStaticRecursive(GameObject obj)
    {
        obj.isStatic = true;
        foreach (Transform child in obj.transform)
        {
            SetStaticRecursive(child.gameObject);
        }
    }

    /// <summary>Считает активные ячейки</summary>
    private int CountActiveCells()
    {
        int count = 0;
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (grid[x, y].active) count++;
        return count;
    }

    // ═══════════════════════════════════════════════════════════
    //  ПУБЛИЧНЫЕ МЕТОДЫ ДЛЯ ДРУГИХ СКРИПТОВ
    // ═══════════════════════════════════════════════════════════

    /// <summary>Проверяет, является ли ячейка проходимой</summary>
    public bool IsCellWalkable(int x, int y)
    {
        if (!InBounds(new Vector2Int(x, y))) return false;
        return grid[x, y].active;
    }

    /// <summary>Проверяет, есть ли стена в направлении</summary>
    public bool HasWall(int x, int y, int direction)
    {
        if (!InBounds(new Vector2Int(x, y))) return true;
        if (!grid[x, y].active) return true;
        return grid[x, y].walls[direction];
    }

    /// <summary>Находит случайную проходимую позицию (для спавна врагов/предметов)</summary>
    public Vector3 GetRandomWalkablePosition()
    {
        int maxAttempts = 100;
        for (int i = 0; i < maxAttempts; i++)
        {
            int x = rng.Next(0, width);
            int y = rng.Next(0, height);

            if (grid[x, y].active && !(x == 0 && y == 0) &&
                !(x == width - 1 && y == height - 1))
            {
                return CellToWorld(x, y);
            }
        }
        return CellToWorld(width / 2, height / 2);
    }

    /// <summary>Возвращает все тупики (для размещения сундуков/секретов)</summary>
    public List<Vector3> GetDeadEndPositions()
    {
        List<Vector3> deadEnds = new List<Vector3>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!grid[x, y].active) continue;
                if (x == 0 && y == 0) continue;         // Не старт
                if (x == width - 1 && y == height - 1) continue; // Не выход

                if (grid[x, y].IsDeadEnd())
                {
                    deadEnds.Add(CellToWorld(x, y));
                }
            }
        }
        return deadEnds;
    }

    /// <summary>Возвращает центр случайной комнаты (для головоломок/боссов)</summary>
    public Vector3 GetRandomRoomCenter()
    {
        if (rooms.Count == 0)
        {
            Debug.LogWarning("[MazeGenerator] Нет комнат! Возвращаю центр лабиринта.");
            return CellToWorld(width / 2, height / 2);
        }

        RectInt room = rooms[rng.Next(rooms.Count)];
        float cx = (room.xMin + room.xMax - 1) * 0.5f;
        float cy = (room.yMin + room.yMax - 1) * 0.5f;
        return new Vector3(cx * cellSize, 0f, cy * cellSize);
    }

    // ═══════════════════════════════════════════════════════════
    //  GIZMOS ДЛЯ ДЕБАГА В SCENE VIEW
    // ═══════════════════════════════════════════════════════════

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (grid == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!grid[x, y].active) continue;

                Vector3 center = CellToWorld(x, y);

                // Пол ячейки
                Gizmos.color = grid[x, y].isRoom
                    ? new Color(0.2f, 0.6f, 0.2f, 0.3f)  // Зелёный для комнат
                    : new Color(0.3f, 0.3f, 0.3f, 0.3f);  // Серый для коридоров

                Gizmos.DrawCube(center, new Vector3(cellSize * 0.9f, 0.1f, cellSize * 0.9f));

                // Стены
                Gizmos.color = Color.red;
                float half = cellSize / 2f;

                if (grid[x, y].walls[0]) // Up
                    Gizmos.DrawLine(center + new Vector3(-half, 0.5f, half),
                                    center + new Vector3(half, 0.5f, half));
                if (grid[x, y].walls[1]) // Right
                    Gizmos.DrawLine(center + new Vector3(half, 0.5f, -half),
                                    center + new Vector3(half, 0.5f, half));
                if (grid[x, y].walls[2]) // Down
                    Gizmos.DrawLine(center + new Vector3(-half, 0.5f, -half),
                                    center + new Vector3(half, 0.5f, -half));
                if (grid[x, y].walls[3]) // Left
                    Gizmos.DrawLine(center + new Vector3(-half, 0.5f, -half),
                                    center + new Vector3(-half, 0.5f, half));
            }
        }

        // Старт (синий) и Выход (жёлтый)
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(CellToWorld(0, 0) + Vector3.up, 0.5f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(CellToWorld(width - 1, height - 1) + Vector3.up, 0.5f);

        // Комнаты (зелёная рамка)
        Gizmos.color = Color.green;
        foreach (RectInt room in rooms)
        {
            Vector3 roomCenter = new Vector3(
                (room.xMin + room.xMax - 1) * 0.5f * cellSize,
                1f,
                (room.yMin + room.yMax - 1) * 0.5f * cellSize
            );
            Vector3 roomSize = new Vector3(room.width * cellSize, 0.1f, room.height * cellSize);
            Gizmos.DrawWireCube(roomCenter, roomSize);
        }
    }
#endif
}
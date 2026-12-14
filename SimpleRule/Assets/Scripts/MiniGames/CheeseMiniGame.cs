using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Мышь и кошки": доведи мышку до норы, не попавшись кошкам.
/// Один ход = шаг на соседнюю клетку или ожидание (тап по мышке). Кошки ходят туда-сюда по своим маршрутам.
/// Доска лежит на коробке (оси X/Z якоря), тап - по клетке на доске.
/// Модели кошки и мышки берутся из CheeseModels; если их нет - простые фигуры.
/// </summary>
public class CheeseMiniGame : MiniGameBase
{
    public static GameObject CatPrefab;
    public static GameObject MousePrefab;

    const int N = 5;
    const float Cell = 0.035f;
    const float Lift = 0.006f;
    const float CatWidth = Cell * 0.8f;   // ширина кошки на доске
    const float MouseWidth = Cell * 0.6f; // ширина мышки
    public static float CatScale = 1f;    // множитель размера кошки (задаётся в CheeseModels)
    public static float MouseScale = 1f;  // множитель размера мышки
    const float ModelYaw = 0f;            // добавочный поворот, если модель идёт боком (90, 180, -90)

    class Level
    {
        public List<Vector2Int[]> paths = new List<Vector2Int[]>();
        public List<int> starts = new List<int>();
        public HashSet<Vector2Int> stones = new HashSet<Vector2Int>();
    }

    static Vector2Int[] Row(int z, int a, int b)
    {
        var l = new List<Vector2Int>(); int s = b >= a ? 1 : -1;
        for (int x = a; x != b + s; x += s) l.Add(new Vector2Int(x, z));
        return l.ToArray();
    }
    static Vector2Int[] Col(int x, int a, int b)
    {
        var l = new List<Vector2Int>(); int s = b >= a ? 1 : -1;
        for (int z = a; z != b + s; z += s) l.Add(new Vector2Int(x, z));
        return l.ToArray();
    }

    static Level[] BuildLevels()
    {
        var l1 = new Level(); l1.paths.Add(Row(2, 0, 4)); l1.starts.Add(2);
        var l2 = new Level(); l2.paths.Add(Row(2, 4, 0)); l2.starts.Add(0);
        l2.paths.Add(Col(3, 0, 4)); l2.starts.Add(3);
        var l3 = new Level(); l3.paths.Add(Row(1, 0, 4)); l3.starts.Add(0);
        l3.paths.Add(Row(3, 4, 0)); l3.starts.Add(0);
        l3.stones.Add(new Vector2Int(2, 2)); l3.stones.Add(new Vector2Int(0, 3));
        return new[] { l1, l2, l3 };
    }

    static readonly Vector2Int Start = new Vector2Int(0, 0);
    static readonly Vector2Int Hole = new Vector2Int(4, 4);

    Level[] levels;
    int levelIndex, tick;
    Vector2Int mouse;
    bool busy, finished;

    Renderer[,] cells = new Renderer[N, N];
    Material baseMat, moveMat, dangerMat;
    Transform mouseObj;
    List<Transform> catObjs = new List<Transform>();
    List<GameObject> levelObjs = new List<GameObject>();
    Vector3 mouseTarget;
    List<Vector3> catTargets = new List<Vector3>();
    float actorHeight = 0.01f; // высота центра фигурки над доской (у моделей - 0, их низ стоит на доске)

    Level L => levels[levelIndex];

    static Vector3 Pos(Vector2Int c, float h = 0f) =>
        new Vector3((c.x - 2) * Cell, Lift + h, (c.y - 2) * Cell);

    Vector2Int CatPos(int i, int t)
    {
        var p = L.paths[i]; int len = p.Length, per = 2 * (len - 1);
        int k = (L.starts[i] + t) % per;
        return k < len ? p[k] : p[per - k];
    }

    protected override void OnBegin()
    {
        levels = BuildLevels();
        baseMat = MakeMaterial(new Color(0.96f, 0.82f, 0.35f));
        moveMat = MakeMaterial(new Color(0.55f, 0.85f, 0.45f));
        dangerMat = MakeMaterial(new Color(0.9f, 0.4f, 0.35f));

        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(transform, false);
                q.transform.localPosition = Pos(new Vector2Int(x, z));
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = Vector3.one * (Cell * 0.94f);
                cells[x, z] = q.GetComponent<Renderer>();
            }

        LoadLevel(0);
    }

    GameObject Prim(PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
    {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(transform, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().material = MakeMaterial(color);
        levelObjs.Add(g);
        return g;
    }

    // Габариты видимых рендереров в локальных координатах holder (по углам, чтобы поворот не искажал размер).
    static Bounds LocalBounds(Transform holder, Renderer[] rs)
    {
        bool any = false;
        var result = new Bounds(Vector3.zero, Vector3.zero);
        foreach (var r in rs)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            var wb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = holder.InverseTransformPoint(corner);
                if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                else result.Encapsulate(p);
            }
        }
        return result;
    }

    // Модель ставится с её поворотом и вложенными объектами, как в префабе. Размер подгоняется автоматически:
    // самая длинная сторона на доске = targetWidth * scaleMul. Модель центрируется по клетке и стоит низом на доске.
    GameObject SpawnModel(GameObject prefab, float targetWidth, float scaleMul, Vector3 localPos)
    {
        var holder = new GameObject(prefab.name + "_Actor");
        holder.transform.SetParent(transform, false);
        holder.transform.localPosition = localPos;
        holder.transform.localScale = Vector3.one;

        var model = Instantiate(prefab, holder.transform, false);
        model.SetActive(true); // копия выключенного объекта сцены иначе осталась бы невидимой
        model.transform.localPosition = Vector3.zero;
        foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var rb in model.GetComponentsInChildren<Rigidbody>()) Destroy(rb);

        var rends = model.GetComponentsInChildren<Renderer>(true);
        var bnd = LocalBounds(holder.transform, rends);
        float width = Mathf.Max(bnd.size.x, bnd.size.z);
        float fit = 1f;
        if (rends.Length == 0 || width < 1e-5f || float.IsNaN(width) || float.IsInfinity(width))
            Debug.LogWarning("CheeseMiniGame: у модели '" + prefab.name + "' не удалось измерить размер (рендереров: " + rends.Length + "). Масштаб не менялся.");
        else
        {
            fit = targetWidth / width;
            model.transform.localPosition = new Vector3(-bnd.center.x, -bnd.min.y, -bnd.center.z);
        }
        holder.transform.localScale = Vector3.one * (fit * scaleMul);
        model.transform.localRotation = model.transform.localRotation * Quaternion.Euler(0f, ModelYaw, 0f);
        Debug.Log("CheeseMiniGame: модель '" + prefab.name + "': рендереров " + rends.Length + ", габарит " + bnd.size + ", масштаб " + (fit * scaleMul));

        levelObjs.Add(holder);
        return holder;
    }

    string Diag() =>
        "[модели: кошка " + (CatPrefab != null ? "задана" : "НЕТ") + ", мышь " + (MousePrefab != null ? "задана" : "НЕТ") + "]\n";

    void LoadLevel(int index)
    {
        levelIndex = index;
        foreach (var o in levelObjs) if (o != null) Destroy(o);
        levelObjs.Clear(); catObjs.Clear(); catTargets.Clear();
        tick = 0; mouse = Start; busy = false;
        actorHeight = (CatPrefab != null || MousePrefab != null) ? 0f : 0.01f;

        Prim(PrimitiveType.Cylinder, Pos(Hole, 0.001f), new Vector3(Cell * 0.7f, 0.001f, Cell * 0.7f), new Color(0.12f, 0.1f, 0.1f));
        foreach (var s in L.stones)
            Prim(PrimitiveType.Cube, Pos(s, 0.008f), new Vector3(Cell * 0.8f, 0.016f, Cell * 0.8f), new Color(0.45f, 0.33f, 0.25f));
        for (int i = 0; i < L.paths.Count; i++)
        {
            var p = CatPos(i, 0);
            GameObject c = CatPrefab != null
                ? SpawnModel(CatPrefab, CatWidth, CatScale, Pos(p, ActorH(true)))
                : Prim(PrimitiveType.Cube, Pos(p, 0.01f), new Vector3(Cell * 0.7f, 0.02f, Cell * 0.7f), new Color(0.85f, 0.15f, 0.15f));
            catObjs.Add(c.transform); catTargets.Add(c.transform.localPosition);
        }
        GameObject m = MousePrefab != null
            ? SpawnModel(MousePrefab, MouseWidth, MouseScale, Pos(mouse, ActorH(false)))
            : Prim(PrimitiveType.Sphere, Pos(mouse, 0.01f), Vector3.one * (Cell * 0.55f), new Color(0.55f, 0.55f, 0.6f));
        mouseObj = m.transform; mouseTarget = mouseObj.localPosition;

        Refresh();
        Status?.Invoke(Diag() + "Уровень " + (levelIndex + 1) + "/" + levels.Length + ": проведи мышку в нору (чёрный круг), не попадись кошкам. Красная клетка - туда придёт кошка, зелёная - можно идти. Тап по зелёной клетке - шаг, тап по мышке - ждать");
    }

    // 0 для моделей этого типа, 0.01 для простой фигуры
    float ActorH(bool cat) => (cat ? CatPrefab : MousePrefab) != null ? 0f : 0.01f;

    bool Free(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < N && c.y < N && !L.stones.Contains(c);

    // безопасен ли переход m -> n на этом тике
    bool Safe(Vector2Int m, Vector2Int n)
    {
        for (int i = 0; i < L.paths.Count; i++)
        {
            var a = CatPos(i, tick); var b = CatPos(i, tick + 1);
            if (n == b || (n == a && m == b)) return false;
        }
        return true;
    }

    void Refresh()
    {
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
                cells[x, z].sharedMaterial = baseMat;
        for (int i = 0; i < L.paths.Count; i++)
        {
            var d = CatPos(i, tick + 1);
            cells[d.x, d.y].sharedMaterial = dangerMat;
        }
        foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            var n = mouse + d;
            if (Free(n) && Safe(mouse, n) && cells[n.x, n.y].sharedMaterial != dangerMat)
                cells[n.x, n.y].sharedMaterial = moveMat;
        }
    }

    // плавно едем к цели и поворачиваемся мордой по ходу движения
    void MoveTowards(Transform t, Vector3 target, float k)
    {
        var delta = target - t.localPosition;
        delta.y = 0f;
        if (delta.sqrMagnitude > 1e-6f)
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(delta.normalized, Vector3.up), k);
        t.localPosition = Vector3.Lerp(t.localPosition, target, k);
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
        if (mouseObj != null) MoveTowards(mouseObj, mouseTarget, k);
        for (int i = 0; i < catObjs.Count; i++)
            MoveTowards(catObjs[i], catTargets[i], k);

        if (busy || finished || Cam == null) return;
        if (!TryGetTap(out var screen)) return;
        if (screen.y < Screen.height * 0.25f) return;

        var ray = Cam.ScreenPointToRay(screen);
        var plane = new Plane(transform.up, transform.position + transform.up * Lift);
        if (!plane.Raycast(ray, out float dist)) return;
        var local = transform.InverseTransformPoint(ray.GetPoint(dist));
        var cell = new Vector2Int(Mathf.RoundToInt(local.x / Cell) + 2, Mathf.RoundToInt(local.z / Cell) + 2);
        if (cell.x < 0 || cell.y < 0 || cell.x >= N || cell.y >= N) return;

        var delta = cell - mouse;
        if (delta == Vector2Int.zero || Mathf.Abs(delta.x) + Mathf.Abs(delta.y) == 1)
            if (delta == Vector2Int.zero || Free(cell)) StartCoroutine(Step(cell));
    }

    IEnumerator Step(Vector2Int target)
    {
        busy = true;
        bool ok = Safe(mouse, target);
        for (int i = 0; i < catObjs.Count; i++)
            catTargets[i] = Pos(CatPos(i, tick + 1), ActorH(true));
        mouseTarget = Pos(target, ActorH(false));
        yield return new WaitForSeconds(0.35f);

        if (!ok)
        {
            Status?.Invoke("Поймали! Уровень начнётся заново");
            yield return new WaitForSeconds(1.0f);
            LoadLevel(levelIndex);
            yield break;
        }

        mouse = target; tick++;
        if (mouse == Hole)
        {
            if (levelIndex + 1 < levels.Length)
            {
                Status?.Invoke("Мышка дома! Следующий уровень");
                yield return new WaitForSeconds(1.0f);
                LoadLevel(levelIndex + 1);
            }
            else
            {
                finished = true;
                Status?.Invoke("Победа! Все уровни пройдены");
            }
            yield break;
        }
        Refresh();
        busy = false;
    }
}

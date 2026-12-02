using System.Collections;
using UnityEngine;

/// <summary>
/// Марракеш: «Положи ковёр». Поле 7x7 лежит в плоскости картинки. В каждом раунде Ассам
/// стоит на случайной клетке. Нужно тапнуть две соседние клетки так, чтобы ковёр касался
/// клетки Ассама (по стороне, не по диагонали) и не накрывал её. 8 раундов.
/// </summary>
public class MarrakechMiniGame : MiniGameBase
{
    const int N = 7;
    const int Rounds = 8;
    const float Cell = 0.05f;
    const float BoardLift = 0.003f;

    static readonly Color CellA = new Color(0.93f, 0.80f, 0.55f);
    static readonly Color CellB = new Color(0.85f, 0.68f, 0.40f);
    static readonly Color Selected = new Color(0.40f, 0.75f, 0.95f);
    static readonly Color Rug = new Color(0.80f, 0.20f, 0.20f);

    MeshRenderer[,] cells = new MeshRenderer[N, N];
    Vector2Int assam;
    Transform assamTransform;
    Vector2Int? first;
    int round, mistakes;
    bool busy, finished;
    string message = "";
    float messageUntil;
    string lastStatus;

    protected override void OnBegin()
    {
        var board = new GameObject("Board").transform;
        board.SetParent(transform, false);
        board.localPosition = new Vector3(0f, BoardLift, 0f);

        for (int x = 0; x < N; x++)
        {
            for (int z = 0; z < N; z++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Cell_" + x + "_" + z;
                Destroy(q.GetComponent<Collider>()); // тапы считаются по плоскости, не физикой
                q.transform.SetParent(board, false);
                q.transform.localPosition = new Vector3((x - 3) * Cell, 0f, (z - 3) * Cell);
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // лицом вверх
                q.transform.localScale = Vector3.one * (Cell * 0.94f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = MakeMaterial(BaseColor(x, z));
                cells[x, z] = r;
            }
        }

        var a = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        a.name = "Assam";
        Destroy(a.GetComponent<Collider>()); // не мешает тапам по клеткам
        a.transform.SetParent(board, false);
        a.transform.localScale = new Vector3(Cell * 0.45f, Cell * 0.5f, Cell * 0.45f);
        a.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial(new Color(0.15f, 0.15f, 0.55f));
        assamTransform = a.transform;

        NextRound();
    }

    static Color BaseColor(int x, int z) => ((x + z) & 1) == 0 ? CellA : CellB;

    static bool Adjacent(Vector2Int p, Vector2Int q) => Mathf.Abs(p.x - q.x) + Mathf.Abs(p.y - q.y) == 1;

    void ResetColors()
    {
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
                SetColor(cells[x, z].sharedMaterial, BaseColor(x, z));
    }

    void NextRound()
    {
        round++;
        if (round > Rounds)
        {
            finished = true;
            Publish("Готово! Ошибок: " + mistakes + " из " + Rounds + " раундов");
            return;
        }
        ResetColors();
        first = null;
        busy = false;
        assam = new Vector2Int(Random.Range(0, N), Random.Range(0, N));
        assamTransform.localPosition = new Vector3((assam.x - 3) * Cell, Cell * 0.5f + 0.002f, (assam.y - 3) * Cell);
    }

    void Update()
    {
        if (finished) return;

        if (!busy && TryGetBoardTap(BoardLift, out var local))
        {
            int cx = Mathf.RoundToInt(local.x / Cell) + 3;
            int cz = Mathf.RoundToInt(local.z / Cell) + 3;
            if (cx >= 0 && cz >= 0 && cx < N && cz < N) OnCell(new Vector2Int(cx, cz));
        }

        string text = "Раунд " + round + "/" + Rounds + "    Ошибок: " + mistakes;
        text += Time.time < messageUntil ? "\n" + message : "\nПоложите ковёр (2 клетки) рядом с Ассамом";
        Publish(text);
    }

    void OnCell(Vector2Int c)
    {
        if (first == null)
        {
            first = c;
            SetColor(cells[c.x, c.y].sharedMaterial, Selected);
            return;
        }

        var f = first.Value;
        if (f == c)
        {
            first = null;
            SetColor(cells[c.x, c.y].sharedMaterial, BaseColor(c.x, c.y));
            return;
        }

        if (!Adjacent(f, c))
        {
            Reject("Ковёр - это две соседние клетки", false);
            return;
        }

        if (f == assam || c == assam)
        {
            Reject("Ковёр нельзя класть на клетку Ассама", true);
            return;
        }

        if (!Adjacent(f, assam) && !Adjacent(c, assam))
        {
            Reject("Ковёр должен касаться клетки Ассама по стороне, не по диагонали", true);
            return;
        }

        SetColor(cells[f.x, f.y].sharedMaterial, Rug);
        SetColor(cells[c.x, c.y].sharedMaterial, Rug);
        first = null;
        busy = true;
        message = "Верно!";
        messageUntil = Time.time + 0.8f;
        StartCoroutine(NextAfter(0.9f));
    }

    void Reject(string reason, bool countMistake)
    {
        if (countMistake) mistakes++;
        message = reason;
        messageUntil = Time.time + 2.5f;
        first = null;
        ResetColors();
    }

    IEnumerator NextAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        NextRound();
    }

    void Publish(string text)
    {
        if (text == lastStatus) return;
        lastStatus = text;
        Status?.Invoke(text);
    }
}

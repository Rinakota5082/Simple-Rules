using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// UNO: «Подбери карту». На столе лежит верхняя карта сброса и рука из 5 карт.
/// Нужно тапнуть карту того же цвета или с тем же значением (Wild подходит всегда).
/// За 45 секунд набрать как можно больше очков. Учит базовому правилу хода.
///
/// Карта - префаб из UnoModels (иначе цветной прямоугольник). Для префаба код:
///  - красит материалы, имя которых начинается с "001" (в цвет карты);
///  - цифры и "+2"/"Wild" печатает текстом над лицевой стороной;
///  - для "Skip" и "Rev" включает дочерние объекты, в имени которых есть skip / rev (иначе пишет текст);
///  - сам добавляет BoxCollider для тапа.
/// Карта в префабе должна лежать лицевой стороной вверх (по оси Y).
/// </summary>
public class UnoMiniGame : MiniGameBase
{
    public static GameObject CardPrefab;

    const float GameTime = 45f;
    const int HandSize = 5;
    const float CardW = 0.05f, CardH = 0.075f, Gap = 0.008f;

    static readonly Color[] Palette =
    {
        new Color(0.86f, 0.15f, 0.15f), // красный
        new Color(0.98f, 0.78f, 0.10f), // жёлтый
        new Color(0.20f, 0.60f, 0.25f), // зелёный
        new Color(0.15f, 0.35f, 0.80f), // синий
    };
    static readonly string[] Values = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "Skip", "Rev", "+2" };

    struct Card
    {
        public int color;      // -1 = Wild
        public string value;
        public bool IsWild => color < 0;
    }

    class CardView
    {
        public GameObject go;
        public List<Material> paint = new List<Material>();
        public TextMeshPro label;
        public GameObject skipIcon, revIcon;
    }

    class SlotTag : MonoBehaviour { public int slot; }

    Transform root;
    CardView topView;
    readonly CardView[] handViews = new CardView[HandSize];
    readonly Card[] hand = new Card[HandSize];
    Card top;

    float timeLeft = GameTime;
    int score;
    bool playing;
    string message = "";
    float messageUntil;
    string lastStatus;
    bool warnedPaint;

    protected override void OnBegin()
    {
        root = new GameObject("UnoRoot").transform;
        root.SetParent(transform, false);

        topView = MakeView(root, new Vector3(0f, 0f, 0.05f), 1.3f, -1);
        for (int i = 0; i < HandSize; i++)
        {
            float x = (i - (HandSize - 1) * 0.5f) * (CardW + Gap);
            handViews[i] = MakeView(root, new Vector3(x, 0f, -0.07f), 1f, i);
        }

        top = RandomCard(false);
        for (int i = 0; i < HandSize; i++) hand[i] = RandomCard(true);
        EnsurePlayable();
        Refresh();
        playing = true;
    }

    CardView MakeView(Transform parent, Vector3 localPos, float scale, int slot)
    {
        if (CardPrefab != null)
        {
            var v = MakeModelView(parent, localPos, scale, slot);
            if (v != null) return v;
        }
        return MakeQuadView(parent, localPos, scale, slot);
    }

    CardView MakeQuadView(Transform parent, Vector3 localPos, float scale, int slot)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = slot < 0 ? "TopCard" : "Card" + slot;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = localPos + Vector3.up * 0.002f;
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // лицом вверх, текст читается со стороны игрока
        quad.transform.localScale = new Vector3(CardW * scale, CardH * scale, 1f);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = MakeMaterial(Color.gray);
        if (slot >= 0) quad.AddComponent<SlotTag>().slot = slot;

        var label = MakeLabel(quad.transform, "", 5f, Color.white);
        // масштаб квада нестандартный (ширина != высота), компенсируем для подписи
        label.transform.localScale = new Vector3(1f / quad.transform.localScale.x * CardW * scale,
                                                 1f / quad.transform.localScale.y * CardW * scale, 1f);
        var view = new CardView { go = quad, label = label };
        view.paint.Add(r.sharedMaterial);
        return view;
    }

    static Bounds BoundsOf(Renderer[] rs)
    {
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    // Карта из префаба. Размер меряем у модели, не вложенной в якорь, чтобы поворот коробки не искажал габариты.
    CardView MakeModelView(Transform parent, Vector3 localPos, float scale, int slot)
    {
        var model = Instantiate(CardPrefab, Vector3.zero, Quaternion.identity);
        foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var rb in model.GetComponentsInChildren<Rigidbody>()) Destroy(rb);

        var rends = model.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0)
        {
            Destroy(model);
            return null;
        }

        var b = BoundsOf(rends);
        // длинной стороной вдоль Z, чтобы текст читался со стороны игрока
        if (b.size.x > b.size.z)
        {
            model.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            b = BoundsOf(rends);
        }
        model.transform.localScale *= CardH / Mathf.Max(b.size.z, 1e-5f);
        b = BoundsOf(rends);
        model.transform.position = new Vector3(-b.center.x, -b.min.y, -b.center.z); // центр по XZ, низ на доске
        float thickness = Mathf.Max(b.size.y, 0.004f);
        float width = b.size.x, length = b.size.z;

        var holder = new GameObject(slot < 0 ? "TopCard" : "Card" + slot);
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = localPos;
        holder.transform.localScale = Vector3.one * scale;
        model.transform.SetParent(holder.transform, false);

        var box = holder.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, thickness * 0.5f, 0f);
        box.size = new Vector3(width, thickness, length);
        if (slot >= 0) holder.AddComponent<SlotTag>().slot = slot;

        var view = new CardView { go = holder };

        // материалы цвета: имя начинается с "001" (экземпляры получают суффикс " (Instance)")
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.materials)
                if (m != null && m.name.StartsWith("001")) view.paint.Add(m);
        if (view.paint.Count == 0 && !warnedPaint)
        {
            warnedPaint = true;
            Debug.LogWarning("UnoMiniGame: в префабе карты нет материала с именем, начинающимся на 001 - цвет карт не меняется.");
        }

        // значки Skip / Rev по имени дочернего объекта
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t == model.transform) continue;
            string n = t.name.ToLowerInvariant();
            if (view.skipIcon == null && (n.Contains("skip") || n.Contains("пропуск"))) view.skipIcon = t.gameObject;
            else if (view.revIcon == null && (n.Contains("rev") || n.Contains("реверс") || n.Contains("разворот"))) view.revIcon = t.gameObject;
        }

        // цифры: текст над лицевой стороной, лежит лицом вверх
        var label = MakeLabel(holder.transform, "", 5f, Color.white);
        label.transform.localPosition = new Vector3(0f, thickness + 0.001f, 0f);
        label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        label.transform.localScale = Vector3.one * CardW;
        view.label = label;
        return view;
    }

    static Card RandomCard(bool allowWild)
    {
        if (allowWild && Random.value < 0.08f) return new Card { color = -1, value = "Wild" };
        return new Card { color = Random.Range(0, Palette.Length), value = Values[Random.Range(0, Values.Length)] };
    }

    static bool Playable(Card c, Card topCard) => c.IsWild || c.color == topCard.color || c.value == topCard.value;

    void EnsurePlayable()
    {
        foreach (var c in hand) if (Playable(c, top)) return;
        hand[Random.Range(0, HandSize)] = new Card { color = top.color, value = Values[Random.Range(0, Values.Length)] };
    }

    void Refresh()
    {
        Apply(topView, top);
        for (int i = 0; i < HandSize; i++) Apply(handViews[i], hand[i]);
    }

    void Apply(CardView v, Card c)
    {
        var col = c.IsWild ? new Color(0.12f, 0.12f, 0.12f) : Palette[c.color];
        foreach (var m in v.paint) SetColor(m, col);

        bool skip = c.value == "Skip" && v.skipIcon != null;
        bool rev = c.value == "Rev" && v.revIcon != null;
        if (v.skipIcon != null) v.skipIcon.SetActive(skip);
        if (v.revIcon != null) v.revIcon.SetActive(rev);

        v.label.text = (skip || rev) ? "" : c.value;
        v.label.color = (!c.IsWild && c.color == 1) ? Color.black : Color.white;
    }

    void Update()
    {
        if (!playing) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            playing = false;
            Publish("Время вышло! Очки: " + score);
            return;
        }

        if (TryGetTap(out var pos) && Physics.Raycast(Cam.ScreenPointToRay(pos), out var hit, 5f))
        {
            var tag = hit.collider.GetComponent<SlotTag>();
            if (tag != null) PlayCard(tag.slot);
        }

        string text = "Очки: " + score + "    Время: " + Mathf.CeilToInt(timeLeft);
        if (Time.time < messageUntil) text += "\n" + message;
        Publish(text);
    }

    void PlayCard(int slot)
    {
        var c = hand[slot];
        if (Playable(c, top))
        {
            score++;
            top = c.IsWild ? new Card { color = Random.Range(0, Palette.Length), value = "Wild" } : c;
            hand[slot] = RandomCard(true);
            EnsurePlayable();
            Refresh();
        }
        else
        {
            score = Mathf.Max(0, score - 1);
            message = "Не подходит: нужен тот же цвет или то же значение";
            messageUntil = Time.time + 1.5f;
        }
    }

    void Publish(string text)
    {
        if (text == lastStatus) return;
        lastStatus = text;
        Status?.Invoke(text);
    }
}

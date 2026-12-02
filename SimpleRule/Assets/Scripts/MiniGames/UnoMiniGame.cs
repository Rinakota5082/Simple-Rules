using TMPro;
using UnityEngine;

/// <summary>
/// UNO: «Подбери карту». На столе лежит верхняя карта сброса и рука из 5 карт.
/// Нужно тапнуть карту того же цвета или с тем же значением (Wild подходит всегда).
/// За 45 секунд набрать как можно больше очков. Учит базовому правилу хода.
/// </summary>
public class UnoMiniGame : MiniGameBase
{
    const float GameTime = 45f;
    const int HandSize = 5;
    const float CardW = 0.05f, CardH = 0.075f, Gap = 0.008f;
    const float HandZ = -0.07f;   // ряд карт руки по оси Z якоря
    const float CardLift = 0.002f;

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
        public MeshRenderer renderer;
        public TextMeshPro label;
    }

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

    protected override void OnBegin()
    {
        root = new GameObject("UnoRoot").transform;
        root.SetParent(transform, false);

        topView = MakeView(root, new Vector3(0f, 0f, 0.05f), 1.3f, -1);
        for (int i = 0; i < HandSize; i++)
        {
            handViews[i] = MakeView(root, new Vector3(HandX(i), 0f, HandZ), 1f, i);
        }

        top = RandomCard(false);
        for (int i = 0; i < HandSize; i++) hand[i] = RandomCard(true);
        EnsurePlayable();
        Refresh();
        playing = true;
    }

    CardView MakeView(Transform parent, Vector3 localPos, float scale, int slot)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = slot < 0 ? "TopCard" : "Card" + slot;
        Destroy(quad.GetComponent<Collider>()); // тапы считаются по плоскости, не физикой
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = localPos + Vector3.up * CardLift;
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // лицом вверх, текст читается со стороны игрока
        quad.transform.localScale = new Vector3(CardW * scale, CardH * scale, 1f);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = MakeMaterial(Color.gray);

        var label = MakeLabel(quad.transform, "", 5f, Color.white);
        // масштаб квада нестандартный (ширина != высота), компенсируем для подписи
        label.transform.localScale = new Vector3(1f / quad.transform.localScale.x * CardW * scale,
                                                 1f / quad.transform.localScale.y * CardW * scale, 1f);
        return new CardView { go = quad, renderer = r, label = label };
    }

    static float HandX(int slot) => (slot - (HandSize - 1) * 0.5f) * (CardW + Gap);

    // Какая карта руки под точкой касания (в локальных осях якоря), либо -1.
    static int SlotAt(Vector3 local)
    {
        if (Mathf.Abs(local.z - HandZ) > CardH * 0.5f) return -1;
        for (int i = 0; i < HandSize; i++)
            if (Mathf.Abs(local.x - HandX(i)) <= CardW * 0.5f) return i;
        return -1;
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
        SetColor(v.renderer.sharedMaterial, col);
        v.label.text = c.value;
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

        if (TryGetBoardTap(CardLift, out var local))
        {
            int slot = SlotAt(local);
            if (slot >= 0) PlayCard(slot);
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

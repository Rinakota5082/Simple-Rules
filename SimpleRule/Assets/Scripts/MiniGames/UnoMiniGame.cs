using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// UNO: «Подбери карту». На столе лежит верхняя карта сброса и рука из 5 карт.
/// Нужно тапнуть карту того же цвета или с тем же значением (Wild подходит всегда).
/// За 45 секунд набрать как можно больше очков. Учит базовому правилу хода.
///
/// Карты - плоские цветные прямоугольники с текстом. Поверх цветной карты (если задана) лежит картинка-основа BaseTexture:
/// она есть на всех картах постоянно, прозрачные места пропускают цвет карты. Для карт Skip и Rev вместо текста показывается картинка
/// из UnoModels (если задана), поверх карты.
/// </summary>
public class UnoMiniGame : MiniGameBase
{
    public static Texture2D SkipTexture;
    public static Texture2D ReverseTexture;
    public static Texture2D BaseTexture;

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
        public Material paint;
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

        // Слои над картой (высота): цвет 2 мм, основа 3.5 мм, значок 5 мм, текст 6 мм. sortingOrder держит порядок прозрачных.
        label.transform.localPosition = new Vector3(0f, 0f, -0.004f);
        label.sortingOrder = 2;

        var view = new CardView { go = quad, label = label, paint = r.sharedMaterial };
        // Картинки лежат отдельными объектами рядом с картой (не дочерними: у карты неравномерный масштаб исказил бы их)
        MakeBase(parent, BaseTexture, localPos + Vector3.up * 0.0035f, CardW * scale, CardH * scale);
        view.skipIcon = MakeIcon(parent, SkipTexture, localPos + Vector3.up * 0.005f, CardW * 0.7f * scale);
        view.revIcon = MakeIcon(parent, ReverseTexture, localPos + Vector3.up * 0.005f, CardW * 0.7f * scale);
        return view;
    }

    static GameObject MakeIcon(Transform parent, Texture2D tex, Vector3 localPos, float worldSize)
    {
        if (tex == null) return null;
        var go = new GameObject("Icon_" + tex.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // лежит плашмя, лицом вверх
        float ppu = Mathf.Max(tex.width, tex.height) / worldSize;   // большая сторона картинки = worldSize метров
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;
        go.SetActive(false);
        return go;
    }

    // Картинка-основа растягивается ровно на карту (ширина x высота), всегда видна.
    static void MakeBase(Transform parent, Texture2D tex, Vector3 localPos, float width, float height)
    {
        if (tex == null) return;
        var go = new GameObject("CardBase");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width); // ширина спрайта = 1 ед.
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 0;
        go.transform.localScale = new Vector3(width, height * tex.width / tex.height, 1f);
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
        SetColor(v.paint, c.IsWild ? new Color(0.12f, 0.12f, 0.12f) : Palette[c.color]);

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

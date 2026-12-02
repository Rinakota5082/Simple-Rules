using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple Rules > 4: создаёт панели UNO и Марракеша как копии панели сырного замка
/// (те же объекты, те же скрипты, та же раскладка), подставляя спрайты, тексты и картинки этой игры.
/// Панель замка не изменяется: она только копируется.
/// </summary>
public static class GamePanelBuilder
{
    const string UiDir = "Assets/assets/UI/";
    const string ProfilesDir = "Assets/GameProfiles";

    class Style
    {
        public int big, small, left, right;   // номера спрайтов в Assets/assets/UI
        public bool lightButtonText;
    }

    // Замок использует: 11 - широкие плашки/кнопки, 8 - малые плашки, 4 - стрелка (Left повёрнута на 180°).
    static readonly Style UnoStyle = new Style { big = 5, small = 9, left = 6, right = 7 };
    static readonly Style MarrakechStyle = new Style { big = 10, small = 12, left = 2, right = 1, lightButtonText = true };

    struct Step { public string label, text, image; }
    struct Pic { public string path, caption; }

    // ---------- контент ----------

    const string UnoDir = "Assets/assets/PicturesUNO/";
    const string MarDir = "Assets/assets/PicturesMarakech/";

    const string UnoRules =
        "Цель: первым избавиться от всех карт.\n\n" +
        "Раздача: каждому по 7 карт. Верхнюю карту колоды откройте - с неё начинается стопка сброса.\n\n" +
        "Ход: положите карту того же цвета, числа или символа, что сверху. Нет подходящей - возьмите 1 карту из колоды.\n\n" +
        "Особые карты: Пропуск - следующий пропускает ход. Разворот - меняет направление. +2 - следующий берёт 2 карты и пропускает ход. " +
        "Джокер - вы выбираете цвет. Джокер +4 - выбираете цвет, следующий берёт 4 карты и пропускает ход.\n\n" +
        "Осталась одна карта - скажите «УНО!». Не сказали и вас поймали - берёте 2 карты.";

    static readonly Step[] UnoSteps =
    {
        new Step { label = "Этап 1", image = UnoDir + "orig.png", text = "Подготовка. Перемешайте колоду и раздайте каждому по 7 карт. Остальные положите рубашкой вверх - это колода. Верхнюю карту колоды переверните рядом: с неё начинается стопка сброса." },
        new Step { label = "Этап 2", image = UnoDir + "orig.png", text = "Ваш ход. Положите на стопку сброса карту того же цвета, с тем же числом или символом. Нет подходящей - возьмите одну карту из колоды; если она подошла, её можно сыграть сразу." },
        new Step { label = "Этап 3", image = UnoDir + "origa.png", text = "Особые карты. Пропуск - следующий игрок пропускает ход. Разворот - ход идёт в обратную сторону. +2 - следующий берёт 2 карты и пропускает ход. Джокер меняет цвет по вашему выбору." },
        new Step { label = "Этап 4", image = UnoDir + "origa.png", text = "Джокер +4. Вы выбираете цвет, следующий игрок берёт 4 карты и пропускает ход. Класть эту карту можно, только если на руке нет карт текущего цвета." },
        new Step { label = "Этап 5", image = UnoDir + "i.png", text = "Скажи «УНО!». Когда в руке осталась одна карта, нужно сказать «УНО!». Если не успели и вас поймали - возьмите 2 карты. Кто первым сыграл все карты, тот выиграл раунд." },
    };

    static readonly Pic[] UnoGallery =
    {
        new Pic { path = UnoDir + "orig.png", caption = "Раздача и стопка сброса" },
        new Pic { path = UnoDir + "origa.png", caption = "Карты: джокер, +4, пропуск, разворот, +2" },
    };

    const string MarrakechRules =
        "Цель: набрать больше очков. Очко - каждый дирхам и каждая видимая клетка вашего ковра.\n\n" +
        "Ход:\n" +
        "1. Поверните Ассама на 90° влево или вправо (можно не поворачивать).\n" +
        "2. Бросьте кубик и передвиньте Ассама на выпавшее число клеток. У края поля он идёт по дуге в соседний ряд.\n" +
        "3. Встал на чужой ковёр - заплатите хозяину по дирхаму за каждую клетку связной области этого цвета.\n" +
        "4. Положите свой ковёр (2 клетки) вплотную к Ассаму, не по диагонали. Поверх чужих класть можно, полностью закрыть один ковёр - нельзя.\n\n" +
        "Игра кончается, когда выложен последний ковёр. При равенстве очков побеждает тот, у кого больше дирхамов.";

    static readonly Step[] MarrakechSteps =
    {
        new Step { label = "Этап 1", image = MarDir + "2i.png", text = "Подготовка. Положите поле 7×7 клеток. Ассама поставьте в центр поля. Каждый берёт ковры своего цвета и 30 дирхамов." },
        new Step { label = "Этап 2", image = MarDir + "2i.png", text = "Поворот. В начале хода можно повернуть Ассама на 90° влево или вправо. Развернуть его назад нельзя." },
        new Step { label = "Этап 3", image = MarDir + "marrakech-03-1980x1980.png", text = "Бросок. Бросьте кубик (на гранях 1, 2, 2, 3, 3, 4) и передвиньте Ассама вперёд на выпавшее число клеток. Дойдя до края поля, он идёт по дуге и продолжает путь в соседнем ряду." },
        new Step { label = "Этап 4", image = MarDir + "marrakech-03-1980x1980.png", text = "Плата. Если Ассам остановился на чужом ковре, заплатите его хозяину по одному дирхаму за каждую клетку связной области ковров этого цвета. На пустой клетке или на своём ковре платить не нужно." },
        new Step { label = "Этап 5", image = MarDir + "2i.png", text = "Свой ковёр. Положите ковёр (2 клетки) вплотную к Ассаму - стороной, не по диагонали. Поверх чужих ковров класть можно, но нельзя полностью закрыть один ковёр." },
        new Step { label = "Этап 6", image = MarDir + "origam.png", text = "Конец игры. Игра заканчивается, когда выложен последний ковёр. 1 дирхам = 1 очко, 1 видимая клетка вашего ковра = 1 очко. При ничьей побеждает тот, у кого больше дирхамов." },
    };

    static readonly Pic[] MarrakechGallery =
    {
        new Pic { path = MarDir + "2i.png", caption = "Поле и Ассам" },
        new Pic { path = MarDir + "marrakech-03-1980x1980.png", caption = "Коробка и компоненты" },
    };

    // ---------- вспомогательное ----------

    static void EnsureSprite(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.SaveAndReimport();
    }

    static Sprite LoadSprite(string path)
    {
        EnsureSprite(path);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError("Simple Rules: не найден спрайт " + path);
        return sprite;
    }

    static Transform FindInScene(string name, string parentName)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name && t.parent != null && t.parent.name == parentName) return t;
        return null;
    }

    static void DestroyChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
    }

    static GameObject Clone(GameObject source, Transform parent, string name)
    {
        var go = Object.Instantiate(source, parent, false);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go;
    }

    static void SetLabel(GameObject root, string text)
    {
        var tmp = root.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = text;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, float scale)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.localScale = Vector3.one * scale;
    }

    static TMP_Text DirectText(Transform root, System.Func<TMP_Text, bool> pick)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            var t = root.GetChild(i).GetComponent<TMP_Text>();
            if (t != null && pick(t)) return t;
        }
        return null;
    }

    static GameProfile LoadProfile(GameId id) => AssetDatabase.LoadAssetAtPath<GameProfile>(ProfilesDir + "/" + id + ".asset");

    // ---------- сборка ----------

    [MenuItem("Simple Rules/4. Create UNO and Marrakech panels")]
    public static void CreatePanels()
    {
        SimpleRulesSetup.SetupScene(); // профили, библиотека, AR Origin, AppFlow (повторный запуск безопасен)

        var castleT = FindInScene("ChesseCastle", "Canvas");
        if (castleT == null) { Debug.LogError("Simple Rules: в сцене не найден Canvas/ChesseCastle. Откройте сцену MainMenu."); return; }
        var castle = castleT.gameObject;
        var canvas = castleT.parent;

        foreach (var n in new[] { "UNO", "Marrakech", "UNO_MiniGameHud", "Marrakech_MiniGameHud", "ScanHint", "CastleChangeGame", "CheeseCastle_MiniGameHud" })
            DestroyChild(canvas, n);

        // Мини-игра замка: четвёртая кнопка в его панели (+ HUD снаружи). Делается до копирования,
        // поэтому копии UNO и Марракеша получают её уже готовой.
        EnsureMiniGameButton(castle.transform.Find("Buttons"));
        var castleHud = MakeHud(canvas, "CheeseCastle_MiniGameHud", castle.transform);

        var uno = BuildGame(castle, canvas, "UNO", "UNO", UnoStyle, UnoRules, UnoSteps, UnoGallery);
        var mar = BuildGame(castle, canvas, "Marrakech", "Марракеш", MarrakechStyle, MarrakechRules, MarrakechSteps, MarrakechGallery);

        // Подсказка сканирования и кнопка «Другая игра» для замка - снаружи его панели, сама панель не меняется.
        var hint = Clone(castle.transform.Find("Name1").gameObject, canvas, "ScanHint");
        var hintRt = (RectTransform)hint.transform;
        Place(hintRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 1f);
        hintRt.sizeDelta = new Vector2(900f, 300f);
        var hintText = hint.GetComponent<TMP_Text>();
        hintText.text = "Наведите камеру на игру";
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 36f;
        hintText.fontSizeMax = 90f;
        hintText.color = Color.white;

        var castleChange = Clone(castle.transform.Find("Buttons/Pictures").gameObject, canvas, "CastleChangeGame");
        Place((RectTransform)castleChange.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-350f, 880f), 0.4f);
        SetLabel(castleChange, "Другая игра");
        castleChange.SetActive(false);

        // AppFlow
        var flow = Object.FindFirstObjectByType<AppFlow>();
        var fso = new SerializedObject(flow);
        fso.FindProperty("scanHint").objectReferenceValue = hint;
        var games = fso.FindProperty("games");
        games.arraySize = 3;
        WriteEntry(games.GetArrayElementAtIndex(0), LoadProfile(GameId.Uno), uno);
        WriteEntry(games.GetArrayElementAtIndex(1), LoadProfile(GameId.Marrakech), mar);
        var castleEntry = games.GetArrayElementAtIndex(2);
        castleEntry.FindPropertyRelative("profile").objectReferenceValue = LoadProfile(GameId.CheeseCastle);
        castleEntry.FindPropertyRelative("panel").objectReferenceValue = castle;
        castleEntry.FindPropertyRelative("changeGameButton").objectReferenceValue = castleChange.GetComponent<Button>();
        castleEntry.FindPropertyRelative("hud").objectReferenceValue = castleHud.root;
        castleEntry.FindPropertyRelative("hudText").objectReferenceValue = castleHud.text;
        castleEntry.FindPropertyRelative("hudExit").objectReferenceValue = castleHud.exit;
        fso.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(flow);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Simple Rules: панели UNO и Марракеша созданы как копии панели замка, AppFlow настроен. Проверьте раскладку в Game View и сохраните сцену.");
    }


    // Четвёртая кнопка «Мини-игра» в блоке Buttons. Повторный вызов ничего не меняет.
    static void EnsureMiniGameButton(Transform buttons)
    {
        if (buttons.Find("MiniGame") != null) return;
        var quickB = (RectTransform)buttons.Find("Quick");
        var shortB = (RectTransform)buttons.Find("Short");
        var picB = (RectTransform)buttons.Find("Pictures");
        Vector2 delta = picB.anchoredPosition - shortB.anchoredPosition;

        var mini = Clone(picB.gameObject, buttons, "MiniGame");
        var miniRt = (RectTransform)mini.transform;
        miniRt.anchoredPosition = picB.anchoredPosition + delta;
        SetLabel(mini, "Мини-игра");
        mini.AddComponent<MiniGameButton>();
        foreach (var rt in new[] { quickB, shortB, picB })
        {
            Undo.RecordObject(rt, "Shift buttons");
            rt.anchoredPosition -= delta * 0.5f;
        }
        miniRt.anchoredPosition -= delta * 0.5f; // блок из четырёх кнопок остаётся по центру
    }

    struct Hud { public GameObject root; public TMP_Text text; public Button exit; }

    // HUD мини-игры в стиле игры: статус сверху и кнопка «Выйти» снизу. Элементы - копии элементов её панели.
    static Hud MakeHud(Transform canvas, string name, Transform styleRoot)
    {
        var hud = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(hud, "Create HUD");
        hud.transform.SetParent(canvas, false);
        var hrt = (RectTransform)hud.transform;
        hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
        hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

        var status = Clone(styleRoot.Find("Name1").gameObject, hud.transform, "Status");
        var srt = (RectTransform)status.transform;
        srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f); srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0f, -60f); srt.sizeDelta = new Vector2(-80f, 300f); srt.localScale = Vector3.one;
        var stext = status.GetComponent<TMP_Text>();
        stext.text = "";
        stext.alignment = TextAlignmentOptions.Center;
        stext.enableAutoSizing = true;
        stext.fontSizeMin = 28f;
        stext.fontSizeMax = 56f;
        stext.color = Color.white;

        var exit = Clone(styleRoot.Find("Buttons/Pictures").gameObject, hud.transform, "Exit");
        Place((RectTransform)exit.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), 0.7f);
        SetLabel(exit, "Выйти");
        hud.SetActive(false);
        return new Hud { root = hud, text = stext, exit = exit.GetComponent<Button>() };
    }

    struct Built { public GameObject panel, hud; public Button change, exit; public TMP_Text hudText; }

    static void WriteEntry(SerializedProperty e, GameProfile profile, Built b)
    {
        e.FindPropertyRelative("profile").objectReferenceValue = profile;
        e.FindPropertyRelative("panel").objectReferenceValue = b.panel;
        e.FindPropertyRelative("changeGameButton").objectReferenceValue = b.change;
        e.FindPropertyRelative("hud").objectReferenceValue = b.hud;
        e.FindPropertyRelative("hudText").objectReferenceValue = b.hudText;
        e.FindPropertyRelative("hudExit").objectReferenceValue = b.exit;
    }

    static Built BuildGame(GameObject castle, Transform canvas, string objName, string title, Style st,
                           string rules, Step[] steps, Pic[] gallery)
    {
        var clone = Clone(castle, canvas, objName);
        var root = clone.transform;

        // 1) стиль: те же роли спрайтов, что у замка, но спрайты этой игры
        foreach (var img in clone.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null) continue;
            string stem = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(img.sprite));
            bool isLeft = img.transform.parent != null && img.transform.parent.name == "Left";
            switch (stem)
            {
                case "11": img.sprite = LoadSprite(UiDir + st.big + ".png"); break;
                case "8": img.sprite = LoadSprite(UiDir + st.small + ".png"); break;
                case "4":
                    img.sprite = LoadSprite(UiDir + (isLeft ? st.left : st.right) + ".png");
                    if (isLeft) img.rectTransform.localRotation = Quaternion.identity; // у замка Left повёрнут на 180°, здесь свой спрайт
                    break;
            }
        }
        if (st.lightButtonText)
        {
            foreach (var t in clone.GetComponentsInChildren<TMP_Text>(true))
                if (t.GetComponentInParent<Button>(true) != null) t.color = new Color(1f, 0.94f, 0.78f);
        }

        // 2) название
        root.Find("Name1").GetComponent<TMP_Text>().text = title;

        // 3) четвёртая кнопка «Мини-игра» + «Другая игра»; кнопки на главном меню центрируем по высоте
        var buttons = root.Find("Buttons");
        EnsureMiniGameButton(buttons); // у клона замка уже может быть (см. CreatePanels), тогда ничего не делает
        var picB = (RectTransform)buttons.Find("Pictures");

        var change = Clone(picB.gameObject, buttons, "ChangeGame");
        Place((RectTransform)change.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-350f, 880f), 0.4f);
        SetLabel(change, "Другая игра");

        // 4) инструкция
        var shortPanel = root.Find("short");
        var body = DirectText(shortPanel, t => t.text == "New Text");
        var header = DirectText(shortPanel, t => t != body);
        if (body != null)
        {
            body.text = rules;
            body.enableAutoSizing = true;
            body.fontSizeMin = 22f;
            body.fontSizeMax = 36f;
        }
        if (header != null) header.text = "Инструкция";

        var backBtn = shortPanel.Find("Button").GetComponent<Button>();
        SetLabel(backBtn.gameObject, "Назад");
        var back = Undo.AddComponent<BackToMenu>(shortPanel.gameObject);
        var bso = new SerializedObject(back);
        bso.FindProperty("button").objectReferenceValue = backBtn;
        bso.FindProperty("panel").objectReferenceValue = shortPanel.gameObject;
        bso.FindProperty("buttons").objectReferenceValue = buttons.gameObject;
        bso.ApplyModifiedPropertiesWithoutUndo();

        // 5) быстрый старт: те же TutorialStep, что у замка
        var quick = root.Find("quick").GetComponent<Quick>();
        var qso = new SerializedObject(quick);
        var arr = qso.FindProperty("steps");
        arr.arraySize = steps.Length;
        for (int i = 0; i < steps.Length; i++)
        {
            var el = arr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("stageLabel").stringValue = steps[i].label;
            el.FindPropertyRelative("text").stringValue = steps[i].text;
            el.FindPropertyRelative("image").objectReferenceValue = LoadSprite(steps[i].image);
        }
        qso.ApplyModifiedPropertiesWithoutUndo();

        // 6) галерея: Gallery замка зашивает подписи в код, поэтому в копии она заменяется на GalleryGame
        var pic = root.Find("picture").gameObject;
        var oldG = pic.GetComponent<Gallery>();
        var gso0 = new SerializedObject(oldG);
        Object L(string n) => gso0.FindProperty(n).objectReferenceValue;
        var l = (Button)L("left"); var r = (Button)L("right"); var raw = (RawImage)L("gallery");
        var bk = (Button)L("back"); var tex = (TMP_Text)L("tex"); var pnl = (GameObject)L("panel"); var btns = (GameObject)L("buttons");
        Object.DestroyImmediate(oldG);
        var ng = Undo.AddComponent<GalleryGame>(pic);
        var gso = new SerializedObject(ng);
        gso.FindProperty("left").objectReferenceValue = l;
        gso.FindProperty("right").objectReferenceValue = r;
        gso.FindProperty("gallery").objectReferenceValue = raw;
        gso.FindProperty("back").objectReferenceValue = bk;
        gso.FindProperty("tex").objectReferenceValue = tex;
        gso.FindProperty("panel").objectReferenceValue = pnl;
        gso.FindProperty("buttons").objectReferenceValue = btns;
        var images = gso.FindProperty("images");
        var names = gso.FindProperty("names");
        images.arraySize = gallery.Length;
        names.arraySize = gallery.Length;
        for (int i = 0; i < gallery.Length; i++)
        {
            images.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(gallery[i].path);
            names.GetArrayElementAtIndex(i).stringValue = gallery[i].caption;
        }
        gso.ApplyModifiedPropertiesWithoutUndo();

        // 7) HUD мини-игры в стиле этой игры
        var hudParts = MakeHud(canvas, objName + "_MiniGameHud", root);

        // Панель включает AppFlow по распознаванию; в редакторе держим её выключенной, чтобы не перекрывала замок.
        clone.SetActive(false);

        return new Built
        {
            panel = clone, hud = hudParts.root,
            change = change.GetComponent<Button>(), exit = hudParts.exit, hudText = hudParts.text,
        };
    }
}

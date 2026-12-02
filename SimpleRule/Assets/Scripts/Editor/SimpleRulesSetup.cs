using System.IO;
using UnityEditor;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Меню Simple Rules: профили игр, библиотека референс-картинок, AR-часть сцены.
/// Пункты можно запускать повторно: после добавления новых фото достаточно пункта 2.
/// </summary>
public static class SimpleRulesSetup
{
    const string RecognitionRoot = "Assets/assets/Recognition";
    const string ProfilesDir = "Assets/GameProfiles";
    const string LibraryPath = ProfilesDir + "/GameImageLibrary.asset";
    const string RigPrefab = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Prefabs/XR Origin (AR Rig).prefab";

    // Фото, которые ARCore не может использовать (arcoreimg: score 0 / «Unable to score» / слишком мало
    // ключевых точек). Одна такая картинка ломает сборку всей базы и распознавание не работает совсем.
    // Формат: imageKey_имяФайла. Уберите из списка, если заменили фото на более контрастное.
    static readonly System.Collections.Generic.HashSet<string> Excluded = new System.Collections.Generic.HashSet<string>
    {
        "uno_21", "marrakech_2i", "marrakech_23", "cheese_2",
        // Не похожи на то, что видит камера: коллажи, логотип без коробки, рендер с прозрачным фоном,
        // фото комплектующих. Для распознавания нужна ровная фронтальная картинка самой коробки.
        "uno_i", "uno_orig", "uno_origa",
        "uno_20", // квадратная копия коробки (растянута), настоящая пропорция в uno_22
        "marrakech_25", "marrakech_marrakech-03-1980x1980", "marrakech_origam",
    };

    struct Def { public GameId id; public string name, key, folder; }

    static readonly Def[] Defs =
    {
        new Def { id = GameId.Uno,         name = "UNO",          key = "uno",       folder = "Assets/assets/PicturesUNO" },
        new Def { id = GameId.Marrakech,   name = "Марракеш",     key = "marrakech", folder = "Assets/assets/PicturesMarakech" },
        new Def { id = GameId.CheeseCastle,name = "Сырный замок", key = "cheese",    folder = RecognitionRoot + "/CheeseCastle" },
    };

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        Directory.CreateDirectory(path);
        AssetDatabase.Refresh();
    }

    [MenuItem("Simple Rules/1. Create folders and game profiles")]
    public static void CreateProfiles()
    {
        EnsureFolder(ProfilesDir);
        foreach (var d in Defs)
        {
            if (d.id == GameId.CheeseCastle) EnsureFolder(d.folder);
            string path = ProfilesDir + "/" + d.id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<GameProfile>(path);
            if (existing != null)
            {
                existing.recognitionFolder = d.folder;
                EditorUtility.SetDirty(existing);
                continue;
            }
            var p = ScriptableObject.CreateInstance<GameProfile>();
            p.id = d.id;
            p.displayName = d.name;
            p.imageKey = d.key;
            p.recognitionFolder = d.folder;
            AssetDatabase.CreateAsset(p, path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Simple Rules: профили созданы в " + ProfilesDir + ". Фото для распознавания берутся из папок игр (PicturesUNO, PicturesMarakech); для замка - " + RecognitionRoot + "/CheeseCastle. Затем запустите пункт 2.");
    }

    static GameProfile[] LoadProfiles()
    {
        var list = new System.Collections.Generic.List<GameProfile>();
        foreach (var d in Defs)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameProfile>(ProfilesDir + "/" + d.id + ".asset");
            if (p != null) list.Add(p);
        }
        return list.ToArray();
    }

    [MenuItem("Simple Rules/2. Rebuild image library")]
    public static XRReferenceImageLibrary BuildLibrary()
    {
        CreateProfiles();
        var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }
        while (lib.count > 0) lib.RemoveAt(lib.count - 1);

        int total = 0;
        foreach (var p in LoadProfiles())
        {
            if (!AssetDatabase.IsValidFolder(p.recognitionFolder)) continue;
            int perGame = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { p.recognitionFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;
                if (Excluded.Contains(p.imageKey + "_" + Path.GetFileNameWithoutExtension(path))) continue;

                int index = lib.count;
                lib.Add();
                lib.SetName(index, p.imageKey + "_" + Path.GetFileNameWithoutExtension(path));
                lib.SetTexture(index, tex, true);
                lib.SetSpecifySize(index, true);
                lib.SetSize(index, new Vector2(p.imageWidthMeters, p.imageWidthMeters * tex.height / tex.width));
                perGame++; total++;
            }
            if (perGame == 0) Debug.LogWarning("Simple Rules: для игры «" + p.displayName + "» нет фото в " + p.recognitionFolder + " - она не будет распознаваться.");
        }

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        Debug.Log("Simple Rules: в библиотеке " + total + " картинок.");
        return lib;
    }

    [MenuItem("Simple Rules/3. Add AR recognition to open scene")]
    public static void SetupScene()
    {
        var lib = BuildLibrary();
        var profiles = LoadProfiles();

        // 1) AR Session
        if (Object.FindFirstObjectByType<ARSession>() == null)
        {
            var s = new GameObject("AR Session");
            Undo.RegisterCreatedObjectUndo(s, "Add AR Session");
            s.AddComponent<ARSession>();
            s.AddComponent<ARInputManager>();
        }

        // 2) XR Origin + ARTrackedImageManager
        var manager = Object.FindFirstObjectByType<ARTrackedImageManager>();
        if (manager == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab);
            if (prefab == null)
            {
                Debug.LogError("Simple Rules: не найден префаб " + RigPrefab + ". Импортируйте сэмпл AR Starter Assets из Package Manager > XR Interaction Toolkit > Samples.");
                return;
            }
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(rig, "Add XR Origin");
            manager = Undo.AddComponent<ARTrackedImageManager>(rig);
        }
        manager.enabled = false;
        manager.referenceLibrary = lib;
        manager.requestedMaxNumberOfMovingImages = 1;
        manager.enabled = true;
        EditorUtility.SetDirty(manager);

        // 2b) Плоскости для установки мини-игр на стол (менеджер уже есть в префабе XR Origin)
        var planes = Object.FindFirstObjectByType<ARPlaneManager>();
        if (planes == null) planes = Undo.AddComponent<ARPlaneManager>(manager.gameObject);
        if (Object.FindFirstObjectByType<ARRaycastManager>() == null) Undo.AddComponent<ARRaycastManager>(manager.gameObject);
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        EditorUtility.SetDirty(planes);

        // 3) AppFlow + GameRecognizer
        var flow = Object.FindFirstObjectByType<AppFlow>();
        GameObject host;
        if (flow == null)
        {
            host = new GameObject("AppFlow");
            Undo.RegisterCreatedObjectUndo(host, "Add AppFlow");
            flow = host.AddComponent<AppFlow>();
        }
        else host = flow.gameObject;

        var recognizer = host.GetComponent<GameRecognizer>();
        if (recognizer == null) recognizer = host.AddComponent<GameRecognizer>();

        var rso = new SerializedObject(recognizer);
        rso.FindProperty("imageManager").objectReferenceValue = manager;
        rso.ApplyModifiedPropertiesWithoutUndo();

        var fso = new SerializedObject(flow);
        fso.FindProperty("recognizer").objectReferenceValue = recognizer;
        var games = fso.FindProperty("games");
        if (games.arraySize == 0)
        {
            games.arraySize = profiles.Length;
            for (int i = 0; i < profiles.Length; i++)
                games.GetArrayElementAtIndex(i).FindPropertyRelative("profile").objectReferenceValue = profiles[i];
        }
        fso.ApplyModifiedPropertiesWithoutUndo();

        EnsureShaderIncluded("Universal Render Pipeline/Unlit");
        EditorUtility.SetDirty(host);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Simple Rules: AR-распознавание добавлено. Осталось в объекте AppFlow назначить панели игр, подсказку и кнопки.");
    }

    // Мини-игры создают материалы через Shader.Find - шейдер должен попасть в билд.
    static void EnsureShaderIncluded(string shaderName)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null) return;
        var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(gs);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < arr.arraySize; i++)
            if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
        arr.InsertArrayElementAtIndex(arr.arraySize);
        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

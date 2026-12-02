using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Поток приложения: пустой экран с подсказкой -> узнали игру -> панель этой игры
/// (инструкция / быстрый старт / галерея / мини-игра).
/// У каждой игры свой набор UI в её стиле: панель, кнопка «Другая игра», HUD мини-игры.
/// </summary>
public class AppFlow : MonoBehaviour
{
    [Serializable]
    public class GameEntry
    {
        public GameProfile profile;
        [Tooltip("Корневой объект UI-панели этой игры")]
        public GameObject panel;
        [Tooltip("Кнопка «Другая игра» - возвращает на экран сканирования")]
        public Button changeGameButton;
        [Header("Мини-игра (необязательно)")]
        public GameObject hud;
        public TMP_Text hudText;
        public Button hudExit;
    }

    public static AppFlow Instance { get; private set; }

    /// <summary>true, пока показан экран сканирования (игра ещё не узнана).</summary>
    public bool IsScanning => active == null;

    [SerializeField] GameRecognizer recognizer;
    [SerializeField] GameEntry[] games;
    [Tooltip("Надпись «Наведите камеру на игру»")]
    [SerializeField] GameObject scanHint;

    GameEntry active;
    GameObject miniGameRoot;
    GameObject placerRoot;
    ARPlaneManager planeManager;
    ARRaycastManager raycastManager;

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (recognizer != null) recognizer.Recognized -= OnRecognized;
    }

    void Start()
    {
        var profiles = new GameProfile[games.Length];
        for (int i = 0; i < games.Length; i++)
        {
            profiles[i] = games[i].profile;
            if (games[i].changeGameButton != null) games[i].changeGameButton.onClick.AddListener(ChangeGame);
            if (games[i].hudExit != null) games[i].hudExit.onClick.AddListener(StopMiniGame);
        }
        recognizer.SetProfiles(profiles);
        recognizer.Recognized += OnRecognized;

        planeManager = FindFirstObjectByType<ARPlaneManager>();
        raycastManager = FindFirstObjectByType<ARRaycastManager>();
        SetPlaneDetection(false); // плоскости нужны только при установке мини-игры

        ShowScan();
    }

#if UNITY_EDITOR
    // В редакторе нет камеры AR: клавиши 1..3 имитируют распознавание игры по порядку в списке.
    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || active != null) return;
        if (kb.digit1Key.wasPressedThisFrame) DebugRecognize(0);
        if (kb.digit2Key.wasPressedThisFrame) DebugRecognize(1);
        if (kb.digit3Key.wasPressedThisFrame) DebugRecognize(2);
    }

    void DebugRecognize(int index)
    {
        if (index >= games.Length || games[index].profile == null) return;
        recognizer.ForceLock();
        OnRecognized(games[index].profile);
    }
#endif

    static void SetActiveIfFound(Transform parent, string childName, bool value)
    {
        var t = parent.Find(childName);
        if (t != null) t.gameObject.SetActive(value);
    }

    // Панель открывается всегда с главного меню. Имена дочерних объектов общие у всех игр
    // (Buttons / quick / short / picture), поэтому скрипты панели трогать не нужно.
    static void ResetPanel(GameObject panel)
    {
        if (panel == null) return;
        var t = panel.transform;
        SetActiveIfFound(t, "Buttons", true);
        SetActiveIfFound(t, "quick", false);
        SetActiveIfFound(t, "short", false);
        SetActiveIfFound(t, "picture", false);
    }

    static void SetEntryVisible(GameEntry e, bool visible)
    {
        if (e.panel != null) e.panel.SetActive(visible);
        if (e.changeGameButton != null) e.changeGameButton.gameObject.SetActive(visible);
    }

    void ShowScan()
    {
        StopMiniGame();
        active = null;
        foreach (var g in games)
        {
            SetEntryVisible(g, false);
            if (g.hud != null) g.hud.SetActive(false);
        }
        if (scanHint != null) scanHint.SetActive(true);
        recognizer.Unlock();
    }

    void OnRecognized(GameProfile profile)
    {
        foreach (var g in games)
        {
            if (g.profile != profile) continue;
            active = g;
            if (scanHint != null) scanHint.SetActive(false);
            ResetPanel(g.panel);
            SetEntryVisible(g, true);
            return;
        }
    }

    public void ChangeGame() => ShowScan();

    static Type MiniGameFor(GameId id)
    {
        switch (id)
        {
            case GameId.Uno: return typeof(UnoMiniGame);
            case GameId.Marrakech: return typeof(MarrakechMiniGame);
            case GameId.CheeseCastle: return typeof(CheeseMiniGame);
            default: return null;
        }
    }

    void SetPlaneDetection(bool on)
    {
        if (planeManager == null) return;
        if (on)
        {
            planeManager.enabled = true;
            planeManager.SetTrackablesActive(true);
        }
        else
        {
            planeManager.SetTrackablesActive(false);
            planeManager.enabled = false;
        }
    }

    public void StartMiniGame()
    {
        if (active == null || miniGameRoot != null || placerRoot != null) return;

        var type = MiniGameFor(active.profile.id);
        if (type == null) return;

        var cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam == null) return;

        SetEntryVisible(active, false);
        if (active.hud != null) active.hud.SetActive(true);

        if (!active.profile.placeInWorld)
        {
            // Игра лежит на самой коробке и следует за ней: ось Y картинки = нормаль крышки.
            var t = recognizer.ImageTransform;
            var startPose = recognizer.HasPose ? recognizer.LastPose
                : new Pose(cam.transform.position + cam.transform.forward * 0.4f, Quaternion.LookRotation(cam.transform.forward, Vector3.up));
            OnPlaced(type, cam, startPose, t);
            return;
        }

        // 1) ищем стол и ждём касания, 2) ставим игру в эту точку мира.
        // После установки игра от трекинга не зависит, а плоскости прячутся.
        SetPlaneDetection(true);
        placerRoot = new GameObject("SurfacePlacer");
        var placer = placerRoot.AddComponent<SurfacePlacer>();
        placer.Placed += pose => OnPlaced(type, cam, pose, null);
        placer.Begin(raycastManager, planeManager, cam, SetStatus, recognizer.HasPose ? recognizer.LastPose : (Pose?)null);
    }

    void OnPlaced(Type type, Camera cam, Pose pose, Transform follow)
    {
        if (placerRoot != null) Destroy(placerRoot);
        placerRoot = null;
        SetPlaneDetection(false);

        miniGameRoot = new GameObject("MiniGameAnchor");
        miniGameRoot.transform.SetPositionAndRotation(pose.position, pose.rotation);
        if (follow != null) miniGameRoot.AddComponent<ImageFollower>().target = follow;
        var game = (MiniGameBase)miniGameRoot.AddComponent(type);
        game.Begin(cam, SetStatus);
    }

    public void StopMiniGame()
    {
        if (placerRoot != null) Destroy(placerRoot);
        placerRoot = null;
        if (miniGameRoot != null) Destroy(miniGameRoot);
        miniGameRoot = null;
        SetPlaneDetection(false);
        if (active == null) return;
        if (active.hud != null) active.hud.SetActive(false);
        SetEntryVisible(active, true);
    }

    void SetStatus(string text)
    {
        if (active != null && active.hudText != null) active.hudText.text = text;
    }
}

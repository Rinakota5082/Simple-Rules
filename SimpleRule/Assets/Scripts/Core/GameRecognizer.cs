using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Узнаёт игру по референс-картинкам через ARTrackedImageManager.
/// Игра считается узнанной, если картинка непрерывно в состоянии Tracking
/// дольше confirmSeconds. После этого распознавание блокируется (Locked),
/// чтобы панель не пропадала, когда телефон отведён от коробки.
/// </summary>
public class GameRecognizer : MonoBehaviour
{
    [SerializeField] ARTrackedImageManager imageManager;
    [Tooltip("Сколько секунд картинка должна непрерывно отслеживаться, чтобы игра считалась узнанной. Меньше - быстрее, но выше риск ложного срабатывания.")]
    [SerializeField] float confirmSeconds = 0.15f;

    public event Action<GameProfile> Recognized;

    public bool Locked { get; private set; }
    public bool HasPose { get; private set; }
    public Pose LastPose { get; private set; }
    public Transform ImageTransform { get; private set; }

    GameProfile[] profiles = Array.Empty<GameProfile>();
    GameProfile pending;
    float pendingTime;

    void Start()
    {
        // Автофокус: без него крышка коробки вблизи размыта и картинка находится заметно дольше.
        var cameraManager = FindFirstObjectByType<ARCameraManager>();
        if (cameraManager != null) cameraManager.autoFocusRequested = true;
    }

    public void SetProfiles(GameProfile[] value)
    {
        profiles = value ?? Array.Empty<GameProfile>();
    }

    public void Unlock()
    {
        Locked = false;
        HasPose = false;
        ImageTransform = null;
        pending = null;
        pendingTime = 0f;
    }

    /// <summary>Для отладки в редакторе, где нет камеры AR.</summary>
    public void ForceLock() => Locked = true;

    GameProfile Find(string imageName)
    {
        foreach (var p in profiles)
            if (p != null && p.Matches(imageName)) return p;
        return null;
    }

    void Update()
    {
        if (Locked || imageManager == null || !imageManager.enabled) return;

        GameProfile found = null;
        Pose pose = default;
        Transform imgT = null;
        foreach (var image in imageManager.trackables)
        {
            if (image.trackingState != TrackingState.Tracking) continue;
            var profile = Find(image.referenceImage.name);
            if (profile == null) continue;
            found = profile;
            imgT = image.transform;
            pose = new Pose(image.transform.position, image.transform.rotation);
            break;
        }

        if (found == null)
        {
            pending = null;
            pendingTime = 0f;
            return;
        }

        if (found != pending)
        {
            pending = found;
            pendingTime = 0f;
        }

        LastPose = pose;
        ImageTransform = imgT;
        HasPose = true;
        pendingTime += Time.unscaledDeltaTime;

        if (pendingTime >= confirmSeconds)
        {
            Locked = true;
            pending = null;
            Recognized?.Invoke(found);
        }
    }
}

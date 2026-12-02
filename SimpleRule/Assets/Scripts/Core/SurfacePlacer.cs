using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Ищет горизонтальную поверхность (стол, пол) по центру экрана, показывает кольцо-прицел
/// и по касанию отдаёт позу для установки мини-игры. Поза: на поверхности, лицом к игроку.
/// В редакторе (нет AR) прицел ставится перед камерой, чтобы можно было проверить игру.
/// </summary>
public class SurfacePlacer : MonoBehaviour
{
    public event Action<Pose> Placed;

    ARRaycastManager raycastManager;
    ARPlaneManager planeManager;
    Camera cam;
    Action<string> status;
    GameObject reticle;
    bool hasPose;
    Pose pose;
    string lastStatus;
    Pose? fallback;
    float noPlaneTime;
    const float FallbackAfterSeconds = 6f;
    static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    /// <param name="fallbackPose">Куда ставить игру, если плоскость не нашлась (поза распознанной коробки). Может быть null.</param>
    public void Begin(ARRaycastManager raycast, ARPlaneManager planes, Camera camera, Action<string> statusCallback, Pose? fallbackPose = null)
    {
        fallback = fallbackPose;
        raycastManager = raycast;
        planeManager = planes;
        cam = camera;
        status = statusCallback;

        reticle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        reticle.name = "Reticle";
        Destroy(reticle.GetComponent<Collider>());
        reticle.transform.localScale = new Vector3(0.12f, 0.002f, 0.12f);
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var mat = new Material(shader);
        var color = new Color(0.2f, 0.9f, 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        reticle.GetComponent<MeshRenderer>().sharedMaterial = mat;
        reticle.SetActive(false);
    }

    void OnDestroy()
    {
        if (reticle != null) Destroy(reticle);
    }

    void Update()
    {
        if (cam == null) return;

        hasPose = false;
        if (raycastManager != null)
        {
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (raycastManager.Raycast(center, hits, TrackableType.PlaneWithinPolygon))
            {
                var hit = hits[0];
                var plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
                // Только горизонтальные плоскости, смотрящие вверх (стол, пол), не стены и потолок.
                if (plane == null || plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    pose = hit.pose;
                    hasPose = true;
                }
            }
        }

        // Запасной вариант для телефонов без гироскопа/с плохим ARCore: если стол не нашёлся, ставим на коробку.
        bool usingFallback = false;
        if (!hasPose) noPlaneTime += Time.unscaledDeltaTime; else noPlaneTime = 0f;
        if (!hasPose && fallback.HasValue && noPlaneTime > FallbackAfterSeconds)
        {
            pose = fallback.Value;
            hasPose = true;
            usingFallback = true;
        }

#if UNITY_EDITOR
        if (!hasPose)
        {
            pose = new Pose(cam.transform.position + cam.transform.forward * 0.6f + Vector3.down * 0.3f, Quaternion.identity);
            hasPose = true;
        }
#endif

        if (reticle != null)
        {
            reticle.SetActive(hasPose);
            if (hasPose) reticle.transform.SetPositionAndRotation(pose.position + Vector3.up * 0.002f, Quaternion.identity);
        }

        Publish(usingFallback
            ? "Стол не найден. Коснитесь экрана, чтобы поставить игру на коробку"
            : hasPose
                ? "Поверхность найдена. Коснитесь экрана, чтобы поставить игру"
                : "Медленно поводите телефоном над столом, пока не появится кольцо");

        var pointer = Pointer.current;
        if (hasPose && pointer != null && pointer.press.wasPressedThisFrame)
        {
            // Нижняя часть экрана занята кнопкой «Выйти»: касания там не считаем установкой.
            if (pointer.position.ReadValue().y < Screen.height * 0.25f) return;

            // Игра лицом к игроку: «вперёд» доски смотрит от камеры, «вверх» - вертикаль мира.
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            var placed = new Pose(pose.position, Quaternion.LookRotation(forward.normalized, Vector3.up));
            Placed?.Invoke(placed);
        }
    }

    void Publish(string text)
    {
        if (text == lastStatus) return;
        lastStatus = text;
        status?.Invoke(text);
    }
}

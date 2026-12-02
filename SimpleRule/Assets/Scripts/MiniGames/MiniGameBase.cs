using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Общая база мини-игр: камера, статус для HUD, ввод касанием, простые материалы и подписи.</summary>
public abstract class MiniGameBase : MonoBehaviour
{
    protected Camera Cam { get; private set; }
    protected Action<string> Status { get; private set; }

    public void Begin(Camera cam, Action<string> status)
    {
        Cam = cam;
        Status = status;
        OnBegin();
    }

    protected abstract void OnBegin();

    protected bool TryGetTap(out Vector2 position)
    {
        var pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
        {
            position = pointer.position.ReadValue();
            // Нижняя часть экрана занята кнопкой «Выйти»: касания там игре не нужны.
            if (position.y < Screen.height * 0.25f) return false;
            return true;
        }
        position = default;
        return false;
    }

    /// <summary>
    /// Тап по плоскости игры: точка касания в локальных осях якоря (X/Z - поле, Y - вверх).
    /// Работает без физики и коллайдеров, поэтому не зависит от AR-плоскостей и одинаково
    /// ведёт себя и на коробке, и на столе - так же, как в «Сырном замке».
    /// </summary>
    protected bool TryGetBoardTap(float lift, out Vector3 local)
    {
        local = default;
        if (Cam == null || !TryGetTap(out var screen)) return false;
        var ray = Cam.ScreenPointToRay(screen);
        var plane = new Plane(transform.up, transform.position + transform.up * lift);
        if (!plane.Raycast(ray, out float dist)) return false;
        local = transform.InverseTransformPoint(ray.GetPoint(dist));
        return true;
    }

    static Shader unlit;

    protected static Material MakeMaterial(Color color)
    {
        if (unlit == null)
        {
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
        }
        var m = new Material(unlit);
        SetColor(m, color);
        return m;
    }

    protected static void SetColor(Material m, Color color)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
    }

    protected static TextMeshPro MakeLabel(Transform parent, string text, float fontSize, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(3f, 3f);
        return tmp;
    }
}

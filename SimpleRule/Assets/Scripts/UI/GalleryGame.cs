using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Галерея для новых игр (UNO, Марракеш). Копия логики Gallery, но подписи этапов
/// лежат в инспекторе, а не зашиты в код. Скрипт Gallery сырного замка не затронут.
/// </summary>
public class GalleryGame : MonoBehaviour
{
    [SerializeField] Button left;
    [SerializeField] Button right;
    [SerializeField] RawImage gallery;
    [SerializeField] Button back;
    [SerializeField] TMP_Text tex;
    [SerializeField] GameObject panel;
    [SerializeField] GameObject buttons;
    [Header("Pictures")]
    public Sprite[] images;
    [SerializeField] string[] names;
    int index = 0;

    void Start()
    {
        left.onClick.AddListener(PressLeft);
        right.onClick.AddListener(PressRight);
        back.onClick.AddListener(PressBack);
        if (images != null && images.Length > 0) ShowImage(0);
    }

    void ShowImage(int num)
    {
        gallery.texture = images[num].texture;
        tex.text = (names != null && num < names.Length) ? names[num] : "";
    }

    void PressLeft()
    {
        if (images == null || images.Length == 0) return;
        index = index == 0 ? images.Length - 1 : index - 1;
        ShowImage(index);
    }

    void PressRight()
    {
        if (images == null || images.Length == 0) return;
        index = index == images.Length - 1 ? 0 : index + 1;
        ShowImage(index);
    }

    void PressBack()
    {
        panel.SetActive(false);
        buttons.SetActive(true);
    }
}

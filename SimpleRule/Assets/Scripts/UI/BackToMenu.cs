using UnityEngine;
using UnityEngine.UI;

/// <summary>Кнопка «Назад» на экране инструкции: возвращает на главное меню панели игры.</summary>
public class BackToMenu : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] GameObject panel;
    [SerializeField] GameObject buttons;

    void Start()
    {
        button.onClick.AddListener(() =>
        {
            panel.SetActive(false);
            buttons.SetActive(true);
        });
    }
}

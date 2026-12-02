using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кнопка «Инструкция» на стартовом экране и панель с описанием, как пользоваться приложением.
/// Кнопка видна только пока идёт сканирование (игра ещё не узнана); панель закрывается кнопкой «Назад»
/// и сама прячется, как только приложение узнало игру.
/// </summary>
public class AppHelp : MonoBehaviour
{
    [SerializeField] Button openButton;
    [SerializeField] GameObject panel;
    [SerializeField] Button closeButton;

    void Start()
    {
        panel.SetActive(false);
        openButton.onClick.AddListener(() => panel.SetActive(true));
        closeButton.onClick.AddListener(() => panel.SetActive(false));
    }

    void Update()
    {
        bool scanning = AppFlow.Instance == null || AppFlow.Instance.IsScanning;
        if (!scanning && panel.activeSelf) panel.SetActive(false);

        bool showButton = scanning && !panel.activeSelf;
        if (openButton.gameObject.activeSelf != showButton) openButton.gameObject.SetActive(showButton);
    }
}

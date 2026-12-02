using UnityEngine;
using UnityEngine.UI;

/// <summary>Повесьте на кнопку «Мини-игра» в панели новой игры. Скрипты замка не затрагивает.</summary>
[RequireComponent(typeof(Button))]
public class MiniGameButton : MonoBehaviour
{
    void Start()
    {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            if (AppFlow.Instance != null) AppFlow.Instance.StartMiniGame();
        });
    }
}

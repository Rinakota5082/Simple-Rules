using UnityEngine;

/// <summary>
/// Повесьте на объект AppFlow в сцене и перетащите сюда префаб карты UNO.
/// Если поле пустое, мини-игра рисует обычные цветные прямоугольники.
/// </summary>
public class UnoModels : MonoBehaviour
{
    public GameObject card;

    void Awake()
    {
        UnoMiniGame.CardPrefab = card;
    }
}

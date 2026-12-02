using UnityEngine;

public enum GameId { None, Uno, Marrakech, CheeseCastle }

/// <summary>
/// Паспорт игры для распознавания. Контент (инструкция, быстрый старт, галерея)
/// по-прежнему лежит в панели игры на сцене - здесь только то, что нужно, чтобы узнать игру.
/// </summary>
[CreateAssetMenu(menuName = "Simple Rules/Game Profile", fileName = "GameProfile")]
public class GameProfile : ScriptableObject
{
    public GameId id;
    public string displayName;

    [Tooltip("Префикс имён референс-картинок в библиотеке (латиница, без пробелов): uno, marrakech, cheese")]
    public string imageKey;

    [Tooltip("Папка с фото для распознавания (крышка коробки, поле). Читается инструментом Simple Rules > 2")]
    public string recognitionFolder;

    [Tooltip("Реальная ширина напечатанной картинки в метрах. Нужна ARKit (iOS), на ARCore помогает точности.")]
    public float imageWidthMeters = 0.2f;

    [Tooltip("Включено - игра ставится в точку мира: игрок наводит кольцо на стол и касается экрана, игра остаётся на месте. Выключено (по умолчанию) - игра лежит на распознанной коробке и следует за ней.")]
    public bool placeInWorld = false;

    public bool Matches(string referenceImageName)
    {
        if (string.IsNullOrEmpty(imageKey) || string.IsNullOrEmpty(referenceImageName)) return false;
        return referenceImageName == imageKey || referenceImageName.StartsWith(imageKey + "_");
    }
}

using UnityEngine;

/// <summary>
/// Повесьте на объект AppFlow. Необязательные картинки для мини-игры UNO (PNG с прозрачным фоном):
/// baseImage - основа, лежит на всех картах постоянно; прозрачные места пропускают цвет карты;
/// skipImage / reverseImage - значки для карт Skip и Reverse.
/// Если поле пустое, соответствующей картинки нет (для Skip/Rev пишется текст).
/// </summary>
public class UnoModels : MonoBehaviour
{
    public Texture2D baseImage;
    public Texture2D skipImage;
    public Texture2D reverseImage;

    void Awake()
    {
        UnoMiniGame.BaseTexture = baseImage;
        UnoMiniGame.SkipTexture = skipImage;
        UnoMiniGame.ReverseTexture = reverseImage;
    }
}

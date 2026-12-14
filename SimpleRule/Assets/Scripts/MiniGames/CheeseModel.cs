using UnityEngine;

/// <summary>
/// Повесьте на объект AppFlow и перетащите сюда префабы кошки и мышки (лучше именно префабы из папки Project,
/// а не объекты из сцены). Модель ставится как есть: поворот и масштаб из префаба сохраняются.
/// Если поле пустое, мини-игра рисует кубы и шар, как раньше.
/// catScale / mouseScale: множитель размера. 1 = размер префаба; подберите, чтобы фигурка влезала в клетку
/// (клетка доски = 0.035 м).
/// </summary>
public class CheeseModels : MonoBehaviour
{
    public GameObject cat;
    public GameObject mouse;
    public float catScale = 1f;
    public float mouseScale = 1f;

    void Awake()
    {
        CheeseMiniGame.CatPrefab = cat;
        CheeseMiniGame.MousePrefab = mouse;
        CheeseMiniGame.CatScale = catScale > 0f ? catScale : 1f;
        CheeseMiniGame.MouseScale = mouseScale > 0f ? mouseScale : 1f;
    }
}

using UnityEngine;

/// <summary>
/// Повесьте на объект AppFlow в сцене и перетащите сюда модели (префаб или .fbx).
/// Если поле пустое, мини-игра замка рисует кубы и шар, как раньше.
/// </summary>
public class CheeseModel : MonoBehaviour
{
    public GameObject cat;
    public GameObject mouse;

    void Awake()
    {
        CheeseMiniGame.CatPrefab = cat;
        CheeseMiniGame.MousePrefab = mouse;
    }
}

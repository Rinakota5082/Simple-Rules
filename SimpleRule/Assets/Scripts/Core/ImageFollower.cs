using UnityEngine;

/// <summary>Плавно держит объект на позе отслеживаемой картинки (при потере трекинга остаётся на месте).</summary>
public class ImageFollower : MonoBehaviour
{
    public Transform target;
    public float smoothing = 12f;

    void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy) return;
        float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target.position, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, target.rotation, k);
    }
}

using UnityEngine;

public class SwingSway : MonoBehaviour
{
    [SerializeField, Range(0f, 15f)] float degrees = 4f;
    [SerializeField, Min(0.5f)] float period = 4f;

    void Update()
    {
        float angle = degrees * Mathf.Sin(Time.time * 2f * Mathf.PI / period);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}

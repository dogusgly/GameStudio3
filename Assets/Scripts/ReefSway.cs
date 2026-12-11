using UnityEngine;

// Gentle current-driven sway for reef plants: a slow rocking of a few degrees.
public class ReefSway : MonoBehaviour
{
    public float amplitude = 3f;   // Degrees each way
    public float speed = 0.9f;
    private float baseAngle;
    private float phase;

    void Start()
    {
        baseAngle = transform.localEulerAngles.z;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle + Mathf.Sin(Time.time * speed + phase) * amplitude);
    }
}

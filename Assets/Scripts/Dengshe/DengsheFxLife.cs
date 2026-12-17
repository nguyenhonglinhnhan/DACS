using UnityEngine;

public class DengsheFxLife : MonoBehaviour
{
    Vector3 velocity;
    public void Setup(float seconds, Vector3 v)
    {
        velocity = v;
        if (seconds > 0f) Destroy(gameObject, seconds);
    }
    void Update() { transform.position += velocity * Time.deltaTime; }
}

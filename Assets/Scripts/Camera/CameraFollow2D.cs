using UnityEngine;

/// <summary>
/// Smoothly follows the player along the horizontal linear map within camera bounds.
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.18f;
    [SerializeField] private float minCamX = 6.5f;
    [SerializeField] private float maxCamX = 43.5f;
    [SerializeField] private bool followY = true;
    [SerializeField] private float yOffset = 1.2f;
    [SerializeField] private float fixedY = 0.0f;

    private float velocityX;
    private float velocityY;

    private void LateUpdate()
    {
        if (target == null) return;

        float desiredX = target.position.x;
        float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref velocityX, smoothTime);
        float targetY = followY ? (target.position.y + yOffset) : fixedY;
        float newY = Mathf.SmoothDamp(transform.position.y, targetY, ref velocityY, smoothTime);
        transform.position = new Vector3(newX, newY, transform.position.z);
    }
}

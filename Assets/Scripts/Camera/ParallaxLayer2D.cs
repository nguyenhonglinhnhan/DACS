using UnityEngine;

/// <summary>
/// Applies subtle horizontal parallax scrolling relative to the main camera.
/// </summary>
public class ParallaxLayer2D : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] [Range(0f, 1f)] private float parallaxFactor = 0.25f;

    private float startCamX;
    private float startPosX;

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        if (cameraTransform != null)
        {
            startCamX = cameraTransform.position.x;
        }
        startPosX = transform.position.x;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;
        float deltaX = cameraTransform.position.x - startCamX;
        Vector3 pos = transform.position;
        pos.x = startPosX + deltaX * parallaxFactor;
        transform.position = pos;
    }
}

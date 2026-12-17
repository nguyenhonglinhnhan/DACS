using UnityEngine;

/// <summary>Tự dọn VFX một lần sau khi clip hiệu ứng phát xong.</summary>
public sealed class KunPengVFXAutoDestroy : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float lifetime = 2f;

    public void SetLifetime(float seconds) => lifetime = Mathf.Max(0.1f, seconds);

    private void Start() => Destroy(gameObject, lifetime);
}

using UnityEngine;

/// <summary>
/// Vẽ dải lửa nhiều lớp bằng LineRenderer, kéo dài từ miệng Dengshe tới mục tiêu.
/// Hiệu ứng chỉ là hình ảnh; AnimationHit trong DengsheAI xử lý sát thương.
/// </summary>
public sealed class DengsheFireBreathVFX : MonoBehaviour
{
    private const int Segments = 14;
    private const float Duration = 0.38f;
    private static Material sharedMaterial;

    private readonly LineRenderer[] layers = new LineRenderer[3];
    private readonly Color[] baseColors = new Color[3];
    private Vector2 start;
    private Vector2 axis;
    private Vector2 normal;
    private float length;
    private float age;

    /// <summary>Tạo luồng lửa hướng vào Player, giới hạn chiều dài theo tầm Skill.</summary>
    public static void Play(Vector2 origin, Vector2 target, float maxRange, int sortingLayerId, int sortingOrder)
    {
        Vector2 direction = target - origin;
        if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;

        GameObject effect = new GameObject("Dengshe Fire Breath");
        DengsheFireBreathVFX vfx = effect.AddComponent<DengsheFireBreathVFX>();
        vfx.Initialize(origin, direction.normalized, Mathf.Min(direction.magnitude, maxRange), sortingLayerId, sortingOrder);
        Destroy(effect, Duration + 0.05f);
    }

    private void Initialize(Vector2 origin, Vector2 direction, float distance, int sortingLayerId, int sortingOrder)
    {
        start = origin;
        axis = direction;
        normal = new Vector2(-direction.y, direction.x);
        length = distance;

        // Ba lớp màu tạo lõi sáng và viền nóng thay vì một vạch màu phẳng.
        Color[] colors =
        {
            new Color(1f, 0.16f, 0.025f, 0.72f),
            new Color(1f, 0.48f, 0.04f, 0.9f),
            new Color(1f, 0.92f, 0.42f, 1f)
        };
        float[] widths = { 0.62f, 0.38f, 0.16f };
        for (int i = 0; i < layers.Length; i++)
        {
            baseColors[i] = colors[i];
            GameObject layer = new GameObject("Flame Layer " + i);
            layer.transform.SetParent(transform, false);
            LineRenderer line = layer.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Segments + 1;
            line.material = GetMaterial();
            line.startColor = colors[i];
            line.endColor = new Color(colors[i].r, colors[i].g, colors[i].b, 0.05f);
            line.widthMultiplier = widths[i];
            line.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.25f), new Keyframe(0.14f, 0.9f),
                new Keyframe(0.72f, 1f), new Keyframe(1f, 0.08f));
            line.numCapVertices = 4;
            line.sortingLayerID = sortingLayerId;
            line.sortingOrder = sortingOrder + i + 1;
            layers[i] = line;
        }
        Draw(0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float life = Mathf.Clamp01(age / Duration);
        Draw(life);
        if (age >= Duration) Destroy(gameObject);
    }

    // Bẻ cong và rung luồng lửa theo thời gian để nó trông như đang phun ra.
    private void Draw(float life)
    {
        float fade = 1f - life;
        for (int layerIndex = 0; layerIndex < layers.Length; layerIndex++)
        {
            LineRenderer line = layers[layerIndex];
            if (!line) continue;
            for (int pointIndex = 0; pointIndex <= Segments; pointIndex++)
            {
                float t = pointIndex / (float)Segments;
                float envelope = Mathf.Sin(t * Mathf.PI);
                float wave = Mathf.Sin(t * 18f - age * 24f + layerIndex * 1.7f)
                    * (0.1f + layerIndex * 0.035f) * envelope;
                Vector2 point = start + axis * (length * t) + normal * wave;
                line.SetPosition(pointIndex, new Vector3(point.x, point.y, -0.1f));
            }
            Color startColor = baseColors[layerIndex];
            Color endColor = baseColors[layerIndex];
            startColor.a *= fade;
            endColor.a *= 0.05f * fade;
            line.startColor = startColor;
            line.endColor = endColor;
        }
    }

    private static Material GetMaterial()
    {
        if (sharedMaterial) return sharedMaterial;
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader) sharedMaterial = new Material(shader);
        return sharedMaterial;
    }
}

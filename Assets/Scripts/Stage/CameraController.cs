using UnityEngine;

/// <summary>
/// Camera ortografica 2D.
///  - Modo Follow: segue o jogador suavemente, limitada aos limites do fundo
///    (o jogador "percorre" a imagem).
///  - Modo Fixed: enquadra um retangulo no modo "cover" (arena do chefe e
///    cenas): a visao fica sempre dentro do retangulo, entao uma imagem que o
///    ocupa cobre a tela toda, sem bordas pretas, em qualquer proporcao de tela.
///  Tambem faz tremor de tela (screen shake).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public float followSharpness = 6f;
    public float zoomSharpness = 3f;
    public float lookAhead = 1.6f;

    Camera cam;
    Transform target;
    Rect bounds;
    bool follow;
    Vector2 fixedCenter;
    Rect fixedRect;
    float targetSize = 5f;
    Vector3 basePos;
    float shakeTime, shakeAmp;
    float lookAheadX;

    public Camera Cam => cam;
    public float Aspect => cam.aspect;

    void Awake()
    {
        cam = GetComponent<Camera>();
        basePos = transform.position;
    }

    public void Follow(Transform t, Rect worldBounds, float orthoSize, bool snap)
    {
        target = t;
        bounds = worldBounds;
        follow = true;
        targetSize = orthoSize;
        if (snap)
        {
            cam.orthographicSize = orthoSize;
            basePos = ClampToBounds(DesiredFollowPos(), orthoSize);
            ApplyPosition();
        }
    }

    /// <summary>
    /// Enquadra o retangulo preenchendo a tela (modo "cover"): corta um pouco
    /// do lado que sobrar em vez de mostrar bordas.
    /// </summary>
    public void ShowRect(Rect r, bool snap)
    {
        follow = false;
        fixedRect = r;
        fixedCenter = r.center;
        targetSize = CoverSize(r);
        if (snap)
        {
            cam.orthographicSize = targetSize;
            basePos = new Vector3(fixedCenter.x, fixedCenter.y, -10f);
            ApplyPosition();
        }
    }

    float CoverSize(Rect r)
    {
        return Mathf.Min(r.height / 2f, r.width / (2f * cam.aspect));
    }

    /// <summary>Area do retangulo que fica visivel quando enquadrado por ShowRect.</summary>
    public Rect CoverView(Rect r)
    {
        float h = CoverSize(r);
        float w = h * cam.aspect;
        return new Rect(r.center.x - w, r.center.y - h, w * 2f, h * 2f);
    }

    public void Shake(float duration, float amplitude)
    {
        shakeTime = Mathf.Max(shakeTime, duration);
        shakeAmp = Mathf.Max(shakeAmp, amplitude);
    }

    Vector3 DesiredFollowPos()
    {
        if (target == null) return basePos;
        var pc = target.GetComponent<PlayerController>();
        float ahead = pc != null ? pc.Facing * lookAhead : 0f;
        lookAheadX = Mathf.Lerp(lookAheadX, ahead, 1f - Mathf.Exp(-2f * Time.deltaTime));
        return new Vector3(target.position.x + lookAheadX, target.position.y + 1.5f, -10f);
    }

    Vector3 ClampToBounds(Vector3 p, float size)
    {
        float halfH = size;
        float halfW = size * cam.aspect;
        if (bounds.width <= halfW * 2f) p.x = bounds.center.x;
        else p.x = Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW);
        if (bounds.height <= halfH * 2f) p.y = bounds.center.y;
        else p.y = Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH);
        p.z = -10f;
        return p;
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale == 0f) dt = 0f;

        if (!follow) targetSize = CoverSize(fixedRect); // a janela pode mudar de tamanho
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, 1f - Mathf.Exp(-zoomSharpness * dt));

        Vector3 desired = follow
            ? ClampToBounds(DesiredFollowPos(), cam.orthographicSize)
            : new Vector3(fixedCenter.x, fixedCenter.y, -10f);
        basePos = Vector3.Lerp(basePos, desired, 1f - Mathf.Exp(-(follow ? followSharpness : zoomSharpness) * dt));
        ApplyPosition();
    }

    void ApplyPosition()
    {
        Vector3 offset = Vector3.zero;
        if (shakeTime > 0f && Time.timeScale > 0f)
        {
            shakeTime -= Time.deltaTime;
            offset = (Vector3)(Random.insideUnitCircle * shakeAmp);
            if (shakeTime <= 0f) shakeAmp = 0f;
        }
        transform.position = basePos + offset;
    }

    /// <summary>Retangulo do mundo visivel pela camera neste momento.</summary>
    public Rect ViewRect()
    {
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        return new Rect(transform.position.x - w, transform.position.y - h, w * 2, h * 2);
    }
}

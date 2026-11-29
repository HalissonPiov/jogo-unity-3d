using UnityEngine;

/// <summary>
/// Fundo (foto) que sempre cobre a tela inteira, sem bordas pretas e sem
/// distorcer a imagem: a escala e uniforme e escolhida pelo modo "cover"
/// (o maior entre altura/largura da visao), com uma folga opcional (overscan).
///
/// Os arquivos de fundo sao mais largos que 16:9 (a foto inteira no centro e
/// laterais desfocadas geradas pelo tools/generate_assets.py), entao em telas
/// 16:9 a foto aparece inteira na altura e a largura extra permite o efeito
/// de paralaxe: conforme a camera percorre a area da fase (travel), a imagem
/// desliza bem mais devagar que o cenario, de uma ponta a outra do arquivo.
///
/// Roda depois da camera (DefaultExecutionOrder) para nao "tremer".
/// </summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxBackground : MonoBehaviour
{
    public Rect travel;
    public float overscan = 1.25f;

    SpriteRenderer sr;

    public static ParallaxBackground Create(string name, Transform parent, Rect travel, float overscan, int order)
    {
        var sr = Art.MakeSprite("Fundo_" + name, Art.Background(name), parent, Vector3.zero, order);
        var p = sr.gameObject.AddComponent<ParallaxBackground>();
        p.travel = travel;
        p.overscan = Mathf.Max(1f, overscan);
        p.Fit();
        return p;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        Fit();
    }

    public void Fit()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        var cam = Camera.main;
        if (cam == null || sr.sprite == null) return;

        // tamanho da imagem com escala 1 (independe do PPU de importacao)
        Vector2 native = sr.sprite.bounds.size;
        float viewH = cam.orthographicSize * 2f;
        float viewW = viewH * cam.aspect;
        float s = Mathf.Max(viewH / native.y, viewW / native.x) * overscan;
        float bw = native.x * s;
        float bh = native.y * s;

        Vector3 c = cam.transform.position;
        float px = Progress(c.x, travel.xMin + viewW / 2f, travel.xMax - viewW / 2f);
        float py = Progress(c.y, travel.yMin + viewH / 2f, travel.yMax - viewH / 2f);

        transform.localScale = new Vector3(s, s, 1f);
        transform.position = new Vector3(c.x + (0.5f - px) * (bw - viewW),
                                         c.y + (0.5f - py) * (bh - viewH), 0f);
    }

    static float Progress(float v, float a, float b)
    {
        return b - a < 0.01f ? 0.5f : Mathf.Clamp01((v - a) / (b - a));
    }
}

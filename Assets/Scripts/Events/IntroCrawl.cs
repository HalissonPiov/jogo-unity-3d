using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Abertura no estilo dos letreiros de cinema espacial:
///  1. frase de abertura em azul sobre o preto;
///  2. o logotipo surge grande e se afasta encolhendo;
///  3. o texto amarelo sobe em perspectiva, inclinado, sumindo ao longe,
///     sobre um campo de estrelas.
/// Segurar ESPACO (ou seta para baixo) acelera o texto; ENTER ou ESC pulam.
///
/// O letreiro e um Canvas em World Space inclinado 62 graus, visto por uma
/// camera em PERSPECTIVA criada so para a abertura (o jogo usa uma camera
/// ortografica) - por isso o texto encolhe com a distancia.
/// </summary>
public class IntroCrawl : MonoBehaviour
{
    public static IntroCrawl Current { get; private set; }

    const float Origin = 5000f;     // longe do cenario do jogo
    const float TiltDegrees = 62f;
    const float CrawlSpeed = 1.15f; // unidades por segundo
    const float FastFactor = 5f;

    const string Opening = "Há muito tempo, num campus\nnem tão distante assim....";

    const string Story =
        "EPISÓDIO IV\n" +
        "UMA NOVA MATRÍCULA\n\n" +
        "É um período sombrio no ICEA. Os componentes curriculares ganharam vida e vagam pelos blocos E, D e H em busca de estudantes desavisados.\n\n" +
        "Você é um estudante de Computação - Hálisson ou Luana - com uma única missão: chegar à FORMATURA antes que os 15 minutos do semestre acabem.\n\n" +
        "No caminho, AEDs, Cálculo, FTC, Eletromagnetismo e outras matérias tentarão reprová-lo. Chefes temidos guardam cada etapa, e o terrível TCC aguarda na cantina, diante de uma banca implacável, pronto para a batalha final.\n\n" +
        "Armado apenas com livros, gatinhos leais, sucos da máquina e a bênção da professora Adilg, você parte rumo ao auditório, onde o diploma o espera....";

    System.Action onDone;
    bool skip;
    float speed = 1f;
    Camera cam;
    Transform root;
    Canvas overlay;
    Image black;

    public static IntroCrawl Play(System.Action done)
    {
        if (Current != null) Destroy(Current.gameObject);
        var go = new GameObject("Abertura");
        var ic = go.AddComponent<IntroCrawl>();
        ic.onDone = done;
        Current = ic;
        return ic;
    }

    public void Skip() { skip = true; }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (root != null) Destroy(root.gameObject);
    }

    void Update()
    {
        if (GameInput.Down(KeyCode.Escape) || GameInput.ConfirmDown) skip = true;
        bool fast = GameInput.Held(KeyCode.Space) || GameInput.Held(KeyCode.DownArrow) || GameInput.Held(KeyCode.S);
        speed = Mathf.Lerp(speed, fast ? FastFactor : 1f, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
    }

    IEnumerator Start()
    {
        Build();
        yield return OpeningLine();
        if (!skip) yield return LogoFly();
        if (!skip) yield return Crawl();
        yield return FadeBlack(1f, skip ? 0.35f : 1.2f);
        var done = onDone;
        Destroy(gameObject);
        done?.Invoke();
    }

    // ------------------------------------------------------------------

    void Build()
    {
        root = new GameObject("AberturaCena").transform;

        var camGo = new GameObject("CameraAbertura");
        camGo.transform.SetParent(root, false);
        camGo.transform.position = new Vector3(Origin, 0f, -10f);
        cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.depth = 50;   // desenha por cima da camera do jogo

        // estrelas ao fundo
        var stars = Art.MakeSprite("Estrelas", Art.Get("Soft/stars"), root, new Vector3(Origin, 0f, 220f), 0);
        if (stars.sprite != null)
        {
            float viewH = 2f * 230f * Mathf.Tan(30f * Mathf.Deg2Rad);
            float k = viewH / stars.sprite.bounds.size.y * 1.25f;
            stars.transform.localScale = new Vector3(k, k, 1f);
        }

        // camada de interface da abertura (acima do resto da interface)
        var ov = new GameObject("AberturaUI");
        ov.transform.SetParent(root, false);
        overlay = ov.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 300;
        var scaler = ov.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // escurece o alto da tela: o texto some ao longe
        var fadeTop = UIManager.MakeImage(ov.transform, Art.Get("Soft/haze"), Color.black, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        var ft = fadeTop.rectTransform;
        ft.anchorMin = new Vector2(0f, 0.55f);
        ft.anchorMax = new Vector2(1f, 1f);
        ft.offsetMin = ft.offsetMax = Vector2.zero;
        ft.localScale = new Vector3(1f, -1f, 1f);   // opaco em cima

        var hint = UIManager.MakeText(ov.transform, "segure ESPAÇO para acelerar   ·   ENTER ou ESC para pular", 22,
                                      new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1400f, 30f));
        hint.GetComponent<Outline>().enabled = false;

        black = UIManager.MakePanel(ov.transform, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        black.raycastTarget = false;
        black.color = new Color(0, 0, 0, 0);
    }

    IEnumerator OpeningLine()
    {
        var t = UIManager.MakeText(overlay.transform, Opening, 46, new Color(0.35f, 0.72f, 1f, 0f), TextAnchor.MiddleLeft,
                                   new Vector2(0.5f, 0.5f), new Vector2(-420f, 40f), new Vector2(900f, 140f));
        t.fontStyle = FontStyle.Normal;
        t.GetComponent<Outline>().enabled = false;
        t.GetComponent<Shadow>().enabled = false;
        t.rectTransform.pivot = new Vector2(0f, 0.5f);
        float time = 0f;
        const float total = 5.5f;
        while (time < total && !skip)
        {
            time += Time.unscaledDeltaTime * speed;
            float a = Mathf.Min(Mathf.Clamp01(time / 1.2f), Mathf.Clamp01((total - time) / 1.2f));
            t.color = new Color(0.35f, 0.72f, 1f, a);
            yield return null;
        }
        Destroy(t.gameObject);
        if (!skip) yield return Wait(0.6f);
    }

    IEnumerator LogoFly()
    {
        GameManager.I?.Audio.Play("victory", 0.9f, 0f);
        var logo = UIManager.MakeImage(overlay.transform, Art.Get("UI/logo"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 960f));
        logo.preserveAspect = true;
        logo.transform.SetSiblingIndex(1);
        float time = 0f;
        const float total = 7f;
        while (time < total && !skip)
        {
            time += Time.unscaledDeltaTime * speed;
            float k = time / total;
            // encolhe como se fosse para longe (escala ~ 1/distancia)
            float s = 1f / (1f + k * 9f);
            logo.transform.localScale = new Vector3(s, s, 1f);
            logo.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) * 3f));
            yield return null;
        }
        Destroy(logo.gameObject);
    }

    IEnumerator Crawl()
    {
        var cgo = new GameObject("Letreiro", typeof(RectTransform));
        cgo.transform.SetParent(root, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;
        var rt = (RectTransform)cgo.transform;
        rt.sizeDelta = new Vector2(1150f, 4200f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.localScale = Vector3.one * 0.01f;
        rt.rotation = Quaternion.Euler(TiltDegrees, 0f, 0f);
        Vector3 start = new Vector3(Origin, -7.2f, 0f);
        rt.position = start;

        var tgo = new GameObject("Texto", typeof(RectTransform));
        tgo.transform.SetParent(cgo.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        var text = tgo.AddComponent<Text>();
        text.font = UIManager.UIFont;
        text.text = Story;
        text.fontSize = 66;
        text.fontStyle = FontStyle.Normal;
        text.lineSpacing = 1.12f;
        text.alignment = TextAnchor.UpperCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = new Color(1f, 0.84f, 0.22f);

        // distancia percorrida ate o fim do texto sumir no alto
        float travel = 0f;
        const float end = 78f;
        while (travel < end && !skip)
        {
            travel += CrawlSpeed * speed * Time.unscaledDeltaTime;
            rt.position = start + rt.up * travel;
            yield return null;
        }
    }

    IEnumerator FadeBlack(float target, float duration)
    {
        float a0 = black.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            black.color = new Color(0, 0, 0, Mathf.Lerp(a0, target, t / duration));
            yield return null;
        }
        black.color = new Color(0, 0, 0, target);
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skip)
        {
            t += Time.unscaledDeltaTime * speed;
            yield return null;
        }
    }
}

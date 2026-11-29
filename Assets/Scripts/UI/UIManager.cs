using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interface completa criada por codigo (Canvas + UI.Text/Image/Button):
/// menu inicial (capa desfocada, escolha de personagem, "como jogar"), HUD,
/// barra do chefe, banners, avisos de interacao, pausa e Game Over (com o
/// jogo desfocado ao fundo), vitoria e o "fade" entre fases.
///
/// Estilo: paineis de "vidro" escuro com cantos arredondados (9-slice),
/// moldura fina, brilho no topo e sombra; botoes com animacao ao passar o
/// mouse e a tecla de atalho em destaque. As cores seguem o roxo/dourado do jogo.
/// </summary>
public class UIManager : MonoBehaviour
{
    static Font font;

    public static Font UIFont
    {
        get
        {
            if (font != null) return font;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; }
            }
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return font;
        }
    }

    public static readonly Color PanelColor = new Color(0.07f, 0.05f, 0.15f, 0.84f);
    public static readonly Color BorderColor = new Color(0.95f, 0.85f, 0.55f, 1f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    static readonly Color FrameDim = new Color(1f, 1f, 1f, 0.14f);
    static readonly Color FrameGold = new Color(1f, 0.82f, 0.35f, 0.9f);
    static readonly Color ButtonColor = new Color(0.2f, 0.15f, 0.36f, 0.92f);
    static readonly Color PrimaryColor = new Color(0.98f, 0.76f, 0.24f, 1f);
    static readonly Color PrimaryText = new Color(0.13f, 0.08f, 0.2f, 1f);
#if UNITY_WEBGL
    const string PauseKey = "P";   // no navegador o ESC sai da tela cheia
#else
    const string PauseKey = "ESC";
#endif

    public Transform CanvasRoot { get; private set; }
    public bool HelpOpen => helpPanel != null && helpPanel.activeSelf;
    public bool VictoryShown { get; private set; }

    GameObject menuPanel, hudPanel, pausePanel, gameOverPanel, victoryPanel, bossPanel, helpPanel;
    Image fader;
    RawImage blurLayer, menuBackdrop;
    RenderTexture blurRT;
    Text timerText, stageText, pointsText, killsText, specialText, buffText, adilgText, promptText, goalText;
    Text bannerTitle, bannerSub, gameOverMsg, gameOverStats, victoryStats, bossName, cowardHint, cowardTag;
    Image bannerBg, catIcon, faceImage;
    RectTransform bossFill;
    readonly List<Image> hearts = new List<Image>();
    readonly Image[] menuCards = new Image[2];
    readonly GameObject[] cardBadges = new GameObject[2];
    Coroutine bannerRoutine;
    object promptOwner;
    bool killsVisible = true;

    void Awake()
    {
        BuildCanvas();
        EnsureEventSystem();
        BuildHUD();
        BuildMenu();
        BuildPause();
        BuildGameOver();
        BuildVictory();
        BuildHelp();
        BuildBanner();
        BuildFader();
        HideAll();
    }

    void OnDestroy()
    {
        if (blurRT != null) blurRT.Release();
    }

    // ------------------------------------------------------------------
    // Construcao
    // ------------------------------------------------------------------

    void BuildCanvas()
    {
        var go = new GameObject("Canvas");
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        CanvasRoot = go.transform;

        // vinheta suave nas bordas da tela (atras de toda a interface)
        var vimg = Stretch(new GameObject("Vinheta", typeof(RectTransform)), CanvasRoot).AddComponent<Image>();
        vimg.sprite = Art.Get("Soft/vignette");
        vimg.color = new Color(1f, 1f, 1f, 0.6f);
        vimg.raycastTarget = false;

        // jogo desfocado (pausa / game over)
        blurLayer = Stretch(new GameObject("JogoDesfocado", typeof(RectTransform)), CanvasRoot).AddComponent<RawImage>();
        blurLayer.raycastTarget = true;
        blurLayer.gameObject.SetActive(false);
    }

    void EnsureEventSystem()
    {
        // um EventSystem que pertence a um GameManager antigo (sendo destruido no reinicio) nao conta
        var cur = EventSystem.current;
        if (cur != null && (cur.GetComponentInParent<GameManager>() == null || cur.GetComponentInParent<GameManager>() == GameManager.I)) return;
        var go = new GameObject("EventSystem");
        go.transform.SetParent(transform, false);
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    void BuildHUD()
    {
        hudPanel = MakeContainer("HUD", CanvasRoot);

        var left = MakePanel(hudPanel.transform, PanelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -300), new Vector2(470, -20));
        AddBorder(left.gameObject);
        pointsText = MakeText(left.transform, "PONTOS: 0", 30, Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -82), new Vector2(420, 40));
        killsText = MakeText(left.transform, "MATÉRIAS: 0/15", 30, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -124), new Vector2(420, 40));
        catIcon = MakeImage(left.transform, Art.Get("UI/cat_icon"), Color.white, new Vector2(0, 1), new Vector2(40, -190), new Vector2(40, 35));
        specialText = MakeText(left.transform, "GATINHOS 0/10", 28, new Color(1f, 0.75f, 0.4f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(70, -170), new Vector2(380, 40));
        buffText = MakeText(left.transform, "", 28, new Color(1f, 0.95f, 0.5f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -220), new Vector2(430, 40));
        adilgText = MakeText(left.transform, "", 22, new Color(0.8f, 0.8f, 0.95f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -252), new Vector2(430, 30));

        timerText = MakeText(hudPanel.transform, "15:00", 72, Color.white, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(400, 90));
        stageText = MakeText(hudPanel.transform, "", 30, Gold, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(900, 40));
        cowardTag = MakeText(hudPanel.transform, "", 24, new Color(1f, 0.8f, 0.2f), TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -138), new Vector2(600, 32));
        cowardTag.gameObject.SetActive(false);

        var faceFrame = MakePanel(hudPanel.transform, PanelColor, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-140, -140), new Vector2(-20, -20));
        AddBorder(faceFrame.gameObject);
        faceImage = MakeImage(faceFrame.transform, null, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));

        promptText = MakeText(hudPanel.transform, "", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1200, 50));
        goalText = MakeText(hudPanel.transform, "CHEFE  →", 44, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(400, 60));
        goalText.gameObject.SetActive(false);

        // barra do chefe
        bossPanel = MakeContainer("BossBar", hudPanel.transform);
        var bg = MakePanel(bossPanel.transform, PanelColor, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-460, 40), new Vector2(460, 92));
        AddBorder(bg.gameObject);
        var fillBg = MakePanel(bg.transform, new Color(0.25f, 0.05f, 0.08f), Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10));
        Round(fillBg, 2.4f);
        var fill = MakePanel(fillBg.transform, new Color(0.92f, 0.18f, 0.24f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Round(fill, 2.4f);
        bossFill = fill.rectTransform;
        bossName = MakeText(bossPanel.transform, "", 34, Color.white, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(900, 44));
        bossPanel.SetActive(false);
    }

    void BuildMenu()
    {
        menuPanel = MakeContainer("Menu", CanvasRoot);

        // capa desfocada cobrindo a tela (sem distorcer), com leve zoom lento
        var bgGo = new GameObject("Capa", typeof(RectTransform));
        bgGo.transform.SetParent(menuPanel.transform, false);
        var bgRt = (RectTransform)bgGo.transform;
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
        menuBackdrop = bgGo.AddComponent<RawImage>();
        var capa = Art.Background("capa_blur");
        if (capa != null) menuBackdrop.texture = capa.texture;
        menuBackdrop.raycastTarget = false;
        var fit = bgGo.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = capa != null ? capa.rect.width / capa.rect.height : 16f / 9f;
        bgGo.AddComponent<UIKenBurns>();

        var shade = MakePanel(menuPanel.transform, new Color(0.04f, 0.02f, 0.1f, 0.42f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shade.raycastTarget = false;
        var bottomFade = MakeImage(menuPanel.transform, Art.Get("Soft/haze"), new Color(0.03f, 0.02f, 0.08f, 0.85f), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
        var bfr = bottomFade.rectTransform;
        bfr.anchorMin = new Vector2(0, 0);
        bfr.anchorMax = new Vector2(1, 0.55f);
        bfr.offsetMin = bfr.offsetMax = Vector2.zero;   // a textura ja e opaca embaixo

        var logo = MakeImage(menuPanel.transform, Art.Get("UI/logo"), Color.white, new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(560, 312));
        logo.preserveAspect = true;
        logo.gameObject.AddComponent<UIFloat>();
        MakeText(menuPanel.transform, "Uma jornada acadêmica até a formatura", 28, new Color(0.88f, 0.88f, 1f), TextAnchor.MiddleCenter,
                 new Vector2(0.5f, 1), new Vector2(0, -372), new Vector2(1200, 40));

        MakeText(menuPanel.transform, "ESCOLHA SEU PERSONAGEM   ·   1 / 2", 26, Gold, TextAnchor.MiddleCenter,
                 new Vector2(0.5f, 0.5f), new Vector2(0, 98), new Vector2(1000, 36));

        string[] ids = { "jogador1", "jogador2" };
        string[] names = { "HÁLISSON", "LUANA" };
        for (int i = 0; i < 2; i++)
        {
            string id = ids[i];
            float x = i == 0 ? -165f : 165f;
            var card = MakePanel(menuPanel.transform, PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            card.rectTransform.sizeDelta = new Vector2(280, 300);
            card.rectTransform.anchoredPosition = new Vector2(x, -95);
            AddBorder(card.gameObject);
            var halo = MakeImage(card.transform, Art.Get("Soft/glow"), new Color(1f, 0.8f, 0.4f, 0.0f), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(280, 280));
            halo.name = "Halo";
            var face = MakeImage(card.transform, Art.Get("UI/face_" + id), Color.white, new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(190, 190));
            face.raycastTarget = false;
            MakeText(card.transform, names[i], 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(260, 40));
            MakeText(card.transform, "JOGADOR " + (i + 1), 20, new Color(0.78f, 0.76f, 0.92f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(260, 28));
            var badge = MakePanel(card.transform, PrimaryColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            badge.rectTransform.sizeDelta = new Vector2(150, 30);
            badge.rectTransform.anchoredPosition = new Vector2(0, 2);
            Round(badge, 3f);
            var bt = MakeText(badge.transform, "SELECIONADO", 18, PrimaryText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 30));
            bt.GetComponent<Outline>().enabled = false;
            cardBadges[i] = badge.gameObject;
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => GameManager.I.SelectCharacter(id));
            card.gameObject.AddComponent<UIButtonFx>();
            menuCards[i] = card;
        }

        MakeButton(menuPanel.transform, "JOGAR", new Vector2(0.5f, 0.5f), new Vector2(0, -298), new Vector2(440, 78),
                   () => { GameManager.I.Audio.Play("select"); GameManager.I.StartGame(); }, "ENTER", true);
#if UNITY_WEBGL
        // no navegador nao da para fechar a pagina pelo jogo: sem o botao SAIR
        MakeButton(menuPanel.transform, "COMO JOGAR", new Vector2(0.5f, 0.5f), new Vector2(-150, -392), new Vector2(270, 58),
                   () => ShowHelp(true), "H");
        MakeButton(menuPanel.transform, "HISTÓRIA", new Vector2(0.5f, 0.5f), new Vector2(150, -392), new Vector2(270, 58),
                   () => GameManager.I.PlayIntro(), "T");
#else
        MakeButton(menuPanel.transform, "COMO JOGAR", new Vector2(0.5f, 0.5f), new Vector2(-300, -392), new Vector2(270, 58),
                   () => ShowHelp(true), "H");
        MakeButton(menuPanel.transform, "HISTÓRIA", new Vector2(0.5f, 0.5f), new Vector2(0, -392), new Vector2(270, 58),
                   () => GameManager.I.PlayIntro(), "T");
        MakeButton(menuPanel.transform, "SAIR", new Vector2(0.5f, 0.5f), new Vector2(300, -392), new Vector2(270, 58),
                   () => Application.Quit(), "Q");
#endif

        MakeText(menuPanel.transform, "Hálisson Piovezana e Luana Ferreira  ·  Computação Gráfica", 18, new Color(0.75f, 0.74f, 0.88f, 0.85f),
                 TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(1200, 26));
    }

    void BuildHelp()
    {
        helpPanel = MakeContainer("ComoJogar", CanvasRoot);
        var dim = MakePanel(helpPanel.transform, new Color(0.02f, 0.01f, 0.05f, 0.6f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.raycastTarget = true;
        var box = MakePanel(helpPanel.transform, PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-620, -330), new Vector2(620, 330));
        AddBorder(box.gameObject, true);
        MakeText(box.transform, "COMO JOGAR", 52, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(800, 64));

        string[,] keys =
        {
            { "A / D  ← →", "mover" },
            { "ESPAÇO / W", "pular  (2x no ar: pulo duplo)" },
            { "S / ↓", "agachar (desvia de tiros)" },
            { "J", "ataque corpo a corpo" },
            { "K", "atirar livros" },
            { "L", "especial: gatinhos" },
            { "E", "máquina de suco" },
            { PauseKey == "P" ? "P" : "ESC / P", "pausar" },
        };
        for (int i = 0; i < keys.GetLength(0); i++)
        {
            float y = -138 - i * 52;
            KeyChip(box.transform, keys[i, 0], new Vector2(0, 1), new Vector2(160, y), 220);
            MakeText(box.transform, keys[i, 1], 26, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(290, y), new Vector2(380, 36))
                .rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        var sep = MakePanel(box.transform, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(66, 120), new Vector2(68, -120));
        sep.raycastTarget = false;

        string goal =
            "OBJETIVO\n\n" +
            "Vença as matérias (inimigos de papel)\n" +
            "e os chefes de cada fase, até o TCC,\n" +
            "antes que os 15 minutos acabem.\n\n" +
            "Junte 10 pontos \"+1 PT\" para liberar\n" +
            "os gatinhos. Encontre a Adilg para\n" +
            "ganhar velocidade e dano em dobro.\n\n" +
            "Dá para pular por cima dos chefes!";
        var gt = MakeText(box.transform, goal, 25, new Color(0.9f, 0.9f, 1f), TextAnchor.UpperLeft, new Vector2(0.5f, 1), new Vector2(100, -128), new Vector2(500, 420));
        gt.rectTransform.pivot = new Vector2(0f, 1f);

        MakeButton(box.transform, "FECHAR", new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(300, 60), () => ShowHelp(false), "ESC");
        helpPanel.SetActive(false);
    }

    void BuildPause()
    {
        pausePanel = MakeContainer("Pause", CanvasRoot);
        var dim = MakePanel(pausePanel.transform, new Color(0.02f, 0.01f, 0.06f, 0.35f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.raycastTarget = true;
        var box = MakePanel(pausePanel.transform, PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-320, -300), new Vector2(320, 300));
        AddBorder(box.gameObject, true);
        MakeText(box.transform, "PAUSADO", 64, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(600, 80));
        MakeText(box.transform, "O relógio está parado", 22, new Color(0.8f, 0.8f, 0.92f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(600, 30));
        MakeButton(box.transform, "CONTINUAR", new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(480, 70), () => GameManager.I.Resume(), PauseKey, true);
        MakeButton(box.transform, "REINICIAR", new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(480, 64), () => GameManager.I.Restart(), "R");
        MakeButton(box.transform, "COMO JOGAR", new Vector2(0.5f, 0.5f), new Vector2(0, -116), new Vector2(480, 64), () => ShowHelp(true), "H");
        MakeButton(box.transform, "MENU PRINCIPAL", new Vector2(0.5f, 0.5f), new Vector2(0, -196), new Vector2(480, 64), () => GameManager.I.BackToMenu(), "M");
    }

    void BuildGameOver()
    {
        gameOverPanel = MakeContainer("GameOver", CanvasRoot);
        var tint = MakePanel(gameOverPanel.transform, new Color(0.3f, 0f, 0.05f, 0.45f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        tint.raycastTarget = true;
        var box = MakePanel(gameOverPanel.transform, PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-760, -270), new Vector2(760, 290));
        AddBorder(box.gameObject);
        box.transform.Find("Moldura").GetComponent<Image>().color = new Color(1f, 0.35f, 0.35f, 0.75f);
        MakeText(box.transform, "GAME OVER", 110, new Color(1f, 0.32f, 0.32f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1400, 130));
        gameOverMsg = MakeText(box.transform, "", 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -232), new Vector2(1460, 56));
        gameOverStats = MakeText(box.transform, "", 28, new Color(1f, 0.86f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(1400, 80));
        MakeButton(box.transform, "REINICIAR DO ZERO", new Vector2(0.5f, 0), new Vector2(-480, 92), new Vector2(430, 72), () => GameManager.I.Restart(), "R");
        var coward = MakeButton(box.transform, "SÓ ESTA FASE, COVARDE", new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(500, 72), () => GameManager.I.RestartFromStage(), "C", true);
        coward.GetComponent<Image>().color = new Color(0.95f, 0.62f, 0.16f, 1f);
        MakeButton(box.transform, "MENU", new Vector2(0.5f, 0), new Vector2(480, 92), new Vector2(430, 72), () => GameManager.I.BackToMenu(), "M");
        cowardHint = MakeText(box.transform, "", 22, new Color(1f, 0.85f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(1400, 30));
    }

    void BuildVictory()
    {
        victoryPanel = MakeContainer("Victory", CanvasRoot);
        var top = MakePanel(victoryPanel.transform, PanelColor, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -280), new Vector2(-40, -30));
        AddBorder(top.gameObject, true);
        top.raycastTarget = false;
        MakeText(top.transform, "PARABÉNS! VOCÊ CHEGOU À FORMATURA!", 66, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(1800, 90));
        victoryStats = MakeText(top.transform, "", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(1760, 44));
        MakeButton(victoryPanel.transform, "JOGAR NOVAMENTE", new Vector2(0.5f, 0), new Vector2(-260, 70), new Vector2(480, 76), () => GameManager.I.Restart(), "R", true);
        MakeButton(victoryPanel.transform, "MENU", new Vector2(0.5f, 0), new Vector2(260, 70), new Vector2(480, 76), () => GameManager.I.BackToMenu(), "M");
    }

    void BuildBanner()
    {
        var go = MakeContainer("Banner", CanvasRoot);
        bannerBg = MakePanel(go.transform, new Color(0, 0, 0, 0.55f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 120), new Vector2(0, 330));
        bannerBg.raycastTarget = false;
        bannerTitle = MakeText(bannerBg.transform, "", 76, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1900, 100));
        bannerSub = MakeText(bannerBg.transform, "", 36, new Color(0.9f, 0.9f, 1f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1900, 50));
        bannerBg.gameObject.SetActive(false);
    }

    void BuildFader()
    {
        fader = MakePanel(CanvasRoot, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fader.name = "Fader";
        fader.raycastTarget = false;
        fader.color = new Color(0, 0, 0, 0);
        fader.transform.SetAsLastSibling();
    }

    void HideAll()
    {
        menuPanel.SetActive(false);
        hudPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
        helpPanel.SetActive(false);
        blurLayer.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Telas
    // ------------------------------------------------------------------

    public void ShowMenu()
    {
        HideAll();
        menuPanel.SetActive(true);
        RefreshMenuSelection();
        fader.color = new Color(0, 0, 0, 0);
    }

    /// <summary>Esconde tudo para a abertura (a abertura tem sua propria tela).</summary>
    public void HideForIntro()
    {
        HideAll();
        fader.color = new Color(0, 0, 0, 0);
    }

    /// <summary>Comeca preto e clareia (usado ao sair da abertura).</summary>
    public void FadeFromBlack(float duration)
    {
        fader.color = Color.black;
        StartCoroutine(Fade(0f, duration));
    }

    public void ShowHelp(bool on)
    {
        helpPanel.SetActive(on);
        if (on) helpPanel.transform.SetSiblingIndex(fader.transform.GetSiblingIndex() - 1);
        GameManager.I?.Audio.Play("select", 0.5f, 0f);
    }

    public void RefreshMenuSelection()
    {
        string sel = GameManager.I != null ? GameManager.I.CharacterId : "jogador1";
        for (int i = 0; i < 2; i++)
        {
            bool on = (i == 0 && sel == "jogador1") || (i == 1 && sel == "jogador2");
            var fx = menuCards[i].GetComponent<UIButtonFx>();
            if (fx != null)
            {
                fx.baseScale = on ? 1.06f : 0.94f;
                fx.SetRestColor(on ? FrameGold : FrameDim);
            }
            menuCards[i].color = on ? new Color(0.2f, 0.13f, 0.34f, 0.92f) : PanelColor;
            var halo = menuCards[i].transform.Find("Halo");
            if (halo != null) halo.GetComponent<Image>().color = new Color(1f, 0.8f, 0.4f, on ? 0.35f : 0f);
            cardBadges[i].SetActive(on);
        }
    }

    public void ShowHUD(bool visible = true)
    {
        if (visible)
        {
            menuPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            victoryPanel.SetActive(false);
            var gm = GameManager.I;
            if (gm != null) faceImage.sprite = Art.Get("UI/face_" + gm.CharacterId);
        }
        hudPanel.SetActive(visible);
    }

    public void ShowPause(bool on)
    {
        if (on) CaptureBlur();
        blurLayer.gameObject.SetActive(on);
        pausePanel.SetActive(on);
        if (!on) helpPanel.SetActive(false);
    }

    public void ShowGameOver(string message)
    {
        var gm = GameManager.I;
        pausePanel.SetActive(false);
        helpPanel.SetActive(false);
        bossPanel.SetActive(false);
        CaptureBlur();
        blurLayer.gameObject.SetActive(true);
        gameOverPanel.SetActive(true);
        gameOverMsg.text = message;
        gameOverStats.text = "Fase: " + gm.Stage.StageTitle + "\nPontos: " + gm.Points + "    Matérias derrotadas: " + gm.TotalKills;
        cowardHint.text = "Recomeça de \"" + gm.Stage.StageTitle + "\" com vida cheia... mas todo mundo vai saber que você amarelou.";
        fader.color = new Color(0, 0, 0, 0);
    }

    public void ShowVictory()
    {
        VictoryShown = true;
        var gm = GameManager.I;
        victoryPanel.SetActive(true);
        victoryStats.text = "Tempo restante: " + TimerManager.Format(gm.Timer.Remaining)
                            + "     Pontos: " + gm.Points + "     Matérias derrotadas: " + gm.TotalKills
                            + (gm.CowardCount > 0 ? "     (formado como COVARDE: " + gm.CowardCount + "x)" : "");
    }

    /// <summary>
    /// Tira uma "foto" da camera do jogo e a desfoca (reduzindo a imagem varias
    /// vezes com filtro bilinear e ampliando de volta). Fica atras do menu de
    /// pausa e do Game Over. A interface nao entra na foto (ela e um overlay).
    /// </summary>
    void CaptureBlur()
    {
        var cam = Camera.main;
        if (cam == null) return;
        int w = Mathf.Max(64, Screen.width), h = Mathf.Max(64, Screen.height);
        var full = RenderTexture.GetTemporary(w / 2, h / 2, 16);
        var prev = cam.targetTexture;
        cam.targetTexture = full;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture src = full;
        int div = 4;
        var temps = new List<RenderTexture> { full };
        for (int i = 0; i < 3; i++)
        {
            var dst = RenderTexture.GetTemporary(Mathf.Max(8, w / div), Mathf.Max(8, h / div), 0);
            dst.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, dst);
            temps.Add(dst);
            src = dst;
            div *= 2;
        }
        // volta subindo de resolucao: suaviza os blocos da reducao
        for (int i = 0; i < 2; i++)
        {
            div /= 2;
            var dst = RenderTexture.GetTemporary(Mathf.Max(8, w / div), Mathf.Max(8, h / div), 0);
            dst.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, dst);
            temps.Add(dst);
            src = dst;
        }
        if (blurRT == null || blurRT.width != src.width || blurRT.height != src.height)
        {
            if (blurRT != null) blurRT.Release();
            blurRT = new RenderTexture(src.width, src.height, 0) { filterMode = FilterMode.Bilinear };
        }
        Graphics.Blit(src, blurRT);
        foreach (var t in temps) RenderTexture.ReleaseTemporary(t);
        blurLayer.texture = blurRT;
        blurLayer.color = new Color(0.85f, 0.85f, 0.9f, 1f);
    }

    public void SetStage(string title)
    {
        stageText.text = title;
    }

    /// <summary>Marca no HUD que o jogador usou o "recomecar da fase".</summary>
    public void SetCoward(int count)
    {
        if (cowardTag == null) return;
        cowardTag.gameObject.SetActive(count > 0);
        cowardTag.text = "COVARDE x" + count;
    }

    public void ShowKills(bool on)
    {
        killsVisible = on;
        killsText.gameObject.SetActive(on);
    }

    public void SetKills(int kills, int required)
    {
        killsText.text = "MATÉRIAS: " + kills + "/" + required;
    }

    public void ShowGoalArrow(bool on)
    {
        goalText.gameObject.SetActive(on);
    }

    public void ShowBossBar(string name)
    {
        bossPanel.SetActive(true);
        bossName.text = name.ToUpper();
        SetBossHealth(1, 1);
    }

    public void SetBossHealth(int hp, int max)
    {
        float k = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
        bossFill.anchorMax = new Vector2(k, 1f);
    }

    public void HideBossBar()
    {
        bossPanel.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Avisos, banners, fade
    // ------------------------------------------------------------------

    public void SetPrompt(object owner, string text)
    {
        promptOwner = owner;
        promptText.text = text;
    }

    public void ClearPrompt(object owner)
    {
        if (promptOwner != owner) return;
        promptOwner = null;
        promptText.text = "";
    }

    public void ClearAllPrompts()
    {
        promptOwner = null;
        if (promptText != null) promptText.text = "";
    }

    public void Banner(string title, string subtitle, Color color, float duration = 2.5f)
    {
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        // titulos longos (ex.: nome do chefe da fase 3) diminuem para caber na tela
        bannerTitle.fontSize = Mathf.Clamp(Mathf.RoundToInt(1750f / (Mathf.Max(1, title.Length) * 0.62f)), 40, 76);
        bannerRoutine = StartCoroutine(BannerRoutine(title, subtitle, color, duration));
    }

    IEnumerator BannerRoutine(string title, string subtitle, Color color, float duration)
    {
        bannerBg.gameObject.SetActive(true);
        bannerTitle.text = title;
        bannerSub.text = subtitle;
        float t = 0f;
        float total = duration + 0.6f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Min(Mathf.Clamp01(t / 0.25f), Mathf.Clamp01((total - t) / 0.35f));
            bannerBg.color = new Color(0, 0, 0, 0.55f * a);
            bannerTitle.color = new Color(color.r, color.g, color.b, a);
            bannerSub.color = new Color(0.9f, 0.9f, 1f, a);
            float s = 1f + (1f - Mathf.Clamp01(t / 0.25f)) * 0.3f;
            bannerTitle.transform.localScale = Vector3.one * s;
            yield return null;
        }
        bannerBg.gameObject.SetActive(false);
        bannerRoutine = null;
    }

    /// <summary>Escurece (target = 1) ou clareia (target = 0) a tela.</summary>
    public IEnumerator Fade(float target, float duration)
    {
        float start = fader.color.a;
        float t = 0f;
        while (t < duration)
        {
            if (Time.timeScale > 0f) t += Time.unscaledDeltaTime;
            fader.color = new Color(0, 0, 0, Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        fader.color = new Color(0, 0, 0, target);
    }

    // ------------------------------------------------------------------
    // Atualizacao do HUD
    // ------------------------------------------------------------------

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || !hudPanel.activeSelf || gm.Player == null) return;

        var hp = gm.Player.Health;
        int heartCount = Mathf.CeilToInt(hp.Max / 2f);
        if (hearts.Count != heartCount) BuildHearts(heartCount);
        for (int i = 0; i < hearts.Count; i++)
        {
            int v = hp.Current - i * 2;
            hearts[i].sprite = Art.Get(v >= 2 ? "UI/heart_full" : v == 1 ? "UI/heart_half" : "UI/heart_empty");
        }

        float rem = gm.Timer.Remaining;
        timerText.text = TimerManager.Format(rem);
        bool low = rem < 60f && gm.Timer.Active;
        timerText.color = low ? (Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0 ? new Color(1f, 0.25f, 0.25f) : Color.white) : Color.white;

        pointsText.text = "PONTOS: " + gm.Points;
        var combat = gm.Player.Combat;
        if (!gm.SpecialUnlocked)
        {
            specialText.text = "GATINHOS  " + gm.Points + "/" + gm.pointsToUnlockSpecial;
            specialText.color = new Color(0.7f, 0.65f, 0.6f);
            catIcon.sprite = Art.Get("UI/lock");
        }
        else if (combat.SpecialCooldownLeft > 0f)
        {
            specialText.text = "GATINHOS  " + Mathf.CeilToInt(combat.SpecialCooldownLeft) + "s";
            specialText.color = new Color(0.9f, 0.7f, 0.5f);
            catIcon.sprite = Art.Get("UI/cat_icon");
        }
        else
        {
            specialText.text = "GATINHOS PRONTOS! [L]";
            specialText.color = Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0 ? new Color(1f, 0.8f, 0.3f) : Color.white;
            catIcon.sprite = Art.Get("UI/cat_icon");
        }

        buffText.text = combat.BuffTimeLeft > 0f ? "BÔNUS ADILG: " + Mathf.CeilToInt(combat.BuffTimeLeft) + "s" : "";
        adilgText.text = gm.Adilg.Enabled ? "Próxima Adilg em " + Mathf.CeilToInt(gm.Adilg.TimeToNext) + "s" : "";
        killsText.gameObject.SetActive(killsVisible);

        if (goalText.gameObject.activeSelf)
            goalText.color = new Color(1f, 0.5f, 0.4f, 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
    }

    void BuildHearts(int count)
    {
        foreach (var h in hearts) Destroy(h.gameObject);
        hearts.Clear();
        var parent = pointsText.transform.parent;
        for (int i = 0; i < count; i++)
            hearts.Add(MakeImage(parent, Art.Get("UI/heart_full"), Color.white, new Vector2(0, 1),
                                 new Vector2(46 + i * 62, -42), new Vector2(56, 52)));
    }

    // ------------------------------------------------------------------
    // Fabricas de elementos de UI (usadas tambem pela batalha de danca)
    // ------------------------------------------------------------------

    static GameObject Stretch(GameObject go, Transform parent)
    {
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    public static GameObject MakeContainer(string name, Transform parent)
    {
        return Stretch(new GameObject(name, typeof(RectTransform)), parent);
    }

    public static Image MakePanel(Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject("Panel", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    /// <summary>Cantos arredondados (9-slice). Quanto maior o multiplicador, menor o raio.</summary>
    public static void Round(Image img, float radiusMultiplier = 1.6f)
    {
        var s = Art.Sliced("Soft/ui_panel", 20f);
        if (s == null) return;
        img.sprite = s;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = radiusMultiplier;
    }

    /// <summary>
    /// Estilo padrao de painel: vidro arredondado, brilho no topo, moldura fina
    /// (dourada quando "accent") e sombra.
    /// </summary>
    public static void AddBorder(GameObject go, bool accent = false)
    {
        var img = go.GetComponent<Image>();
        if (img != null) Round(img);

        var sheen = MakeImage(go.transform, Art.Get("Soft/ui_sheen"), new Color(1f, 1f, 1f, 0.07f), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        sheen.name = "Brilho";
        var srt = sheen.rectTransform;
        srt.anchorMin = new Vector2(0, 0.55f);
        srt.anchorMax = new Vector2(1, 1);
        srt.offsetMin = new Vector2(6, 0);
        srt.offsetMax = new Vector2(-6, -4);

        var frameSprite = Art.Sliced("Soft/ui_frame", 20f);
        var frame = MakeImage(go.transform, frameSprite, accent ? FrameGold : FrameDim, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        frame.name = "Moldura";
        frame.type = Image.Type.Sliced;
        frame.pixelsPerUnitMultiplier = 1.6f;
        var frt = frame.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;

        var sh = go.AddComponent<Shadow>();          // sombra projetada do painel
        sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sh.effectDistance = new Vector2(0, -8);
    }

    public static Text MakeText(Transform parent, string text, int size, Color color, TextAnchor align,
                                Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.AddComponent<Text>();
        t.font = UIFont;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var o = go.AddComponent<Outline>();
        o.effectColor = new Color(0.05f, 0.03f, 0.1f, 0.95f);
        o.effectDistance = new Vector2(2, -2);
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
        sh.effectDistance = new Vector2(0, -4);
        return t;
    }

    public static Image MakeImage(Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Image", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Etiqueta de tecla (ex.: [ESC]) em forma de "pilula".</summary>
    static void KeyChip(Transform parent, string key, Vector2 anchor, Vector2 pos, float width)
    {
        var chip = MakePanel(parent, new Color(1f, 1f, 1f, 0.12f), anchor, anchor, Vector2.zero, Vector2.zero);
        chip.rectTransform.sizeDelta = new Vector2(width, 40);
        chip.rectTransform.anchoredPosition = pos;
        chip.raycastTarget = false;
        Round(chip, 3f);
        var t = MakeText(chip.transform, key, 22, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 40));
        t.GetComponent<Outline>().enabled = false;
    }

    /// <summary>
    /// Botao arredondado com animacao ao passar o mouse/clicar e a tecla de
    /// atalho em destaque a direita. "primary" = botao principal (dourado).
    /// </summary>
    public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick,
                                    string hotkey = null, bool primary = false)
    {
        var img = MakePanel(parent, primary ? PrimaryColor : ButtonColor, anchor, anchor, Vector2.zero, Vector2.zero);
        var rt = img.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        AddBorder(img.gameObject, primary);
        if (primary) img.transform.Find("Moldura").GetComponent<Image>().color = new Color(1f, 0.95f, 0.75f, 0.9f);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.97f, 0.92f);
        colors.pressedColor = new Color(0.82f, 0.78f, 0.74f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        img.gameObject.AddComponent<UIButtonFx>();

        float chipW = 0f;
        if (!string.IsNullOrEmpty(hotkey))
        {
            chipW = Mathf.Max(44, 16 + hotkey.Length * 13);
            var chip = MakePanel(img.transform, primary ? new Color(0.13f, 0.08f, 0.2f, 0.22f) : new Color(1f, 1f, 1f, 0.12f),
                                 new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
            chip.rectTransform.sizeDelta = new Vector2(chipW, Mathf.Min(34, size.y - 20));
            chip.rectTransform.anchoredPosition = new Vector2(-14 - chipW / 2f, 0);
            chip.raycastTarget = false;
            Round(chip, 3f);
            var kt = MakeText(chip.transform, hotkey, 18, primary ? PrimaryText : Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, chip.rectTransform.sizeDelta);
            kt.GetComponent<Outline>().enabled = false;
            kt.GetComponent<Shadow>().enabled = false;
        }

        int fontSize = size.y >= 70 ? 32 : 26;
        var t = MakeText(img.transform, label, fontSize, primary ? PrimaryText : Color.white, TextAnchor.MiddleCenter,
                         new Vector2(0.5f, 0.5f), new Vector2(chipW > 0 ? -chipW / 2f - 4 : 0, 0), new Vector2(size.x - chipW, size.y));
        t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        if (primary)
        {
            t.GetComponent<Outline>().enabled = false;
            t.GetComponent<Shadow>().effectColor = new Color(1f, 1f, 1f, 0.35f);
            t.GetComponent<Shadow>().effectDistance = new Vector2(0, -2);
        }
        return btn;
    }
}

/// <summary>Animacao de botao/cartao: cresce ao passar o mouse e afunda ao clicar.</summary>
public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float baseScale = 1f;
    bool hover, down;
    Image frame;
    Color restColor;
    bool hasRest;

    Image Frame
    {
        get
        {
            if (frame == null)
            {
                var f = transform.Find("Moldura");
                if (f != null) frame = f.GetComponent<Image>();
            }
            return frame;
        }
    }

    /// <summary>Cor da moldura quando o mouse nao esta em cima.</summary>
    public void SetRestColor(Color c)
    {
        restColor = c;
        hasRest = true;
        if (!hover && Frame != null) Frame.color = c;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!hasRest && Frame != null) { restColor = Frame.color; hasRest = true; }
        hover = true;
        if (Frame != null) Frame.color = new Color(1f, 0.86f, 0.42f, 1f);
        GameManager.I?.Audio.Play("select", 0.18f, 0.05f);
    }

    public void OnPointerExit(PointerEventData e)
    {
        hover = false;
        down = false;
        if (hasRest && Frame != null) Frame.color = restColor;
    }

    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }

    void OnDisable()
    {
        hover = false;
        down = false;
        if (hasRest && Frame != null) Frame.color = restColor;
        transform.localScale = new Vector3(baseScale, baseScale, 1f);
    }

    void Update()
    {
        float target = baseScale * (down ? 0.96f : hover ? 1.05f : 1f);
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// <summary>Zoom e deslocamento bem lentos da capa do menu (efeito "Ken Burns").</summary>
public class UIKenBurns : MonoBehaviour
{
    void Update()
    {
        float t = Time.unscaledTime;
        float s = 1.06f + 0.04f * Mathf.Sin(t * 0.07f);
        transform.localScale = new Vector3(s, s, 1f);
        ((RectTransform)transform).anchoredPosition = new Vector2(Mathf.Sin(t * 0.05f) * 25f, Mathf.Cos(t * 0.04f) * 12f);
    }
}

/// <summary>Flutuacao suave (logo do menu).</summary>
public class UIFloat : MonoBehaviour
{
    Vector2 basePos;

    void Start() { basePos = ((RectTransform)transform).anchoredPosition; }

    void Update()
    {
        ((RectTransform)transform).anchoredPosition = basePos + Vector2.up * Mathf.Sin(Time.unscaledTime * 1.4f) * 6f;
    }
}

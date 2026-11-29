using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controle geral da partida: estados (menu, jogando, pausa, cena, game over,
/// vitoria), configuracoes editaveis no Inspector, pontuacao e criacao dos
/// demais gerenciadores. E o unico componente que precisa existir na cena
/// (o GameBootstrap o cria automaticamente se ele estiver ausente).
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Intro, Menu, Playing, Cutscene, Paused, GameOver, Victory }

    public static GameManager I { get; private set; }

    [Header("Tempo")]
    [Tooltip("Tempo total (segundos) para chegar a formatura. 900 = 15 minutos.")]
    public float timeLimitSeconds = 900f;
    [Tooltip("Se verdadeiro, o relogio continua correndo durante as cenas nao interativas.")]
    public bool timerRunsDuringCutscenes = false;

    [Header("Jogador")]
    public int playerMaxHealth = 10;
    [Tooltip("Pontos necessarios para desbloquear o especial dos gatinhos.")]
    public int pointsToUnlockSpecial = 10;

    [Header("Fases")]
    public int enemiesPerStage = 15;
    [Tooltip("Fase inicial (1 a 4). Util para testar as fases finais.")]
    [Range(1, 4)] public int startStage = 1;
    [Tooltip("Tempo minimo (segundos) ao recomecar da fase no modo covarde.")]
    public float cowardMinTimeSeconds = 180f;

    [Header("Adilg")]
    public float adilgInterval = 60f;
    public float adilgBuffDuration = 10f;
    public float adilgSpeedMultiplier = 1.5f;
    public float adilgDamageMultiplier = 2f;

    public GameState State { get; private set; } = GameState.Menu;
    public string CharacterId { get; private set; } = "jogador1";
    public int Points { get; private set; }
    public int TotalKills { get; private set; }
    public bool SpecialUnlocked => Points >= pointsToUnlockSpecial;
    /// <summary>Quantas vezes o jogador recomecou da fase em vez do inicio.</summary>
    public int CowardCount { get; private set; }
    public int CurrentStage => checkpoint != null ? checkpoint.stage : startStage;

    public TimerManager Timer { get; private set; }
    public AudioManager Audio { get; private set; }
    public UIManager UI { get; private set; }
    public StageManager Stage { get; private set; }
    public CameraController Cam { get; private set; }
    public AdilgManager Adilg { get; private set; }
    public PlayerController Player { get; private set; }

    // Usado para reiniciar a partida pulando o menu.
    static string restartCharacter;
    // A abertura (letreiro) aparece so ao abrir o jogo; depois, pelo menu.
    static bool introSeen;

    /// <summary>Estado no inicio de uma fase (para recomecar dela).</summary>
    class Checkpoint
    {
        public int stage;
        public int points;
        public int kills;
        public float time;
        public float elapsed;
    }

    Checkpoint checkpoint;               // inicio da fase atual
    static Checkpoint cowardResume;      // sobrevive ao recarregamento da cena
    static int cowardCarry;

    GameState stateBeforePause;

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;

        Cam = SetupCamera();
        Audio = gameObject.AddComponent<AudioManager>();
        Timer = gameObject.AddComponent<TimerManager>();
        UI = gameObject.AddComponent<UIManager>();
        Stage = gameObject.AddComponent<StageManager>();
        Adilg = gameObject.AddComponent<AdilgManager>();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    void Start()
    {
        if (restartCharacter != null)
        {
            CharacterId = restartCharacter;
            restartCharacter = null;
            var resume = cowardResume;
            cowardResume = null;
            CowardCount = cowardCarry;
            StartGame(resume);
        }
        else if (!introSeen)
        {
            PlayIntro();
        }
        else
        {
            ShowMenu();
        }
    }

    /// <summary>Abertura com o letreiro da historia; ao terminar, vai para o menu.</summary>
    public void PlayIntro()
    {
        State = GameState.Intro;
        UI.HideForIntro();
        Audio.Music("music_menu");
        IntroCrawl.Play(() =>
        {
            introSeen = true;
            ShowMenu();
            UI.FadeFromBlack(0.8f);
        });
    }

    static CameraController SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.04f, 0.09f);
        cam.transform.position = new Vector3(0, 0, -10);
        var cc = cam.GetComponent<CameraController>();
        if (cc == null) cc = cam.gameObject.AddComponent<CameraController>();
        return cc;
    }

    // ------------------------------------------------------------------
    // Fluxo
    // ------------------------------------------------------------------

    public void ShowMenu()
    {
        State = GameState.Menu;
        Time.timeScale = 1f;
        Stage.ShowMenuBackdrop();
        UI.ShowMenu();
        Audio.Music("music_menu");
    }

    public void SelectCharacter(string id)
    {
        CharacterId = id;
        Audio.Play("select");
        UI.RefreshMenuSelection();
    }

    public void StartGame()
    {
        CowardCount = 0;
        StartGame(null);
    }

    void StartGame(Checkpoint resume)
    {
        Points = resume != null ? resume.points : 0;
        TotalKills = resume != null ? resume.kills : 0;
        Time.timeScale = 1f;
        UI.ShowHUD();
        if (resume != null)
        {
            Timer.Begin(Mathf.Max(resume.time, cowardMinTimeSeconds));
            Timer.SetElapsed(resume.elapsed);
        }
        else
        {
            Timer.Begin(timeLimitSeconds);
        }
        UI.SetCoward(CowardCount);
        Player = PlayerController.Create(CharacterId, playerMaxHealth);
        Player.SetVisible(false); // aparece quando a primeira fase estiver montada
        State = GameState.Playing;
        Stage.BeginGame(resume != null ? resume.stage : startStage);
        if (resume != null)
            StartCoroutine(CowardTaunt(resume.stage));
    }

    System.Collections.IEnumerator CowardTaunt(int stage)
    {
        yield return new WaitForSeconds(4.2f);
        string[] taunts =
        {
            "Fugiu do recomeço, né? Covarde!",
            "Recomeçar do zero é pra quem tem coragem...",
            "O jubilamento manda lembranças, covarde!",
            "Nem o TCC é tão medroso quanto você!",
        };
        string sub = taunts[(CowardCount - 1) % taunts.Length];
        UI.Banner("MODO COVARDE  x" + CowardCount, sub, new Color(1f, 0.85f, 0.2f), 3.5f);
        Audio.Play("hurt", 0.6f, 0f);
    }

    /// <summary>Chamado pelo StageManager no inicio de cada fase (1 a 4).</summary>
    public void SaveCheckpoint(int stage)
    {
        checkpoint = new Checkpoint
        {
            stage = stage, points = Points, kills = TotalKills,
            time = Timer.Remaining, elapsed = Timer.Elapsed
        };
    }

    void Update()
    {
        switch (State)
        {
            case GameState.Intro:
                break;   // a abertura cuida das proprias teclas
            case GameState.Menu:
                if (UI.HelpOpen)
                {
                    if (GameInput.Down(KeyCode.Escape) || GameInput.Down(KeyCode.H) || GameInput.ConfirmDown) UI.ShowHelp(false);
                    break;
                }
                if (GameInput.Down(KeyCode.H)) { UI.ShowHelp(true); break; }
                if (GameInput.Down(KeyCode.T)) { PlayIntro(); break; }
                if (GameInput.Down(KeyCode.Q)) { Application.Quit(); break; }
                if (GameInput.Down(KeyCode.Alpha1)) SelectCharacter("jogador1");
                if (GameInput.Down(KeyCode.Alpha2)) SelectCharacter("jogador2");
                if (GameInput.Down(KeyCode.LeftArrow) || GameInput.Down(KeyCode.A)) SelectCharacter("jogador1");
                if (GameInput.Down(KeyCode.RightArrow) || GameInput.Down(KeyCode.D)) SelectCharacter("jogador2");
                if (GameInput.ConfirmDown || GameInput.Down(KeyCode.Space)) { Audio.Play("select"); StartGame(); }
                break;
            case GameState.Playing:
            case GameState.Cutscene:
                if (GameInput.Down(KeyCode.Escape) || GameInput.Down(KeyCode.P)) Pause();
                break;
            case GameState.Paused:
                if (UI.HelpOpen)
                {
                    if (GameInput.Down(KeyCode.Escape) || GameInput.Down(KeyCode.H)) UI.ShowHelp(false);
                    break;
                }
                if (GameInput.Down(KeyCode.H)) UI.ShowHelp(true);
                else if (GameInput.Down(KeyCode.Escape) || GameInput.Down(KeyCode.P)) Resume();
                else if (GameInput.Down(KeyCode.R)) Restart();
                else if (GameInput.Down(KeyCode.M)) BackToMenu();
                break;
            case GameState.GameOver:
            case GameState.Victory:
                if (State == GameState.Victory && !UI.VictoryShown) break;
                if (GameInput.Down(KeyCode.R) || GameInput.ConfirmDown) Restart();
                else if (State == GameState.GameOver && GameInput.Down(KeyCode.C)) RestartFromStage();
                else if (GameInput.Down(KeyCode.M)) BackToMenu();
                break;
        }
    }

    public void Pause()
    {
        if (State != GameState.Playing && State != GameState.Cutscene) return;
        stateBeforePause = State;
        State = GameState.Paused;
        Time.timeScale = 0f;
        Audio.PauseMusic(true);
        Audio.Play("pause", 1f, 0f);
        UI.ShowPause(true);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = stateBeforePause;
        Time.timeScale = 1f;
        Audio.PauseMusic(false);
        UI.ShowPause(false);
    }

    /// <summary>Entra/sai de uma cena nao interativa (eventos, transicoes).</summary>
    public void SetCutscene(bool on)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        if (State == GameState.Paused)
        {
            stateBeforePause = on ? GameState.Cutscene : GameState.Playing;
            return;
        }
        State = on ? GameState.Cutscene : GameState.Playing;
    }

    public bool IsPlaying => State == GameState.Playing;

    public void AddPoint(int amount = 1)
    {
        bool wasUnlocked = SpecialUnlocked;
        Points += amount;
        if (!wasUnlocked && SpecialUnlocked)
        {
            Audio.Play("special", 1f, 0f);
            Audio.Play("meow", 0.8f, 0f);
            UI.Banner("GATINHOS DESBLOQUEADOS!", "Pressione L para o ataque especial", new Color(1f, 0.75f, 0.3f));
        }
    }

    public void RegisterKill()
    {
        TotalKills++;
    }

    public void GameOver(bool timeUp)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        State = GameState.GameOver;
        Time.timeScale = 1f;
        Timer.Stop();
        Stage.Halt();
        if (Player != null) Player.ControlEnabled = false;
        Audio.StopMusic();
        Audio.Play("gameover", 1f, 0f);
        string msg = timeUp
            ? "GAME OVER — O TEMPO ACABOU ANTES DA FORMATURA!"
            : "GAME OVER — VOCÊ FOI REPROVADO PELAS MATÉRIAS!";
        UI.ShowGameOver(msg);
    }

    public void Victory()
    {
        if (State == GameState.GameOver) return;
        State = GameState.Victory;
        Timer.Stop();
    }

    public void Restart()
    {
        restartCharacter = CharacterId;
        cowardResume = null;
        cowardCarry = 0;
        Reload();
    }

    /// <summary>
    /// Opcao "covarde" do Game Over: recomeca so a fase em que o jogador
    /// perdeu, com os pontos que tinha ao entrar nela (vida cheia e pelo menos
    /// cowardMinTimeSeconds no relogio). O jogo nao deixa ele esquecer disso.
    /// </summary>
    public void RestartFromStage()
    {
        if (checkpoint == null) { Restart(); return; }
        restartCharacter = CharacterId;
        cowardResume = checkpoint;
        cowardCarry = CowardCount + 1;
        Reload();
    }

    public void BackToMenu()
    {
        restartCharacter = null;
        cowardResume = null;
        cowardCarry = 0;
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f;
        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }
        // Cena fora do Build Settings: recria tudo manualmente.
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Camera>() != null) continue;
            Destroy(root);
        }
        I = null;
        new GameObject("Game").AddComponent<GameManager>();
    }
}

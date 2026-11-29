using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dados de uma fase.</summary>
public class StageDef
{
    public string title;
    public string background;
    public string theme;          // conjunto de chao/objetos: frente, tras, lab, cantina
    public float length = 100f;   // comprimento da fase em unidades
    public int seed;
    public string[] enemies;
    public BossDef boss;
    public bool exploration = true;
}

/// <summary>
/// Progressao das fases e montagem dos cenarios:
///  Fase 1 (frente) -> Fase 2 (tras) -> evento da suspensao -> Fase 3
///  (laboratorio) -> Fase final (TCC + batalha de danca) -> formatura.
///
/// Cada fase de exploracao e bem maior que a foto de fundo: a foto fica em
/// paralaxe (ParallaxBackground), cobrindo sempre a tela inteira e deslizando
/// devagar, enquanto o chao, as plataformas, os blocos solidos e os objetos
/// sao montados por trechos ("chunks") sorteados com semente fixa.
/// Derrotados os 15 inimigos, o jogador segue ate a arena no fim da fase,
/// a camera enquadra a arena e comeca a luta contra o chefe.
/// </summary>
public class StageManager : MonoBehaviour
{
    public const float BackgroundHeight = 18f;
    public const float ExploreCameraSize = 4.6f;
    public const float DefaultGroundY = 0f;
    public const int MaxEnemiesAlive = 4;
    public const float ArenaWidth = 22f;
    public const float ArenaHeight = 12f;

    public Transform Root { get; private set; }
    public float GroundY { get; private set; } = DefaultGroundY;
    public float MinX { get; private set; }
    public float MaxX { get; private set; } = 20f;
    public Rect LevelRect { get; private set; }
    public Rect ArenaRect { get; private set; }
    public int StageKills { get; private set; }
    public int EnemiesRequired { get; private set; }
    public BossController Boss { get; private set; }
    public string StageTitle { get; private set; }

    readonly List<StageDef> stages = BuildStages();
    readonly List<EnemyController> alive = new List<EnemyController>();
    readonly List<float> spawnXs = new List<float>();
    readonly List<Vector2> solids = new List<Vector2>();   // trechos do chao ocupados por obstaculos
    readonly List<Rect> occupied = new List<Rect>();       // area visivel de blocos, objetos e plataformas
    readonly List<Vector2> pendingPoints = new List<Vector2>();
    bool building;   // durante a montagem os pontos esperam todos os objetos existirem
    StageDef current;
    Theme theme;
    BancaExaminadora banca;   // so na fase final
    int spawned;
    float spawnCooldown;

    GameManager GM => GameManager.I;

    // ------------------------------------------------------------------
    // Definicao das fases
    // ------------------------------------------------------------------

    static List<StageDef> BuildStages()
    {
        string[] all = { "aeds1", "calculo1", "ftc", "eletromag", "paa", "discreta", "eletronica" };
        return new List<StageDef>
        {
            new StageDef
            {
                title = "FASE 1 — FRENTE", background = "frente", theme = "frente", length = 96f, seed = 11,
                enemies = new[] { "aeds1", "calculo1", "discreta" },
                boss = new BossDef
                {
                    displayName = "AEDs II", spritePrefix = "Bosses/boss1_", hp = 30, speed = 2.4f,
                    projectile = "Projectiles/paperball", patterns = new[] { "walk", "dash", "shoot" }
                }
            },
            new StageDef
            {
                title = "FASE 2 — TRÁS", background = "tras", theme = "tras", length = 108f, seed = 23,
                enemies = new[] { "ftc", "paa", "eletromag", "discreta" },
                boss = new BossDef
                {
                    displayName = "Compiladores", spritePrefix = "Bosses/boss2_", hp = 40, speed = 2.7f,
                    projectile = "Projectiles/question", patterns = new[] { "walk", "dash", "shoot", "jump" }
                }
            },
            new StageDef
            {
                title = "FASE 3 — LABORATÓRIO", background = "laboratorio", theme = "lab", length = 120f, seed = 37,
                enemies = new[] { "eletronica", "eletromag", "calculo1", "aeds1", "paa" },
                boss = new BossDef
                {
                    displayName = "Fundamentos Teóricos da Computação", spritePrefix = "Bosses/boss3_", hp = 50, speed = 3f,
                    projectile = "Projectiles/bolt", patterns = new[] { "walk", "dash", "shoot", "jump", "rain" }
                }
            },
            new StageDef
            {
                title = "FASE FINAL — TCC", background = "cantina", theme = "cantina", length = ArenaWidth, seed = 41,
                exploration = false, enemies = new string[0],
                boss = new BossDef
                {
                    displayName = "TCC", spritePrefix = "Bosses/tcc_", hp = 90, scale = 2.2f, speed = 3.2f,
                    contactDamage = 3, projectileDamage = 2, projectile = "Projectiles/zero", isFinal = true,
                    patterns = new[] { "dash", "jump", "shoot", "rain", "summon" }, minions = all
                }
            },
        };
    }

    // ------------------------------------------------------------------
    // Temas (sprites de chao e objetos de cada cenario)
    // ------------------------------------------------------------------

    class Theme
    {
        public string top, fill, wall, plat, low;
        public string sign;   // placa "ICEA / BLOCO X" no inicio da fase
        public string[] solidProps, far, near;
        public bool fence, scaffoldLegs, lab;
    }

    static Theme GetTheme(string key)
    {
        switch (key)
        {
            case "tras":
                return new Theme
                {
                    top = "Props/tras_top", fill = "Props/tras_fill", wall = "Props/wall_concrete",
                    sign = "Props/sign_d",
                    plat = "Props/plat_scaffold", low = "Props/crate",
                    solidProps = new[] { "Props/dumpster", "Props/barrel", "Props/crate" },
                    far = new[] { "Props/pipe", "Props/ac", "Props/lamp" },
                    near = new[] { "Props/cone", "Props/trash" },
                    fence = true, scaffoldLegs = true
                };
            case "lab":
                return new Theme
                {
                    top = "Props/lab_top", fill = "Props/lab_fill", wall = "Props/wall_metal",
                    sign = "Props/sign_h",
                    plat = "Props/plat_shelf", low = "Props/pcdesk",
                    solidProps = new[] { "Props/labbench", "Props/cabinet", "Props/server" },
                    far = new[] { "Props/whiteboard", "Props/poster", "Props/poster" },
                    near = new[] { "Props/chair", "Props/chair" },
                    lab = true
                };
            case "cantina":
                return new Theme
                {
                    top = "Props/cantina_top", fill = "Props/cantina_fill", wall = "Props/wall_brick",
                    plat = "Items/platform", low = "Props/table",
                    solidProps = new string[0], far = new[] { "Props/poster" }, near = new[] { "Props/chair" }
                };
            default:
                return new Theme
                {
                    top = "Props/frente_top", fill = "Props/frente_fill", wall = "Props/wall_brick",
                    sign = "Props/sign_e",
                    plat = "Props/plat_concrete", low = "Props/bench",
                    solidProps = new[] { "Props/planter", "Props/crate", "Props/planter" },
                    far = new[] { "Props/tree", "Props/lamp", "Props/tree", "Props/bush" },
                    near = new[] { "Props/bush", "Props/trash", "Props/bikerack" }
                };
        }
    }

    /// <summary>
    /// Diz se o objeto tem superficie de apoio: solido (bloqueia dos lados) ou
    /// plataforma atravessavel por baixo, e quantos pixels abaixo do topo do
    /// sprite fica a superficie onde se pisa.
    /// </summary>
    static bool PropSurface(string sprite, out bool solid, out int insetPx)
    {
        solid = false;
        insetPx = 0;
        switch (sprite)
        {
            case "Props/bench": insetPx = 20; return true;
            case "Props/pcdesk": insetPx = 29; return true;
            case "Props/table": insetPx = 14; return true;
            case "Props/plat_shelf": insetPx = 9; return true;
            case "Props/plat_concrete":
            case "Props/plat_metal":
            case "Props/plat_scaffold":
            case "Items/platform": return true;
            case "Props/planter": solid = true; insetPx = 14; return true;
            case "Props/dumpster": solid = true; insetPx = 4; return true;
            case "Props/crate": solid = true; return true;
            case "Props/barrel": solid = true; insetPx = 2; return true;
            case "Props/labbench": solid = true; insetPx = 12; return true;
            case "Props/server": solid = true; return true;
            case "Props/cabinet": solid = true; return true;
            default: return false;
        }
    }

    // ------------------------------------------------------------------
    // Controle geral
    // ------------------------------------------------------------------

    public void ShowMenuBackdrop()
    {
        ClearStage();
        var rect = CreateBackground("frente", BackgroundHeight, out _);
        GM.Cam.ShowRect(rect, true);
        Atmosphere.Create("frente", Root);
    }

    public void BeginGame(int startStage)
    {
        StopAllCoroutines();
        StartCoroutine(RunGame(Mathf.Clamp(startStage, 1, 4)));
    }

    /// <summary>Interrompe a progressao (Game Over).</summary>
    public void Halt()
    {
        StopAllCoroutines();
        GM.Adilg.Enabled = false;
        GM.UI.ClearAllPrompts();
        GM.Audio.StopAllLoops();
        var dance = GetComponent<DanceBattle>();
        if (dance != null) Destroy(dance);
        if (GM.Player != null) GM.Player.SetDancing(false);
    }

    IEnumerator RunGame(int start)
    {
        for (int i = start - 1; i < 3; i++)
        {
            yield return PlayStage(i);
            if (i == 1) yield return SuspensionEvent.Play(this);
        }
        yield return PlayFinal();
        yield return GraduationScene.Play(this);
    }

    // ------------------------------------------------------------------
    // Fases de exploracao (1 a 3)
    // ------------------------------------------------------------------

    IEnumerator PlayStage(int index)
    {
        var gm = GM;
        var ui = gm.UI;
        var player = gm.Player;
        current = stages[index];

        gm.SetCutscene(true);
        yield return ui.Fade(1f, 0.6f);

        BuildStage(current);
        player.SetVisible(true);
        player.ControlEnabled = true;
        player.Teleport(new Vector2(MinX + 3f, GroundY + 0.05f));
        gm.Cam.Follow(player.transform, LevelRect, ExploreCameraSize, true);

        ui.SetStage(current.title);
        gm.SaveCheckpoint(index + 1);
        ui.ShowKills(true);
        ui.SetKills(0, EnemiesRequired);
        gm.Audio.Music("music_stage");

        yield return ui.Fade(0f, 0.6f);
        ui.Banner(current.title, "Derrote " + EnemiesRequired + " matérias para enfrentar o chefe!", Color.white, 3f);
        gm.SetCutscene(false);
        gm.Adilg.Enabled = true;

        // exploracao: inimigos aparecem conforme o jogador avanca
        while (StageKills < EnemiesRequired)
        {
            UpdateSpawning();
            yield return null;
        }

        ui.Banner("MATÉRIAS VENCIDAS!", "Siga até a arena no fim do cenário  →", new Color(0.6f, 1f, 0.6f), 3f);
        ui.ShowGoalArrow(true);
        while (player.transform.position.x < ArenaRect.xMin + 2.5f) yield return null;
        ui.ShowGoalArrow(false);

        // chefe: a camera enquadra a arena e o jogador fica preso nela
        LockArena();
        yield return BossFight(current.boss, ArenaRect.xMin + ArenaRect.width * 0.72f);
        yield return StageClear(current.boss.displayName);
    }

    void LockArena()
    {
        MinX = ArenaRect.xMin;
        CreateWall(MinX - 0.5f);
    }

    IEnumerator BossFight(BossDef def, float spawnX)
    {
        var gm = GM;
        var ui = gm.UI;
        gm.Cam.ShowRect(ArenaRect, false);
        gm.Audio.Music("music_boss");
        ui.Banner(def.isFinal ? "BATALHA FINAL" : "CHEFE", def.displayName.ToUpper(), new Color(1f, 0.45f, 0.4f), 2.5f);
        ui.ShowKills(false);

        Boss = BossController.Spawn(def, new Vector2(spawnX, GroundY), Root);
        bool dead = false;
        Boss.Died += _ =>
        {
            dead = true;
            gm.SetCutscene(true); // nada mais causa dano apos a derrota do chefe
            foreach (var p in Root.GetComponentsInChildren<Projectile>()) Destroy(p.gameObject);
        };
        ui.ShowBossBar(def.displayName);
        int lastHp = Boss.Hp;
        while (!dead)
        {
            ui.SetBossHealth(Boss.Hp, Boss.maxHp);
            // a banca vibra a cada golpe acertado no TCC
            if (banca != null && Boss.Hp < lastHp) banca.Cheer(0.7f);
            lastHp = Boss.Hp;
            yield return null;
        }
        ui.SetBossHealth(0, Boss.maxHp);
        yield return new WaitForSeconds(0.4f);
        ui.HideBossBar();
    }

    IEnumerator StageClear(string bossName)
    {
        var gm = GM;
        var player = gm.Player;
        gm.Adilg.Enabled = false;
        gm.Adilg.DismissCurrent();
        KillAllEnemies();
        gm.SetCutscene(true);
        player.FreezeInPlace();
        player.ControlEnabled = false;
        gm.Audio.StopMusic();
        gm.Audio.Play("victory", 1f, 0f);
        gm.UI.Banner("APROVADO EM " + bossName.ToUpper() + "!", "Rumo à próxima etapa...", new Color(1f, 0.9f, 0.3f), 3f);
        StartCoroutine(Boss.Crumble());
        player.SetCelebrating(true);   // rebolando de alegria
        for (int i = 0; i < 5; i++)
        {
            Rect v = gm.Cam.ViewRect();
            FX.Firework(new Vector3(Random.Range(v.xMin + 2, v.xMax - 2), Random.Range(v.center.y, v.yMax - 1)));
            gm.Audio.Play("firework", 0.6f, 0.2f);
            yield return new WaitForSeconds(0.5f);
        }
        yield return new WaitForSeconds(1f);
    }

    // ------------------------------------------------------------------
    // Fase final: TCC + batalha de danca
    // ------------------------------------------------------------------

    IEnumerator PlayFinal()
    {
        var gm = GM;
        var ui = gm.UI;
        var player = gm.Player;
        current = stages[3];

        gm.SetCutscene(true);
        yield return ui.Fade(1f, 0.6f);
        BuildStage(current);
        player.SetVisible(true);
        player.ControlEnabled = true;
        player.Teleport(new Vector2(MinX + 3f, GroundY + 0.05f));
        gm.Cam.ShowRect(ArenaRect, true);
        ui.SetStage(current.title);
        gm.SaveCheckpoint(4);
        ui.ShowKills(false);
        yield return ui.Fade(0f, 0.6f);
        gm.SetCutscene(false);
        gm.Adilg.Enabled = true;

        yield return BossFight(current.boss, MaxX - 6f);

        // TCC "derrotado"... e ressuscita para a batalha de danca
        gm.Adilg.Enabled = false;
        gm.Adilg.DismissCurrent();
        KillAllEnemies();
        gm.SetCutscene(true);
        player.FreezeInPlace();
        player.ControlEnabled = false;
        gm.Audio.StopMusic();
        ui.Banner("TCC DERROTADO...?", "", Color.white, 2f);
        yield return Boss.ReviveAsGhost();

        // posiciona os dois para a danca
        float w = MaxX - MinX;
        player.Teleport(new Vector2(MinX + w * 0.3f, GroundY + 0.05f), 1);
        Boss.transform.position = new Vector3(MinX + w * 0.68f, GroundY, 0f);
        var bubble = Art.MakeSprite("BalaoTCC", Art.Get("UI/bubble_tcc"), Root,
                                    Boss.transform.position + Vector3.up * 6.2f, Layers.Bubble);
        bubble.transform.localScale = Vector3.one * 1.6f;
        gm.Audio.Play("boss_roar");
        yield return new WaitForSeconds(2.5f);
        Destroy(bubble.gameObject);

        var dance = gameObject.AddComponent<DanceBattle>();
        gm.SetCutscene(false);  // o tempo continua correndo durante a danca
        yield return dance.Run(Boss, player);
        Destroy(dance);

        // vitoria definitiva
        gm.Victory();
        gm.Audio.StopMusic();
        gm.Audio.Play("victory", 1f, 0f);
        ui.Banner("TCC APROVADO!", "Nota 10 com louvor!", new Color(1f, 0.9f, 0.3f), 3f);
        player.SetDancing(false);
        player.SetCelebrating(true);
        if (banca != null) banca.Cheer(6f);
        StartCoroutine(Boss.Crumble());
        for (int i = 0; i < 6; i++)
        {
            Rect v = gm.Cam.ViewRect();
            FX.Firework(new Vector3(Random.Range(v.xMin + 2, v.xMax - 2), Random.Range(v.center.y, v.yMax - 1)));
            gm.Audio.Play("firework", 0.6f, 0.2f);
            yield return new WaitForSeconds(0.45f);
        }
        yield return new WaitForSeconds(1f);
    }

    // ------------------------------------------------------------------
    // Fundos
    // ------------------------------------------------------------------

    public void ClearStage()
    {
        if (Root != null) Destroy(Root.gameObject);
        Root = new GameObject("StageRoot").transform;
        alive.Clear();
        spawnXs.Clear();
        solids.Clear();
        occupied.Clear();
        pendingPoints.Clear();
        banca = null;
        building = false;
        spawned = 0;
        StageKills = 0;
        Boss = null;
        if (GM != null && GM.UI != null) GM.UI.ClearAllPrompts();
    }

    /// <summary>
    /// Fundo fixo (cenas): foto com a altura desejada e o canto inferior
    /// esquerdo em (origin). Devolve o retangulo ocupado no mundo; use
    /// Cam.ShowRect nele para preencher a tela sem bordas.
    /// </summary>
    public Rect CreateBackground(string name, float height, out SpriteRenderer sr, Vector2 origin = default,
                                 int order = Layers.Background)
    {
        var sprite = Art.Background(name);
        sr = Art.MakeSprite("Fundo_" + name, sprite, Root, Vector3.zero, order);
        if (sprite == null) return new Rect(origin.x, origin.y, height * 1.5f, height);
        float scale = height / sprite.bounds.size.y;
        float width = sprite.bounds.size.x * scale;
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        sr.transform.position = new Vector3(origin.x + width / 2f, origin.y + height / 2f, 0f);
        return new Rect(origin.x, origin.y, width, height);
    }

    /// <summary>Fundo fixo escalado (sem distorcer) para cobrir toda a area dada.</summary>
    public SpriteRenderer CreateCoverBackground(string name, Rect area, int order)
    {
        var sprite = Art.Background(name);
        var sr = Art.MakeSprite("Fundo_" + name, sprite, Root, new Vector3(area.center.x, area.center.y, 0f), order);
        if (sprite == null) return sr;
        Vector2 size = sprite.bounds.size;
        float s = Mathf.Max(area.width / size.x, area.height / size.y);
        sr.transform.localScale = new Vector3(s, s, 1f);
        return sr;
    }

    // ------------------------------------------------------------------
    // Montagem da fase
    // ------------------------------------------------------------------

    void BuildStage(StageDef def)
    {
        ClearStage();
        Root.name = "Stage_" + def.background;
        StageTitle = def.title;
        theme = GetTheme(def.theme);
        GroundY = DefaultGroundY;
        MinX = 0f;
        MaxX = def.length;
        EnemiesRequired = def.exploration ? GM.enemiesPerStage : 0;

        ArenaRect = new Rect(MaxX - ArenaWidth, GroundY - 1.6f, ArenaWidth, ArenaHeight);
        LevelRect = new Rect(MinX, GroundY - 1.6f, MaxX - MinX, def.exploration ? 14.5f : ArenaHeight);

        // foto em paralaxe: aparece inteira na altura (as laterais extras do
        // arquivo, geradas pelo tools/generate_assets.py, dao a folga para ela
        // deslizar devagar pela fase sem cortar a foto nem deixar bordas)
        ParallaxBackground.Create(def.background, Root, LevelRect, 1f, Layers.Background);
        Atmosphere.Create(def.theme, Root);   // neblina, raios de luz e particulas

        BuildGround();
        CreateWall(MinX - 0.5f);
        CreateWall(MaxX + 0.5f);

        var rng = new System.Random(def.seed);
        building = true;
        if (def.exploration)
        {
            GenerateLevel(rng);
            PlanEnemySpawns();
        }
        else
        {
            BuildFinalArena(rng);
        }
        building = false;
        FlushPendingPoints();
    }

    void BuildGround()
    {
        float width = MaxX - MinX + 40f;
        float cx = (MinX + MaxX) / 2f;
        var top = Art.MakeSprite("ChaoTopo", Art.Get(theme.top), Root, new Vector3(cx, GroundY - 0.5f, 0f), Layers.Ground);
        Tile(top, new Vector2(width, 1f));
        var fill = Art.MakeSprite("ChaoBase", Art.Get(theme.fill), Root, new Vector3(cx, GroundY - 4f, 0f), Layers.Ground);
        Tile(fill, new Vector2(width, 6f));

        var ground = new GameObject("Chao");
        ground.transform.SetParent(Root, false);
        var gcol = ground.AddComponent<BoxCollider2D>();
        gcol.size = new Vector2(width, 4f);
        ground.transform.position = new Vector3(cx, GroundY - 2f, 0f);
        ground.AddComponent<SolidGround>().isFloor = true;
    }

    static void Tile(SpriteRenderer sr, Vector2 size)
    {
        if (sr.sprite == null) return;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
    }

    /// <summary>
    /// Percorre a fase colocando trechos sorteados (plataformas, escadas de
    /// blocos, muros, objetos solidos, torres de caixotes...) separados por
    /// espacos livres onde os inimigos aparecem, e depois a decoracao.
    /// </summary>
    void GenerateLevel(System.Random rng)
    {
        float x = MinX + 9f;
        float end = ArenaRect.xMin - 4f;
        int last = -1;
        while (x < end - 7f)
        {
            int kind;
            do kind = rng.Next(6); while (kind == last);
            last = kind;
            switch (kind)
            {
                case 0: x = ChunkFloating(x, rng); break;
                case 1: x = ChunkStairs(x, rng); break;
                case 2: x = ChunkWall(x, rng); break;
                case 3: x = ChunkSolidProp(x, rng); break;
                case 4: x = ChunkLowPlatforms(x, rng); break;
                default: x = ChunkTower(x, rng); break;
            }
            x += 4.5f + (float)rng.NextDouble() * 3f;
        }

        // maquinas de suco em trechos livres
        PlaceOnFreeGround(MinX + (MaxX - MinX) * 0.33f, 1.6f, SpawnJuice);
        PlaceOnFreeGround(MinX + (MaxX - MinX) * 0.7f, 1.6f, SpawnJuice);
        // alguns pontos soltos no chao
        for (float px = MinX + 14f; px < end; px += 17f)
            if (NearestFree(px, 1f, out float fx, out _)) SpawnPoint(new Vector2(fx, GroundY + 0.6f));

        Decorate(rng, MinX, MaxX);
    }

    // ---- trechos ----

    /// <summary>Plataformas flutuantes subindo em degraus, com pontos em cima.</summary>
    float ChunkFloating(float x, System.Random rng)
    {
        int n = 2 + rng.Next(2);
        float h = 1.9f;
        for (int i = 0; i < n; i++)
        {
            float px = x + 1f + i * 3.1f;
            CreatePlatform(theme.plat, px, GroundY + h);
            SpawnPoint(new Vector2(px, GroundY + h + 0.7f));
            h += 1.5f + (float)rng.NextDouble() * 0.4f;
        }
        return x + n * 3.1f + 1f;
    }

    /// <summary>Escada de blocos solidos (1, 2, 3 de altura) e plataforma no alto.</summary>
    float ChunkStairs(float x, System.Random rng)
    {
        int steps = 2 + rng.Next(2);
        float w = 1.5f;
        for (int i = 0; i < steps; i++)
            CreateBlock(x + i * w, w, 1f + i);
        float topX = x + steps * w + 2f;
        CreatePlatform(theme.plat, topX, GroundY + steps + 1.2f);
        SpawnPoint(new Vector2(topX, GroundY + steps + 1.9f));
        SpawnPoint(new Vector2(x + (steps - 1) * w + w / 2f, GroundY + steps + 0.7f));
        return topX + 1.5f;
    }

    /// <summary>Muro alto com um degrau baixo para ajudar a subir.</summary>
    float ChunkWall(float x, System.Random rng)
    {
        float lw = PlaceProp(theme.low, x + 1f, GroundY);
        float wallH = 2.1f + (float)rng.NextDouble() * 0.3f;
        float wx = x + 1f + lw / 2f + 0.8f;
        CreateBlock(wx, 1.2f, wallH);
        SpawnPoint(new Vector2(wx + 0.6f, GroundY + wallH + 0.7f));
        CreatePlatform(theme.plat, wx + 3.6f, GroundY + wallH + 1.1f);
        SpawnPoint(new Vector2(wx + 3.6f, GroundY + wallH + 1.8f));
        return wx + 5f;
    }

    /// <summary>Objeto solido do tema (jardineira, cacamba, bancada...) com plataforma acima.</summary>
    float ChunkSolidProp(float x, System.Random rng)
    {
        string key = theme.solidProps[rng.Next(theme.solidProps.Length)];
        float w = PlaceProp(key, x + 1.5f, GroundY);
        float px = x + 1.5f + w / 2f + 1.8f;
        CreatePlatform(theme.plat, px, GroundY + 3f);
        SpawnPoint(new Vector2(px, GroundY + 3.7f));
        if (rng.Next(2) == 0)
        {
            string key2 = theme.solidProps[rng.Next(theme.solidProps.Length)];
            float w2 = Art.Get(key2) != null ? Art.Get(key2).bounds.size.x : 1f;
            PlaceProp(key2, px + 1.5f + w2 / 2f, GroundY);
            return px + 1.5f + w2 + 0.5f;
        }
        return px + 1.5f;
    }

    /// <summary>Sequencia de moveis baixos (bancos, mesas com computador...).</summary>
    float ChunkLowPlatforms(float x, System.Random rng)
    {
        int n = 2 + rng.Next(2);
        float cx = x + 1.2f;
        for (int i = 0; i < n; i++)
        {
            float w = PlaceProp(theme.low, cx, GroundY);
            SpawnPoint(new Vector2(cx, GroundY + 1.6f));
            cx += w + 1.2f;
        }
        CreatePlatform(theme.plat, x + (cx - x) / 2f, GroundY + 3.0f);
        return cx;
    }

    /// <summary>Torre de caixotes ou de armarios.</summary>
    float ChunkTower(float x, System.Random rng)
    {
        if (theme.lab)
        {
            float w1 = PlaceProp("Props/cabinet", x + 0.7f, GroundY);
            float sx = x + 0.7f + w1 / 2f + 0.5f;
            float w2 = PlaceProp("Props/server", sx, GroundY);
            SpawnPoint(new Vector2(sx, GroundY + 3f));
            return sx + w2 / 2f + 0.5f;
        }
        // caixotes 1-2-1 (com o do meio empilhado)
        PlaceProp("Props/crate", x + 0.5f, GroundY);
        PlaceProp("Props/crate", x + 1.5f, GroundY);
        PlaceProp("Props/crate", x + 1.5f, GroundY + 1f);
        PlaceProp("Props/crate", x + 2.5f, GroundY);
        SpawnPoint(new Vector2(x + 1.5f, GroundY + 2.7f));
        if (rng.Next(2) == 0)
        {
            PlaceProp("Props/crate", x + 1.5f, GroundY + 2f);
            SpawnPoint(new Vector2(x + 1.5f, GroundY + 3.7f));
        }
        return x + 3.5f;
    }

    /// <summary>Maquina de suco com o brilho do painel iluminado.</summary>
    void SpawnJuice(Vector2 p)
    {
        JuiceMachine.Spawn(p, Root);
        Glow.Add(Root, new Vector3(p.x, p.y + 1.5f, 0f), new Color(1f, 0.75f, 0.6f, 0.3f), 2.4f, Layers.Platform + 2, 0.03f, 0.05f);
    }

    void BuildFinalArena(System.Random rng)
    {
        SpawnJuice(new Vector2(MinX + 1.5f, GroundY));
        SpawnJuice(new Vector2(MaxX - 1.5f, GroundY));
        ContactShadow(MinX + 1.5f, 1.6f, 0.4f);
        ContactShadow(MaxX - 1.5f, 1.6f, 0.4f);
        // banca examinadora assistindo a defesa do TCC, ao fundo
        banca = BancaExaminadora.Spawn(new Vector2((MinX + MaxX) / 2f - 1.5f, GroundY), Root);
        ContactShadow((MinX + MaxX) / 2f - 1.5f, 4.6f, 0.35f);
        // mesas da cantina para desviar dos ataques
        CreatePlatform("Items/platform", MinX + 6f, GroundY + 2.3f);
        CreatePlatform("Items/platform", MaxX - 6f, GroundY + 2.3f);
        CreatePlatform("Items/platform", (MinX + MaxX) / 2f, GroundY + 4.4f);
        Decorate(rng, MinX, MaxX);
    }

    /// <summary>Decoracao de fundo (sem colisao) espalhada pela fase.</summary>
    void Decorate(System.Random rng, float from, float to)
    {
        if (theme.sign != null)
            PlaceDecor(theme.sign, from + 6.5f, GroundY, Layers.DecorFar + 1);
        if (theme.fence)
        {
            var f = Art.MakeSprite("Alambrado", Art.Get("Props/fence"), Root,
                                   new Vector3((from + to) / 2f, GroundY + 0.5f, 0f), Layers.DecorFar - 1);
            Tile(f, new Vector2(to - from + 30f, 1f));
            if (f.sprite != null)  // assenta a base do mosaico (1 unidade de altura) no chao
                f.transform.position = new Vector3((from + to) / 2f, GroundY + f.sprite.pivot.y / f.sprite.rect.height, 0f);
        }
        for (float x = from + 2f; x < to - 1f; x += 3.5f + (float)rng.NextDouble() * 4f)
        {
            string key = theme.far[rng.Next(theme.far.Length)];
            float y = GroundY;
            if (key == "Props/whiteboard" || key == "Props/poster" || key == "Props/ac")
                y = GroundY + 1.8f + (float)rng.NextDouble() * 1.2f;
            PlaceDecor(key, x, y, Layers.DecorFar);
        }
        for (float x = from + 4f; x < to - 1f; x += 5f + (float)rng.NextDouble() * 6f)
        {
            if (!IsFree(x, 0.6f)) continue;
            string key = theme.near[rng.Next(theme.near.Length)];
            var sr = PlaceDecor(key, x, GroundY, Layers.DecorNear);
            sr.flipX = rng.Next(2) == 0;
        }
    }

    // ---- construcao de pecas ----

    /// <summary>Objeto decorativo (sem colisao) com a base em bottomY, qualquer que seja o pivot.</summary>
    SpriteRenderer PlaceDecor(string key, float x, float bottomY, int order)
    {
        var sprite = Art.Get(key);
        var sr = Art.MakeSprite("Decor", sprite, Root, new Vector3(x, bottomY, 0f), order);
        if (sprite != null)
        {
            sr.transform.position = new Vector3(x, bottomY - sprite.bounds.min.y, 0f);
            if (bottomY <= GroundY + 0.01f && key != "Props/fence" && key != "Props/scaffold_leg")
                ContactShadow(x, Mathf.Min(sprite.bounds.size.x * 0.85f, 2.2f), 0.32f);
            AddPropLights(key, sr);
        }
        return sr;
    }

    // ---- iluminacao do cenario ----

    /// <summary>Sombra suave no chao sob um objeto (fica atras dele e sobre o piso).</summary>
    void ContactShadow(float x, float width, float alpha)
    {
        var sr = Art.MakeSprite("SombraContato", Art.Get("Soft/shadow"), Root, new Vector3(x, GroundY - 0.12f, 0f), Layers.Ground + 1);
        if (sr.sprite == null) return;
        float k = width / sr.sprite.bounds.size.x;
        sr.transform.localScale = new Vector3(k, Mathf.Min(k * 1.6f, 1.1f), 1f);
        alpha = Mathf.Min(0.6f, alpha * 1.3f);
        sr.color = new Color(0f, 0f, 0f, alpha);
    }

    /// <summary>Luzes dos objetos: postes, monitores, servidores, bancadas.</summary>
    void AddPropLights(string key, SpriteRenderer sr)
    {
        Bounds b = sr.bounds;
        switch (key)
        {
            case "Props/lamp":
            {
                Vector3 bulb = new Vector3(b.center.x, b.max.y - 14f / Art.PixelsPerUnit, 0f);
                Glow.Add(Root, bulb, new Color(1f, 0.85f, 0.55f, 0.8f), 4f, Layers.DecorFar + 2, 0.08f);
                // cone de luz ate o chao
                var cone = Art.MakeSprite("ConeDeLuz", Art.Get("Soft/ray"), Root, bulb, Layers.DecorFar + 2);
                if (cone.sprite != null)
                {
                    var mat = Art.AdditiveMaterial;
                    if (mat != null) cone.sharedMaterial = mat;
                    float len = bulb.y - GroundY;
                    Vector2 n = cone.sprite.bounds.size;
                    cone.transform.localScale = new Vector3(2.2f / n.x, len / n.y, 1f);
                    cone.transform.position = new Vector3(bulb.x, bulb.y - len / 2f, 0f);
                    cone.color = new Color(1f, 0.86f, 0.6f, 0.24f);
                }
                break;
            }
            case "Props/pcdesk":
                Glow.Add(Root, new Vector3(b.center.x, b.min.y + 1.06f, 0f), new Color(0.45f, 0.75f, 1f, 0.42f), 1.7f, Layers.Platform + 2, 0f, 0.06f, 1.5f);
                break;
            case "Props/server":
                Glow.Add(Root, b.center, new Color(0.4f, 1f, 0.6f, 0.22f), 1.6f, Layers.Platform + 2, 0f, 0.3f, 5f);
                break;
            case "Props/labbench":
                Glow.Add(Root, new Vector3(b.center.x, b.max.y - 0.1f, 0f), new Color(0.6f, 1f, 0.75f, 0.18f), 2.6f, Layers.Platform + 2, 0f, 0.15f, 1.2f);
                break;
        }
    }

    void CreateWall(float x)
    {
        var wall = new GameObject("Parede");
        wall.transform.SetParent(Root, false);
        wall.transform.position = new Vector3(x, GroundY + 15f, 0f);
        var c = wall.AddComponent<BoxCollider2D>();
        c.size = new Vector2(1f, 40f);
        c.sharedMaterial = new PhysicsMaterial2D("WallNoFriction") { friction = 0f };
    }

    /// <summary>Bloco solido de parede (tijolo, concreto, metal) desenhado em mosaico.</summary>
    void CreateBlock(float left, float width, float height)
    {
        var go = new GameObject("Bloco");
        go.transform.SetParent(Root, false);
        go.transform.position = new Vector3(left + width / 2f, GroundY + height / 2f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art.Get(theme.wall);
        sr.sortingOrder = Layers.Platform;
        Tile(sr, new Vector2(width, height));
        var ledge = Art.MakeSprite("Beirada", Art.Get("Props/ledge"), go.transform,
                                   new Vector3(left + width / 2f, GroundY + height - 0.0625f, 0f), Layers.Platform + 1);
        Tile(ledge, new Vector2(width + 0.1f, 0.125f));
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, height);
        col.sharedMaterial = new PhysicsMaterial2D("BlockNoFriction") { friction = 0f };
        go.AddComponent<SolidGround>();
        solids.Add(new Vector2(left, left + width));
        occupied.Add(new Rect(left, GroundY, width, height));
        ContactShadow(left + width / 2f, width + 0.3f, 0.4f);
    }

    /// <summary>Plataforma flutuante atravessavel por baixo, com o topo em topY.</summary>
    void CreatePlatform(string spriteKey, float centerX, float topY)
    {
        var sprite = Art.Get(spriteKey);
        var sr = Art.MakeSprite("Plataforma", sprite, Root, new Vector3(centerX, topY, 0f), Layers.Platform);
        if (sprite != null)
        {
            // alinha o topo do sprite com topY, qualquer que seja o pivot
            sr.transform.position = new Vector3(centerX, topY - sprite.bounds.max.y, 0f);
        }
        float w = sprite != null ? sprite.bounds.size.x : 2f;
        AddOneWay(sr.gameObject, topY, w);
        Occupy(sr);
        if (topY - GroundY < 6f)   // sombra projetada no chao, mais fraca quanto mais alto
            ContactShadow(centerX, w * 0.9f, 0.22f * (1f - (topY - GroundY) / 7f));
        if (theme.scaffoldLegs && spriteKey == "Props/plat_scaffold")
        {
            foreach (float lx in new[] { centerX - w / 2f + 0.2f, centerX + w / 2f - 0.2f })
            {
                var leg = PlaceDecor("Props/scaffold_leg", lx, GroundY, Layers.DecorNear);
                if (leg.sprite != null)
                {
                    float k = (topY - GroundY) / leg.sprite.bounds.size.y;
                    leg.transform.localScale = new Vector3(1f, k, 1f);
                    leg.transform.position = new Vector3(lx, GroundY - leg.sprite.bounds.min.y * k, 0f);
                }
            }
        }
    }

    static void AddOneWay(GameObject go, float topY, float width)
    {
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width - 0.1f, 0.3f);
        // offset em coordenadas locais (o pivot do sprite pode nao estar no topo)
        col.offset = new Vector2(0f, topY - 0.15f - go.transform.position.y);
        col.usedByEffector = true;
        var eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 160f;
        go.AddComponent<SolidGround>();
    }

    /// <summary>
    /// Coloca um objeto do cenario (pivot embaixo) com o centro em x. Objetos
    /// solidos ganham colisao; moveis baixos viram plataformas. Devolve a largura.
    /// </summary>
    float PlaceProp(string key, float x, float bottomY)
    {
        var sprite = Art.Get(key);
        var sr = Art.MakeSprite("Objeto", sprite, Root, new Vector3(x, bottomY, 0f), Layers.Platform);
        if (sprite == null) return 1f;
        Vector2 size = sprite.bounds.size;
        sr.transform.position = new Vector3(x, bottomY - sprite.bounds.min.y, 0f);
        Occupy(sr);
        if (bottomY <= GroundY + 0.01f) ContactShadow(x, size.x * 1.05f, 0.38f);
        AddPropLights(key, sr);
        if (!PropSurface(key, out bool solid, out int inset)) return size.x;
        float topY = bottomY + size.y - inset / Art.PixelsPerUnit;
        if (solid)
        {
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            float h = topY - bottomY;
            col.size = new Vector2(size.x - 0.08f, h);
            col.offset = new Vector2(0f, bottomY + h / 2f - sr.transform.position.y);
            col.sharedMaterial = new PhysicsMaterial2D("PropNoFriction") { friction = 0f };
            sr.gameObject.AddComponent<SolidGround>();
            if (bottomY <= GroundY + 0.01f)
                solids.Add(new Vector2(x - size.x / 2f, x + size.x / 2f));
        }
        else
        {
            AddOneWay(sr.gameObject, topY, size.x);
        }
        return size.x;
    }

    void Occupy(SpriteRenderer sr)
    {
        if (sr.sprite == null) return;
        Bounds b = sr.bounds;
        occupied.Add(new Rect(b.min.x, b.min.y, b.size.x, b.size.y));
    }

    /// <summary>
    /// Cria um ponto; se ele cairia dentro de um objeto, sobe para cima dele.
    /// Durante a montagem da fase so anota a posicao: um objeto colocado
    /// depois (ex.: caixote empilhado) ainda pode ocupar aquele lugar.
    /// </summary>
    public void SpawnPoint(Vector2 pos)
    {
        if (building) { pendingPoints.Add(pos); return; }
        Collectible.Spawn(FreePointPosition(pos), Root);
    }

    void FlushPendingPoints()
    {
        var placed = new List<Vector2>();
        foreach (var raw in pendingPoints)
        {
            Vector2 p = FreePointPosition(raw);
            bool dup = false;
            foreach (var q in placed)
                if ((q - p).sqrMagnitude < 0.8f * 0.8f) { dup = true; break; }
            if (dup) continue;   // dois pontos empurrados para o mesmo lugar
            placed.Add(p);
            Collectible.Spawn(p, Root);
        }
        pendingPoints.Clear();
    }

    Vector2 FreePointPosition(Vector2 p)
    {
        const float r = 0.45f;   // meia largura do selo de ponto, com folga
        for (int pass = 0; pass < 12; pass++)
        {
            bool moved = false;
            foreach (var o in occupied)
            {
                if (p.x > o.xMin - r && p.x < o.xMax + r && p.y > o.yMin - r && p.y < o.yMax + r)
                {
                    p.y = o.yMax + r + 0.15f;
                    moved = true;
                }
            }
            if (!moved) break;
        }
        return p;
    }

    // ------------------------------------------------------------------
    // Chao livre e inimigos
    // ------------------------------------------------------------------

    bool IsFree(float x, float margin)
    {
        foreach (var s in solids)
            if (x > s.x - margin && x < s.y + margin) return false;
        return true;
    }

    /// <summary>Trecho de chao livre (entre obstaculos solidos) que contem x.</summary>
    Vector2 FreeZone(float x)
    {
        float left = MinX, right = MaxX;
        foreach (var s in solids)
        {
            if (s.y <= x && s.y > left) left = s.y;
            if (s.x >= x && s.x < right) right = s.x;
        }
        return new Vector2(left, right);
    }

    /// <summary>Procura, perto de x, um trecho livre com pelo menos minWidth.</summary>
    bool NearestFree(float x, float minWidth, out float fx, out Vector2 zone)
    {
        for (float d = 0f; d < 30f; d += 0.5f)
        {
            for (int k = 0; k < 2; k++)
            {
                float c = k == 0 ? x + d : x - d;
                if (c < MinX + 1f || c > MaxX - 1f || !IsFree(c, 0.3f)) continue;
                var z = FreeZone(c);
                if (z.y - z.x < minWidth) continue;
                fx = Mathf.Clamp(c, z.x + minWidth / 2f, z.y - minWidth / 2f);
                zone = z;
                return true;
            }
        }
        fx = x;
        zone = new Vector2(MinX, MaxX);
        return false;
    }

    void PlaceOnFreeGround(float x, float minWidth, System.Action<Vector2> place)
    {
        if (NearestFree(x, minWidth, out float fx, out _))
        {
            place(new Vector2(fx, GroundY));
            ContactShadow(fx, 1.6f, 0.4f);
            solids.Add(new Vector2(fx - 0.6f, fx + 0.6f)); // nao empilhar coisas no mesmo lugar
            occupied.Add(new Rect(fx - 0.7f, GroundY, 1.4f, 2f));
        }
    }

    void PlanEnemySpawns()
    {
        float from = MinX + 10f, to = ArenaRect.xMin - 3f;
        for (int i = 0; i < EnemiesRequired; i++)
            spawnXs.Add(Mathf.Lerp(from, to, EnemiesRequired == 1 ? 0f : i / (float)(EnemiesRequired - 1)));
    }

    void UpdateSpawning()
    {
        alive.RemoveAll(e => e == null || !e.IsAlive);
        if (spawned >= EnemiesRequired || alive.Count >= MaxEnemiesAlive) return;
        spawnCooldown -= Time.deltaTime;
        if (spawnCooldown > 0f) return;

        var player = GM.Player;
        float px = player.transform.position.x;
        float sx = spawnXs[spawned];
        bool reachable = sx < px + 11f || px > ArenaRect.xMin - 8f;
        if (!reachable) return;

        // nao cair em cima do jogador
        if (Mathf.Abs(sx - px) < 3f) sx = px + (px + 5f < ArenaRect.xMin - 1f ? 5f : -5f);
        NearestFree(sx, 2.5f, out sx, out Vector2 zone);
        spawnCooldown = 0.7f;
        var key = current.enemies[spawned % current.enemies.Length];
        var e = EnemyController.Spawn(key, new Vector2(sx, GroundY), true, Root);
        e.SetBounds(zone.x, zone.y);
        e.Died += OnEnemyDied;
        alive.Add(e);
        spawned++;
    }

    void OnEnemyDied(EnemyBase e)
    {
        StageKills++;
        GM.UI.SetKills(StageKills, EnemiesRequired);
    }

    void KillAllEnemies()
    {
        if (Root == null) return;
        foreach (var e in Root.GetComponentsInChildren<EnemyController>())
            if (e.IsAlive) e.TakeDamage(999, e.transform.position + Vector3.up);
        foreach (var p in Root.GetComponentsInChildren<Projectile>())
            Destroy(p.gameObject);
    }
}

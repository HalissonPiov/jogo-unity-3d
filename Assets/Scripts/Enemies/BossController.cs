using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Configuracao de um chefe (intermediario ou TCC).</summary>
public class BossDef
{
    public string displayName;
    public string spritePrefix;   // ex.: "Bosses/boss1_"
    public int hp = 30;
    public float scale = 2f;
    public float speed = 2.5f;
    public int contactDamage = 2;
    public int projectileDamage = 1;
    public string projectile = "Projectiles/zero";
    public string[] patterns = { "walk", "dash", "shoot", "jump" };
    public string[] minions = { };
    public bool isFinal;
}

/// <summary>
/// Chefe controlado por uma maquina de estados simples em corrotina: escolhe
/// um padrao de ataque, executa, descansa e repete. Abaixo de 50% de vida
/// entra na fase 2 (mais rapido e com mais projeteis).
/// Padroes: walk, dash (investida), jump (salto com onda de choque),
/// shoot (leque de projeteis), rain (chuva de provas) e summon (invoca inimigos).
/// </summary>
public class BossController : EnemyBase
{
    public BossDef Def { get; private set; }
    public bool Phase2 => Hp <= maxHp / 2;
    public bool Busy { get; private set; }

    Sprite[] idleF, attackF, hurtF;
    float groundY;
    readonly List<EnemyController> minionsAlive = new List<EnemyController>();
    string lastPattern;

    public static BossController Spawn(BossDef def, Vector2 groundPos, Transform parent)
    {
        var sr = Art.MakeSprite("Boss_" + def.displayName, Art.Get(def.spritePrefix + "idle0"), parent,
                                new Vector3(groundPos.x, groundPos.y + 10f, 0), Layers.Boss);
        var b = sr.gameObject.AddComponent<BossController>();
        b.Init(def, groundPos);
        BlobShadow.Attach(b, def.isFinal ? 2.8f : 1.8f, 0.5f);
        return b;
    }

    void Init(BossDef def, Vector2 groundPos)
    {
        Def = def;
        maxHp = def.hp;
        contactDamage = def.contactDamage;
        contactHeightFraction = def.isFinal ? 0.45f : 0.55f;   // pular por cima nao machuca
        transform.localScale = Vector3.one * def.scale;
        if (def.isFinal) SetupBody(new Vector2(1.6f, 2.0f), new Vector2(0f, 1.15f));
        else SetupBody(new Vector2(1.25f, 1.45f), new Vector2(0f, 0.85f));
        groundY = groundPos.y;
        idleF = Art.List(def.spritePrefix + "idle0", def.spritePrefix + "idle1");
        attackF = Art.List(def.spritePrefix + "attack");
        hurtF = Art.List(def.spritePrefix + "hurt");
        anim.Play(idleF, 3f);
        Busy = true;
        StartCoroutine(Brain());
    }

    // ------------------------------------------------------------------
    // utilitarios de tempo que respeitam pausa / game over
    // ------------------------------------------------------------------

    static bool Running => GameManager.I != null && GameManager.I.IsPlaying;

    IEnumerator Wait(float t)
    {
        while (t > 0f)
        {
            if (Running) t -= Time.deltaTime;
            yield return null;
        }
    }

    void Update()
    {
        if (!IsAlive || !Running) return;
        if (hurtTimer > 0f) hurtTimer -= Time.deltaTime;
        ContactDamage();
        minionsAlive.RemoveAll(m => m == null || !m.IsAlive);
    }

    void Face(float dir)
    {
        if (dir != 0) anim.SetFacingLeft(dir < 0);
    }

    float ClampX(float x) => Mathf.Clamp(x, Stage.MinX + 1.5f, Stage.MaxX - 1.5f);

    // ------------------------------------------------------------------
    // Cerebro
    // ------------------------------------------------------------------

    IEnumerator Brain()
    {
        // entrada: cai do ceu
        var gm = GameManager.I;
        while (transform.position.y > groundY)
        {
            if (Running) transform.position += Vector3.down * 12f * Time.deltaTime;
            yield return null;
        }
        transform.position = new Vector3(transform.position.x, groundY, 0);
        gm.Cam.Shake(0.4f, 0.35f);
        gm.Audio.Play("boss_roar");
        FX.Burst(transform.position, new Color(0.9f, 0.85f, 0.7f), 30, 7f, 0.2f, 0.7f, 2f);
        yield return Wait(1.0f);
        Busy = false;

        while (IsAlive)
        {
            string p = PickPattern();
            lastPattern = p;
            Busy = true;
            switch (p)
            {
                case "walk": yield return Walk(); break;
                case "dash": yield return Dash(); break;
                case "jump": yield return Jump(); break;
                case "shoot": yield return Shoot(); break;
                case "rain": yield return Rain(); break;
                case "summon": yield return Summon(); break;
            }
            Busy = false;
            anim.Play(idleF, Phase2 ? 5f : 3f);
            yield return Wait(Phase2 ? 0.55f : 0.95f);
        }
    }

    string PickPattern()
    {
        var options = new List<string>(Def.patterns);
        if (options.Count > 1) options.Remove(lastPattern);
        if (minionsAlive.Count >= 2) options.Remove("summon");
        if (options.Count == 0) return "walk";
        return options[Random.Range(0, options.Count)];
    }

    IEnumerator Telegraph(float t)
    {
        anim.Play(attackF, 1f);
        Vector3 basePos = transform.position;
        while (t > 0f)
        {
            if (Running)
            {
                t -= Time.deltaTime;
                transform.position = basePos + new Vector3(Mathf.Sin(Time.time * 70f) * 0.06f, 0, 0);
            }
            yield return null;
        }
        transform.position = basePos;
    }

    IEnumerator Walk()
    {
        float t = 1.6f;
        anim.Play(idleF, 6f);
        while (t > 0f && IsAlive)
        {
            if (Running)
            {
                t -= Time.deltaTime;
                float dir = DirToPlayer();
                Face(dir);
                if (DistToPlayer() > 1.0f)
                {
                    var pos = transform.position;
                    pos.x = ClampX(pos.x + dir * Def.speed * (Phase2 ? 1.4f : 1f) * Time.deltaTime);
                    transform.position = pos;
                }
            }
            yield return null;
        }
    }

    IEnumerator Dash()
    {
        float dir = DirToPlayer();
        Face(dir);
        yield return Telegraph(Phase2 ? 0.4f : 0.65f);
        GameManager.I.Audio.Play("whoosh");
        float speed = Phase2 ? 14f : 10.5f;
        float traveled = 0f;
        while (IsAlive && traveled < 16f)
        {
            if (Running)
            {
                float step = speed * Time.deltaTime;
                var pos = transform.position;
                float nx = ClampX(pos.x + dir * step);
                traveled += Mathf.Abs(nx - pos.x);
                bool hitWall = Mathf.Approximately(nx, pos.x);
                pos.x = nx;
                transform.position = pos;
                if (Random.value < 0.3f) FX.Burst(transform.position, new Color(0.8f, 0.75f, 0.6f), 2, 1.5f, 0.12f, 0.3f, 0.5f);
                if (hitWall) break;
            }
            yield return null;
        }
        GameManager.I.Cam.Shake(0.15f, 0.15f);
    }

    IEnumerator Jump()
    {
        var p = Player;
        yield return Telegraph(0.35f);
        float startX = transform.position.x;
        float targetX = ClampX(p != null ? p.transform.position.x : startX);
        float dur = 0.9f;
        float h = 5f;
        float t = 0f;
        GameManager.I.Audio.Play("jump", 0.8f);
        while (t < dur && IsAlive)
        {
            if (Running)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                transform.position = new Vector3(Mathf.Lerp(startX, targetX, k), groundY + 4f * h * k * (1f - k), 0);
            }
            yield return null;
        }
        transform.position = new Vector3(targetX, groundY, 0);
        var gm = GameManager.I;
        gm.Cam.Shake(0.35f, 0.3f);
        gm.Audio.Play("boss_hit");
        FX.Burst(transform.position, new Color(0.9f, 0.8f, 0.6f), 24, 6f, 0.18f, 0.6f, 2f);
        var wave = Art.List("FX/shockwave");
        float ws = Phase2 ? 9f : 7f;
        Projectile.Spawn(wave, new Vector2(targetX, groundY + 0.25f), new Vector2(ws, 0), false, Def.projectileDamage, 0.45f, 0f, 2.5f);
        Projectile.Spawn(wave, new Vector2(targetX, groundY + 0.25f), new Vector2(-ws, 0), false, Def.projectileDamage, 0.45f, 0f, 2.5f);
        yield return Wait(0.3f);
    }

    IEnumerator Shoot()
    {
        int volleys = Phase2 ? 4 : 3;
        int count = Phase2 ? 5 : 3;
        var frames = Art.List(Def.projectile);
        for (int v = 0; v < volleys && IsAlive; v++)
        {
            Face(DirToPlayer());
            yield return Telegraph(0.3f);
            var p = Player;
            if (p == null) yield break;
            Vector2 from = (Vector2)col.bounds.center + Vector2.up * 0.3f;
            Vector2 baseDir = (p.AimPoint - from).normalized;
            float baseAng = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float ang = baseAng + (i - (count - 1) / 2f) * 13f;
                Vector2 dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                Projectile.Spawn(frames, from, dir * 7f, false, Def.projectileDamage, 0.3f, 0f, 4f, false, 8f, 180f);
            }
            GameManager.I.Audio.Play("shoot", 0.7f, 0.1f);
            anim.Play(idleF, 3f);
            yield return Wait(0.35f);
        }
    }

    IEnumerator Rain()
    {
        yield return Telegraph(0.5f);
        GameManager.I.Audio.Play("boss_roar", 0.6f);
        int n = Phase2 ? 12 : 8;
        var frames = Art.List(Def.isFinal ? "Projectiles/zero" : "Projectiles/paperball");
        for (int i = 0; i < n && IsAlive; i++)
        {
            var p = Player;
            float x = ClampX((p != null ? p.transform.position.x : transform.position.x) + Random.Range(-4f, 4f));
            FX.Sparkle(new Vector3(x, groundY + 0.3f), new Color(1f, 0.3f, 0.3f), 4, 1f);
            Projectile.Spawn(frames, new Vector2(x, groundY + 13f), new Vector2(0f, -8f), false,
                             Def.projectileDamage, 0.3f, 4f, 4f, false, 8f, 90f);
            yield return Wait(0.22f);
        }
        yield return Wait(0.5f);
    }

    IEnumerator Summon()
    {
        if (Def.minions == null || Def.minions.Length == 0) yield break;
        yield return Telegraph(0.6f);
        GameManager.I.Audio.Play("boss_roar", 0.7f);
        for (int i = 0; i < 2; i++)
        {
            float x = ClampX(transform.position.x + (i == 0 ? -3f : 3f));
            var e = EnemyController.Spawn(Def.minions[Random.Range(0, Def.minions.Length)], new Vector2(x, groundY),
                                          false, Stage.Root);
            minionsAlive.Add(e);
        }
        yield return Wait(0.4f);
    }

    // ------------------------------------------------------------------
    // Dano e derrota
    // ------------------------------------------------------------------

    public override void TakeDamage(int amount, Vector2 from)
    {
        bool wasPhase2 = Phase2;
        base.TakeDamage(amount, from);
        GameManager.I.Audio.Play("boss_hit", 0.5f, 0.1f);
        if (IsAlive && !wasPhase2 && Phase2)
        {
            baseColor = new Color(1f, 0.82f, 0.82f);
            GameManager.I.Audio.Play("boss_roar");
            FX.FloatText(col.bounds.center + Vector3.up * 2f, "FURIOSO!", new Color(1f, 0.3f, 0.3f), 1.2f);
        }
    }

    protected override void OnHurt(Vector2 from)
    {
        hurtTimer = 0.15f;
        if (!Busy) anim.Play(hurtF, 1f);
    }

    protected override void Die()
    {
        StopAllCoroutines();
        sr.color = Color.white;
        baseColor = Color.white;
        var gm = GameManager.I;
        gm.Audio.Play("enemy_die");
        gm.Audio.Play("boss_roar", 0.7f);
        gm.Cam.Shake(0.5f, 0.4f);
        gm.RegisterKill();
        anim.Play(Def.isFinal ? Art.List(Def.spritePrefix + "dead") : hurtF, 1f);
        transform.position = new Vector3(transform.position.x, groundY, 0);
        foreach (var m in minionsAlive)
            if (m != null && m.IsAlive) m.TakeDamage(999, transform.position);
        RaiseDied();
    }

    /// <summary>Animacao de destruicao final do chefe (papel picado).</summary>
    public IEnumerator Crumble()
    {
        float t = 0f;
        Vector3 s0 = transform.localScale;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            transform.position += new Vector3(Mathf.Sin(t * 80f) * 0.03f, 0, 0);
            if (Random.value < 0.4f)
                FX.Burst((Vector3)Random.insideUnitCircle * 1.2f + sr.bounds.center, new Color(0.95f, 0.93f, 0.85f), 6, 4f);
            yield return null;
        }
        GameManager.I.Audio.Play("enemy_die");
        FX.Burst(sr.bounds.center, new Color(0.95f, 0.93f, 0.85f), 60, 9f, 0.22f, 1.2f, 1.5f);
        t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            transform.localScale = s0 * (1f - t / 0.3f);
            yield return null;
        }
        Destroy(gameObject);
    }

    /// <summary>TCC: ressuscita como "fantasma" para a batalha de danca.</summary>
    public IEnumerator ReviveAsGhost()
    {
        var gm = GameManager.I;
        yield return new WaitForSeconds(1.2f);
        gm.Audio.Play("revive");
        float t = 0f;
        Vector3 basePos = transform.position;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            transform.position = basePos + new Vector3(Mathf.Sin(t * 50f) * 0.05f, t * 0.6f, 0);
            if (Random.value < 0.5f) FX.Sparkle(sr.bounds.center + (Vector3)Random.insideUnitCircle * 1.5f, new Color(0.8f, 0.4f, 1f), 2, 1.5f);
            yield return null;
        }
        anim.Play(Art.Frames(Def.spritePrefix + "ghost", 2), 3f);
        FX.Burst(sr.bounds.center, new Color(0.75f, 0.4f, 1f), 40, 7f, 0.2f, 0.9f, 0f);
        gm.Cam.Shake(0.4f, 0.3f);
        transform.position = basePos;
    }

    public void Dance(bool on)
    {
        if (on) anim.Play(Art.Frames(Def.spritePrefix + "dance", 2), 4f);
        else anim.Play(Art.Frames(Def.spritePrefix + "ghost", 2), 3f);
    }

    public void ShowHurt()
    {
        StartCoroutine(HurtBlink());
    }

    IEnumerator HurtBlink()
    {
        sr.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.12f);
        sr.color = Color.white;
    }
}

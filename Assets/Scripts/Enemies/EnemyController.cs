using System.Collections;
using UnityEngine;

/// <summary>
/// Inimigo comum: uma folha de papel com o nome de um componente curricular.
/// Comportamentos simples (sem IA complexa):
///  Walker  - patrulha e, ao ver o jogador, persegue e da uma investida;
///  Hopper  - pula em direcao ao jogador;
///  Shooter - mantem distancia e atira (integrais, raios, interrogacoes).
/// </summary>
public class EnemyController : EnemyBase
{
    public enum Behavior { Walker, Hopper, Shooter }

    public struct EnemyType
    {
        public string key;
        public string displayName;
        public Behavior behavior;
        public string projectile;
        public float speed;
        public int hp;
        public Color tint;
    }

    /// <summary>Catalogo dos componentes curriculares usados como inimigos.</summary>
    public static EnemyType GetEnemyType(string key)
    {
        switch (key)
        {
            case "aeds1": return new EnemyType { key = key, displayName = "AEDs I", behavior = Behavior.Walker, speed = 1.8f, hp = 4, tint = new Color(0.26f, 0.53f, 0.96f) };
            case "calculo1": return new EnemyType { key = key, displayName = "Cálculo I", behavior = Behavior.Shooter, projectile = "Projectiles/integral", speed = 1.4f, hp = 4, tint = new Color(0.9f, 0.31f, 0.27f) };
            case "ftc": return new EnemyType { key = key, displayName = "FTC", behavior = Behavior.Hopper, speed = 2.6f, hp = 4, tint = new Color(0.59f, 0.35f, 0.82f) };
            case "eletromag": return new EnemyType { key = key, displayName = "Eletromagnetismo", behavior = Behavior.Shooter, projectile = "Projectiles/bolt", speed = 1.4f, hp = 5, tint = new Color(0.96f, 0.67f, 0.16f) };
            case "paa": return new EnemyType { key = key, displayName = "PAA", behavior = Behavior.Walker, speed = 2.3f, hp = 5, tint = new Color(0.16f, 0.67f, 0.43f) };
            case "discreta": return new EnemyType { key = key, displayName = "Discreta", behavior = Behavior.Hopper, speed = 2.4f, hp = 4, tint = new Color(0.86f, 0.35f, 0.67f) };
            case "eletronica": return new EnemyType { key = key, displayName = "Eletrônica", behavior = Behavior.Walker, speed = 2.6f, hp = 5, tint = new Color(0.24f, 0.75f, 0.78f) };
            default: return new EnemyType { key = "aeds1", displayName = key, behavior = Behavior.Walker, speed = 1.8f, hp = 4, tint = Color.white };
        }
    }

    public bool CountsForStage { get; private set; }
    public EnemyType Type { get; private set; }

    Sprite[] walk, attackF, hurtF;
    float groundY;
    float homeX;
    float patrolDir = 1f;
    float vy;
    bool airborne;
    bool spawning = true;
    float attackCooldown;
    float stateTimer;
    float dashDir;
    float aggroRange = 8f;
    // trecho de chao livre entre obstaculos solidos (definido pelo StageManager)
    float minBound = float.NegativeInfinity, maxBound = float.PositiveInfinity;
    enum State { Patrol, Chase, Windup, Dash, Recover }
    State state;

    public static EnemyController Spawn(string key, Vector2 groundPos, bool countsForStage, Transform parent)
    {
        var t = GetEnemyType(key);
        var sr = Art.MakeSprite("Enemy_" + key, Art.Get("Enemies/" + key + "_walk0"), parent,
                                new Vector3(groundPos.x, groundPos.y + 7f, 0), Layers.Enemy);
        var e = sr.gameObject.AddComponent<EnemyController>();
        BlobShadow.Attach(e, 0.95f);
        e.Init(t, groundPos, countsForStage);
        return e;
    }

    void Init(EnemyType t, Vector2 groundPos, bool counts)
    {
        Type = t;
        maxHp = t.hp;
        contactDamage = 1;
        CountsForStage = counts;
        SetupBody(new Vector2(0.85f, 1.05f), new Vector2(0f, 0.65f));
        groundY = groundPos.y;
        homeX = groundPos.x;
        string p = "Enemies/" + t.key + "_";
        walk = Art.List(p + "walk0", p + "walk1");
        attackF = Art.List(p + "attack");
        hurtF = Art.List(p + "hurt");
        anim.Play(walk, 4f);
        attackCooldown = Random.Range(0.8f, 2f);
        patrolDir = Random.value < 0.5f ? -1f : 1f;
        StartCoroutine(FallIn());
    }

    IEnumerator FallIn()
    {
        // papel caindo do ceu balancando
        float t = 0f;
        Vector3 start = transform.position;
        while (transform.position.y > groundY)
        {
            t += Time.deltaTime;
            float y = transform.position.y - Time.deltaTime * 6f;
            transform.position = new Vector3(start.x + Mathf.Sin(t * 6f) * 0.4f, Mathf.Max(groundY, y), 0f);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 15f);
            yield return null;
        }
        transform.rotation = Quaternion.identity;
        transform.position = new Vector3(start.x, groundY, 0f);
        FX.Burst(transform.position, new Color(0.9f, 0.9f, 0.85f), 6, 2f, 0.1f, 0.3f);
        spawning = false;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!IsAlive || spawning || gm == null) return;
        if (!gm.IsPlaying) return;

        float dt = Time.deltaTime;
        attackCooldown -= dt;
        if (hurtTimer > 0f) hurtTimer -= dt;

        switch (Type.behavior)
        {
            case Behavior.Walker: UpdateWalker(dt); break;
            case Behavior.Hopper: UpdateHopper(dt); break;
            case Behavior.Shooter: UpdateShooter(dt); break;
        }

        // gravidade simples para pulos
        if (airborne)
        {
            vy -= 25f * dt;
            var pos = transform.position;
            pos.y += vy * dt;
            if (pos.y <= groundY)
            {
                pos.y = groundY;
                airborne = false;
                vy = 0f;
            }
            transform.position = pos;
        }

        ClampToStage();
        ContactDamage();

        if (hurtTimer > 0f) anim.Play(hurtF, 1f);
        else if (state == State.Windup || state == State.Dash || airborne) anim.Play(attackF, 1f);
        else anim.Play(walk, state == State.Chase ? 7f : 4f);
    }

    void Move(float dir, float speed)
    {
        transform.position += Vector3.right * dir * speed * Time.deltaTime;
        if (dir != 0) anim.SetFacingLeft(dir < 0);
    }

    /// <summary>Limita o inimigo ao trecho de chao entre dois obstaculos.</summary>
    public void SetBounds(float min, float max)
    {
        minBound = min;
        maxBound = max;
        homeX = Mathf.Clamp(homeX, min + 1f, max - 1f);
    }

    void Patrol()
    {
        Move(patrolDir, Type.speed * 0.5f);
        if (transform.position.x > Mathf.Min(homeX + 2f, maxBound - 0.6f)) patrolDir = -1f;
        if (transform.position.x < Mathf.Max(homeX - 2f, minBound + 0.6f)) patrolDir = 1f;
    }

    void UpdateWalker(float dt)
    {
        float dist = DistToPlayer();
        switch (state)
        {
            case State.Patrol:
                Patrol();
                if (dist < aggroRange) state = State.Chase;
                break;
            case State.Chase:
                if (hurtTimer <= 0f) Move(DirToPlayer(), Type.speed);
                if (dist < 1.8f && attackCooldown <= 0f)
                {
                    state = State.Windup;
                    stateTimer = 0.4f;
                    dashDir = DirToPlayer();
                    anim.SetFacingLeft(dashDir < 0);
                }
                if (dist > aggroRange * 1.5f) state = State.Patrol;
                break;
            case State.Windup:
                stateTimer -= dt;
                transform.position += new Vector3(Mathf.Sin(Time.time * 60f) * 0.01f, 0f, 0f);
                if (stateTimer <= 0f) { state = State.Dash; stateTimer = 0.22f; }
                break;
            case State.Dash:
                stateTimer -= dt;
                Move(dashDir, 7f);
                if (stateTimer <= 0f) { state = State.Recover; stateTimer = 0.5f; attackCooldown = Random.Range(1.2f, 2f); }
                break;
            case State.Recover:
                stateTimer -= dt;
                if (stateTimer <= 0f) state = State.Chase;
                break;
        }
    }

    void UpdateHopper(float dt)
    {
        float dist = DistToPlayer();
        if (dist > aggroRange)
        {
            if (!airborne) Patrol();
            else Move(patrolDir, Type.speed * 0.5f);
            return;
        }
        if (airborne)
        {
            Move(dashDir, Type.speed);
            return;
        }
        if (attackCooldown <= 0f)
        {
            dashDir = DirToPlayer();
            anim.SetFacingLeft(dashDir < 0);
            airborne = true;
            vy = Random.Range(8f, 10.5f);
            attackCooldown = Random.Range(1.0f, 1.6f);
        }
    }

    void UpdateShooter(float dt)
    {
        float dist = DistToPlayer();
        float dir = DirToPlayer();
        if (dist > aggroRange) { Patrol(); return; }
        anim.SetFacingLeft(dir < 0);
        // mantem distancia de 4 a 6 unidades
        if (dist < 3.5f) Move(-dir, Type.speed);
        else if (dist > 6f) Move(dir, Type.speed);
        anim.SetFacingLeft(dir < 0);

        if (attackCooldown <= 0f && state != State.Windup)
        {
            state = State.Windup;
            stateTimer = 0.45f;
        }
        if (state == State.Windup)
        {
            stateTimer -= dt;
            if (stateTimer <= 0f)
            {
                state = State.Chase;
                attackCooldown = Random.Range(1.8f, 2.6f);
                Shoot(dir);
            }
        }
    }

    void Shoot(float dir)
    {
        var p = Player;
        if (p == null) return;
        Vector2 from = (Vector2)transform.position + new Vector2(dir * 0.5f, 0.8f);
        Vector2 to = p.AimPoint;
        Vector2 v = (to - from).normalized * 6f;
        Projectile.Spawn(Art.List(Type.projectile), from, v, false, 1, 0.25f, 0f, 3f);
        GameManager.I.Audio.Play("shoot", 0.4f, 0.2f);
    }

    void ClampToStage()
    {
        var pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, Mathf.Max(Stage.MinX + 0.5f, minBound + 0.4f),
                                   Mathf.Min(Stage.MaxX - 0.5f, maxBound - 0.4f));
        transform.position = pos;
    }

    protected override void OnHurt(Vector2 from)
    {
        hurtTimer = 0.25f;
        float dir = Mathf.Sign(transform.position.x - from.x);
        transform.position += Vector3.right * dir * 0.35f;
        if (state == State.Windup) state = State.Chase;
    }

    protected override void Die()
    {
        StartCoroutine(DieRoutine());
    }

    IEnumerator DieRoutine()
    {
        var gm = GameManager.I;
        gm.Audio.Play("enemy_die", 0.8f);
        gm.RegisterKill();
        anim.Play(hurtF, 1f);
        FX.Burst(sr.bounds.center, new Color(0.95f, 0.93f, 0.85f), 18, 5f, 0.16f, 0.6f, 1.5f);
        FX.Burst(sr.bounds.center, Type.tint, 8, 4f, 0.14f, 0.5f, 1.5f);
        RaiseDied();
        if (Random.value < 0.25f && CountsForStage) Stage.SpawnPoint(new Vector2(transform.position.x, groundY + 0.6f));
        // "amassa" o papel
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = 1f - t / 0.35f;
            transform.localScale = new Vector3(k, k * 0.8f + 0.2f * k, 1f);
            transform.Rotate(0, 0, 720f * Time.deltaTime);
            yield return null;
        }
        Destroy(gameObject);
    }
}

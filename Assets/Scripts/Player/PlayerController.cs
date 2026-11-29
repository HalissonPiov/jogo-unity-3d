using UnityEngine;

/// <summary>
/// Movimentacao do personagem principal: andar (A/D), pular (Espaco/W) com
/// "coyote time" e pulo variavel, pulo duplo (apertar de novo no ar), agachar
/// (S/seta para baixo: o colisor encolhe e os tiros passam por cima),
/// deteccao de chao, direcao do olhar e escolha da animacao.
/// Usa Rigidbody2D dinamico + BoxCollider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento")]
    public float moveSpeed = 5.5f;
    public float jumpVelocity = 13.5f;
    public float gravityScale = 3.2f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;
    [Tooltip("Pulos extras no ar (1 = pulo duplo).")]
    public int airJumps = 1;
    public float doubleJumpVelocity = 12f;

    static readonly Vector2 StandSize = new Vector2(0.7f, 1.55f), StandOffset = new Vector2(0f, 0.8f);
    static readonly Vector2 CrouchSize = new Vector2(0.7f, 0.8f), CrouchOffset = new Vector2(0f, 0.42f);

    public float SpeedMultiplier { get; set; } = 1f;
    public bool ControlEnabled { get; set; } = true;
    public int Facing { get; private set; } = 1;
    public bool Grounded { get; private set; }
    public Bounds Bounds => col.bounds;
    public Vector2 Center => col.bounds.center;
    /// <summary>Altura do peito em pe: inimigos miram aqui, entao agachar desvia dos tiros.</summary>
    public Vector2 AimPoint => (Vector2)transform.position + Vector2.up * 1.35f;
    public bool Crouching { get; private set; }
    public string CharacterId { get; private set; }

    public PlayerHealth Health { get; private set; }
    public PlayerCombat Combat { get; private set; }

    Rigidbody2D rb;
    BoxCollider2D col;
    SpriteRenderer sr;
    SpriteAnimator anim;

    Sprite[] idle, run, jump, fall, dance, hurt, crouch, shake;
    Sprite[] actionFrames;
    float actionTimer;
    float knockTimer;
    float coyoteTimer, bufferTimer;
    float stepTimer;
    float inputX;
    bool forceDance;
    bool celebrating;      // rebolando ao vencer uma fase
    bool freshJump;        // apertou pular neste quadro (para o pulo duplo)
    int airJumpsLeft;

    public static PlayerController Create(string characterId, int maxHealth)
    {
        var go = new GameObject("Player");
        var pc = go.AddComponent<PlayerController>();
        pc.Setup(characterId, maxHealth);
        BlobShadow.Attach(pc, 0.95f);
        return pc;
    }

    void Setup(string characterId, int maxHealth)
    {
        CharacterId = characterId;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = gameObject.AddComponent<SpriteAnimator>();

        rb.gravityScale = gravityScale;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        col.size = StandSize;
        col.offset = StandOffset;
        col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

        sr.sortingOrder = Layers.Player;

        string p = "Player/" + characterId + "_";
        idle = Art.List(p + "idle0", p + "idle1");
        run = Art.List(p + "run0", p + "run1", p + "run2", p + "run3");
        jump = Art.List(p + "jump");
        fall = Art.List(p + "fall");
        dance = Art.List(p + "dance0", p + "dance1");
        hurt = Art.List(p + "hurt");
        crouch = Art.List(p + "crouch");
        shake = Art.List(p + "shake0", p + "shake1", p + "shake2", p + "shake3");
        anim.Play(idle, 2f);

        Health = gameObject.AddComponent<PlayerHealth>();
        Health.Init(maxHealth);
        Combat = gameObject.AddComponent<PlayerCombat>();
        Combat.Init(characterId);
    }

    void Update()
    {
        var gm = GameManager.I;
        bool canAct = ControlEnabled && gm != null && gm.IsPlaying && Health.IsAlive;

        inputX = canAct ? GameInput.Horizontal : 0f;
        if (canAct && GameInput.JumpDown) { bufferTimer = jumpBufferTime; freshJump = true; }
        else bufferTimer -= Time.deltaTime;

        // agachar: so no chao; parado, com o colisor mais baixo
        SetCrouch(canAct && Grounded && GameInput.CrouchHeld && bufferTimer <= 0f);
        if (Crouching) inputX = 0f;
        if (Crouching && canAct)
        {
            float h = GameInput.Horizontal;
            if (h != 0) Facing = h > 0 ? 1 : -1;   // pode virar para mirar agachado
        }

        // pulo variavel: soltar o botao corta a subida
        if (canAct && !GameInput.JumpHeld && rb.GetVelocity().y > 0f && !Grounded)
        {
            var v = rb.GetVelocity();
            rb.SetVelocity(new Vector2(v.x, v.y * 0.9f));
        }

        if (inputX != 0 && knockTimer <= 0f) Facing = inputX > 0 ? 1 : -1;
        sr.flipX = Facing < 0;

        if (actionTimer > 0f) actionTimer -= Time.deltaTime;
        if (knockTimer > 0f) knockTimer -= Time.deltaTime;

        UpdateAnimation();

        // passos
        if (Grounded && Mathf.Abs(inputX) > 0.1f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = 0.28f;
                gm?.Audio.Play("step", 0.35f, 0.15f);
            }
        }
    }

    void FixedUpdate()
    {
        CheckGround();
        if (Grounded) coyoteTimer = coyoteTime;
        else coyoteTimer -= Time.fixedDeltaTime;

        Vector2 v = rb.GetVelocity();
        if (knockTimer <= 0f)
            v.x = inputX * moveSpeed * SpeedMultiplier;

        if (Grounded) airJumpsLeft = airJumps;
        if (bufferTimer > 0f && coyoteTimer > 0f)
        {
            SetCrouch(false);
            v.y = jumpVelocity;
            bufferTimer = 0f;
            coyoteTimer = 0f;
            Grounded = false;
            GameManager.I?.Audio.Play("jump", 0.6f);
        }
        else if (freshJump && bufferTimer > 0f && !Grounded && airJumpsLeft > 0)
        {
            // pulo duplo: so com um aperto novo no ar (o buffer normal fica para o pouso)
            airJumpsLeft--;
            v.y = doubleJumpVelocity;
            bufferTimer = 0f;
            GameManager.I?.Audio.Play("jump", 0.6f, 0.15f);
            FX.Burst(new Vector3(col.bounds.center.x, col.bounds.min.y, 0f), new Color(1f, 1f, 1f, 0.9f), 8, 2.5f, 0.1f, 0.3f);
        }
        freshJump = false;
        if (v.y < -22f) v.y = -22f;
        rb.SetVelocity(v);
    }

    void CheckGround()
    {
        Bounds b = col.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y);
        var hits = Physics2D.OverlapBoxAll(feet, new Vector2(b.size.x * 0.9f, 0.12f), 0f);
        bool g = false;
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger || h == col) continue;
            if (h.GetComponent<SolidGround>() == null) continue;
            // plataformas de mao unica so contam com os pes acima do topo
            if (h.GetComponent<PlatformEffector2D>() != null && feet.y < h.bounds.max.y - 0.06f) continue;
            g = true;
            break;
        }
        Grounded = g && rb.GetVelocity().y <= 0.05f;
    }

    void UpdateAnimation()
    {
        if (!Health.IsAlive) { anim.Play(hurt, 1f); return; }
        if (forceDance) { anim.Play(dance, 3f); return; }
        if (celebrating && Grounded) { anim.Play(shake, 9f); return; }
        if (knockTimer > 0f) { anim.Play(hurt, 1f); return; }
        if (actionTimer > 0f && actionFrames != null && !Crouching) { anim.Play(actionFrames, 10f, false); return; }
        if (Crouching) { anim.Play(crouch, 1f); return; }
        if (!Grounded) { anim.Play(rb.GetVelocity().y > 0 ? jump : fall, 1f); return; }
        if (Mathf.Abs(inputX) > 0.1f) anim.Play(run, 10f * Mathf.Max(1f, SpeedMultiplier * 0.8f));
        else anim.Play(idle, 2f);
    }

    /// <summary>Mostra um quadro de acao (ataque/disparo) por um tempo.</summary>
    public void PlayAction(Sprite[] frames, float duration)
    {
        actionFrames = frames;
        actionTimer = duration;
        anim.Play(frames, 10f, false, true);
    }

    public void Knockback(Vector2 velocity, float duration)
    {
        knockTimer = duration;
        rb.SetVelocity(velocity);
    }

    public void SetDancing(bool on) => forceDance = on;

    /// <summary>Comemoracao ao completar uma fase: o personagem rebola.</summary>
    public void SetCelebrating(bool on) => celebrating = on;

    void SetCrouch(bool on)
    {
        if (Crouching == on) return;
        Crouching = on;
        col.size = on ? CrouchSize : StandSize;
        col.offset = on ? CrouchOffset : StandOffset;
    }

    public void StopPhysics()
    {
        rb.SetVelocity(Vector2.zero);
        rb.simulated = false;
    }

    public void SetVisible(bool visible)
    {
        if (!visible && Combat != null) Combat.ClearBuff();
        sr.enabled = visible;
        col.enabled = visible;
        rb.simulated = visible;
    }

    public void Teleport(Vector2 pos, int facing = 1)
    {
        var interp = rb.interpolation;
        rb.interpolation = RigidbodyInterpolation2D.None;
        transform.position = pos;
        rb.position = pos;
        rb.interpolation = interp;
        rb.SetVelocity(Vector2.zero);
        Facing = facing;
        knockTimer = 0f;
        SetCrouch(false);
        celebrating = false;
    }

    public void FreezeInPlace()
    {
        rb.SetVelocity(new Vector2(0f, rb.GetVelocity().y));
        inputX = 0f;
    }
}

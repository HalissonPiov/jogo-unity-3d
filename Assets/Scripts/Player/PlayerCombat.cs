using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ataques do jogador:
///  J - golpe corpo a corpo com um livro (hitbox retangular a frente);
///  K - arremessa livros (projeteis);
///  L - especial: lanca gatinhos que arranham os inimigos (desbloqueia com 10 pontos).
/// Tambem guarda o bonus temporario de dano/velocidade concedido pela Adilg.
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("Corpo a corpo")]
    public int meleeDamage = 2;
    public float meleeCooldown = 0.32f;
    public Vector2 meleeSize = new Vector2(1.5f, 1.3f);

    [Header("Livros")]
    public int bookDamage = 1;
    public float bookCooldown = 0.38f;
    public float bookSpeed = 13f;

    [Header("Especial (gatinhos)")]
    public int catDamage = 2;
    public float specialCooldown = 8f;

    public float DamageMultiplier { get; private set; } = 1f;
    public float SpecialCooldownLeft => specialTimer;
    public float BuffTimeLeft => buffTimer;

    PlayerController pc;
    Sprite[] attackFrames, shootFrames;
    float meleeTimer, bookTimer, specialTimer, buffTimer;
    ParticleSystem aura;
    SpriteRenderer sr;

    public void Init(string characterId)
    {
        pc = GetComponent<PlayerController>();
        sr = GetComponent<SpriteRenderer>();
        string p = "Player/" + characterId + "_";
        attackFrames = Art.List(p + "attack");
        shootFrames = Art.List(p + "shoot");
    }

    public int Scaled(int baseDamage) => Mathf.Max(1, Mathf.RoundToInt(baseDamage * DamageMultiplier));

    void Update()
    {
        meleeTimer -= Time.deltaTime;
        bookTimer -= Time.deltaTime;
        if (specialTimer > 0f) specialTimer -= Time.deltaTime;
        UpdateBuff();

        var gm = GameManager.I;
        if (gm == null || !gm.IsPlaying || !pc.ControlEnabled || !pc.Health.IsAlive) return;

        if (GameInput.Down(KeyCode.J) && meleeTimer <= 0f) Melee();
        if (GameInput.Down(KeyCode.K) && bookTimer <= 0f) ThrowBook();
        if (GameInput.Down(KeyCode.L)) TrySpecial();
    }

    void Melee()
    {
        meleeTimer = meleeCooldown;
        pc.PlayAction(attackFrames, 0.22f);
        GameManager.I.Audio.Play("slash", 0.8f);

        Vector2 center = (Vector2)transform.position + new Vector2(pc.Facing * 0.95f, 0.85f);
        var hits = Physics2D.OverlapBoxAll(center, meleeSize, 0f);
        var done = new HashSet<EnemyBase>();
        foreach (var h in hits)
        {
            var e = h.GetComponentInParent<EnemyBase>();
            if (e == null || !e.IsAlive || done.Contains(e)) continue;
            done.Add(e);
            e.TakeDamage(Scaled(meleeDamage), transform.position);
        }
        if (done.Count > 0) GameManager.I.Cam.Shake(0.08f, 0.08f);
    }

    void ThrowBook()
    {
        bookTimer = bookCooldown;
        pc.PlayAction(shootFrames, 0.18f);
        GameManager.I.Audio.Play("shoot", 0.7f);
        Vector2 pos = (Vector2)transform.position + new Vector2(pc.Facing * 0.6f, pc.Crouching ? 0.55f : 1.05f);
        Projectile.Spawn(Art.Frames("Projectiles/book", 2), pos, new Vector2(pc.Facing * bookSpeed, 0f),
                         true, Scaled(bookDamage), 0.28f, 0f, 1.6f, false, 12f);
    }

    void TrySpecial()
    {
        var gm = GameManager.I;
        if (!gm.SpecialUnlocked)
        {
            FX.FloatText(transform.position + Vector3.up * 2.4f,
                         "Faltam " + (gm.pointsToUnlockSpecial - gm.Points) + " pontos!", new Color(1f, 0.8f, 0.4f), 0.8f);
            return;
        }
        if (specialTimer > 0f) return;
        specialTimer = specialCooldown;
        StartCoroutine(SpecialRoutine());
    }

    IEnumerator SpecialRoutine()
    {
        var gm = GameManager.I;
        pc.PlayAction(shootFrames, 0.45f);
        gm.Audio.Play("special", 0.9f, 0f);
        FX.Sparkle(pc.Center, new Color(1f, 0.7f, 0.3f), 18, 3.5f);
        string[] colors = { "orange", "gray", "black" };
        int facing = pc.Facing;
        for (int i = 0; i < colors.Length; i++)
        {
            gm.Audio.Play("meow", 0.7f, 0.15f);
            Vector2 pos = (Vector2)transform.position + new Vector2(facing * 0.5f, 1.0f);
            CatAttack.Spawn(colors[i], pos, facing, Scaled(catDamage), i);
            yield return new WaitForSeconds(0.15f);
        }
    }

    // ------------------------------------------------------------------
    // Bonus da Adilg
    // ------------------------------------------------------------------

    public void ApplyAdilgBuff(float duration, float speedMult, float damageMult)
    {
        buffTimer = duration;
        DamageMultiplier = damageMult;
        pc.SpeedMultiplier = speedMult;
        sr.color = new Color(1f, 0.95f, 0.65f, sr.color.a);
        if (aura == null) aura = FX.Aura(transform, new Color(1f, 0.9f, 0.4f));
    }

    void UpdateBuff()
    {
        if (buffTimer <= 0f) return;
        buffTimer -= Time.deltaTime;
        if (buffTimer <= 0f) ClearBuff();
    }

    public void ClearBuff()
    {
        buffTimer = 0f;
        DamageMultiplier = 1f;
        pc.SpeedMultiplier = 1f;
        sr.color = new Color(1f, 1f, 1f, sr.color.a);
        if (aura != null) Destroy(aura.gameObject);
        aura = null;
    }

    void OnDrawGizmosSelected()
    {
        if (pc == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + new Vector3(pc.Facing * 0.95f, 0.85f), meleeSize);
    }
}

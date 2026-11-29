using UnityEngine;

/// <summary>
/// Gatinho do ataque especial: e arremessado em arco, cai no chao e corre
/// para frente arranhando (dano periodico) todos os inimigos que tocar.
/// </summary>
public class CatAttack : MonoBehaviour
{
    public float runSpeed = 8f;
    public float life = 2.6f;
    public float scratchInterval = 0.2f;
    public int maxScratches = 4;

    int damage;
    int dir;
    Vector2 vel;
    float groundY;
    bool landed;
    float scratchTimer;
    float pauseTimer;
    SpriteAnimator anim;
    SpriteRenderer sr;
    Sprite[] runFrames, scratchFrames;
    SpriteRenderer scratchFx;

    public static void Spawn(string color, Vector2 pos, int dir, int damage, int index)
    {
        string p = "Cats/cat_" + color + "_";
        var sr = Art.MakeSprite("Cat", Art.Get(p + "run0"), null, pos, Layers.Projectile);
        var cat = sr.gameObject.AddComponent<CatAttack>();
        cat.sr = sr;
        cat.damage = damage;
        cat.dir = dir;
        cat.vel = new Vector2(dir * (6f + index * 1.5f), 6f + index);
        cat.runFrames = Art.List(p + "run0", p + "run1");
        cat.scratchFrames = Art.List(p + "scratch");
        cat.anim = sr.gameObject.AddComponent<SpriteAnimator>();
        cat.anim.Play(cat.runFrames, 12f);
        sr.flipX = dir < 0;
        var stage = GameManager.I.Stage;
        cat.groundY = stage.GroundY + 0.28f;
        sr.transform.SetParent(stage.Root, true);
        sr.transform.localScale = Vector3.one * 1.3f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0f)
        {
            FX.Burst(transform.position, new Color(1f, 0.8f, 0.5f), 10, 2.5f);
            Destroy(gameObject);
            return;
        }

        if (!landed)
        {
            vel.y -= 22f * dt;
            transform.position += (Vector3)(vel * dt);
            if (transform.position.y <= groundY)
            {
                transform.position = new Vector3(transform.position.x, groundY, 0);
                landed = true;
            }
        }
        else if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            if (pauseTimer <= 0f) anim.Play(runFrames, 12f);
        }
        else
        {
            transform.position += Vector3.right * dir * runSpeed * dt;
        }

        var stage = GameManager.I.Stage;
        if (transform.position.x < stage.MinX - 1f || transform.position.x > stage.MaxX + 1f) life = 0.01f;

        scratchTimer -= dt;
        if (scratchTimer <= 0f) Scratch();

        if (scratchFx != null)
        {
            var c = scratchFx.color;
            c.a -= dt * 4f;
            scratchFx.color = c;
            if (c.a <= 0f) { Destroy(scratchFx.gameObject); scratchFx = null; }
        }
    }

    void Scratch()
    {
        var hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(1.0f, 1.2f), 0f);
        bool any = false;
        var done = new System.Collections.Generic.HashSet<EnemyBase>();
        foreach (var h in hits)
        {
            var e = h.GetComponentInParent<EnemyBase>();
            if (e == null || !e.IsAlive || done.Contains(e)) continue;
            done.Add(e);
            e.TakeDamage(damage, transform.position - Vector3.right * dir);
            any = true;
        }
        if (!any) return;
        maxScratches--;
        if (maxScratches <= 0) life = Mathf.Min(life, 0.35f);
        scratchTimer = scratchInterval;
        pauseTimer = 0.15f;
        anim.Play(scratchFrames, 1f);
        GameManager.I.Audio.Play("scratch", 0.6f, 0.2f);
        if (scratchFx == null)
        {
            scratchFx = Art.MakeSprite("Scratch", Art.Get("Cats/scratch" + Random.Range(0, 2)), transform,
                                       transform.position + new Vector3(dir * 0.4f, 0.3f), Layers.Fx);
        }
        else
        {
            scratchFx.color = Color.white;
        }
    }
}

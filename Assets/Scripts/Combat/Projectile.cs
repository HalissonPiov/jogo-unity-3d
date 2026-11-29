using UnityEngine;

/// <summary>
/// Projetil generico (livros do jogador, integrais, raios, notas zero...).
/// Move-se por codigo e detecta acertos com consultas de sobreposicao
/// (Physics2D.OverlapCircleAll), o que evita depender de configuracao de
/// camadas de colisao.
/// </summary>
public class Projectile : MonoBehaviour
{
    public bool fromPlayer;
    public int damage = 1;
    public Vector2 velocity;
    public float gravity;
    public float life = 3f;
    public float radius = 0.25f;
    public bool pierce;
    public float spinSpeed;
    public float groundY = float.NegativeInfinity;

    readonly System.Collections.Generic.HashSet<EnemyBase> alreadyHit = new System.Collections.Generic.HashSet<EnemyBase>();

    public static Projectile Spawn(Sprite[] frames, Vector2 pos, Vector2 vel, bool fromPlayer, int damage,
                                   float radius = 0.25f, float gravity = 0f, float life = 3f, bool pierce = false,
                                   float fps = 8f, float spin = 0f)
    {
        var sr = Art.MakeSprite(fromPlayer ? "PlayerShot" : "EnemyShot", frames[0], null, pos, Layers.Projectile);
        if (frames.Length > 1) sr.gameObject.AddComponent<SpriteAnimator>().Play(frames, fps);
        sr.flipX = vel.x < 0;
        var p = sr.gameObject.AddComponent<Projectile>();
        p.fromPlayer = fromPlayer;
        p.damage = damage;
        p.velocity = vel;
        p.gravity = gravity;
        p.life = life;
        p.radius = radius;
        p.pierce = pierce;
        p.spinSpeed = spin;
        var stage = GameManager.I != null ? GameManager.I.Stage : null;
        if (stage != null)
        {
            p.groundY = stage.GroundY - 0.1f;
            sr.transform.SetParent(stage.Root, true);
        }
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        velocity.y -= gravity * dt;
        transform.position += (Vector3)(velocity * dt);
        if (spinSpeed != 0f) transform.Rotate(0, 0, spinSpeed * dt);

        life -= dt;
        if (life <= 0f) { Destroy(gameObject); return; }
        if (transform.position.y < groundY)
        {
            FX.Burst(transform.position, new Color(0.9f, 0.9f, 0.85f), 6, 2f, 0.1f, 0.3f);
            Destroy(gameObject);
            return;
        }
        CheckHits();
    }

    void CheckHits()
    {
        var hits = Physics2D.OverlapCircleAll(transform.position, radius);
        // blocos e objetos solidos param o tiro (de ninguem passa por entre as caixas);
        // plataformas atravessaveis por baixo deixam passar
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            var sg = h.GetComponent<SolidGround>();
            if (sg == null || sg.isFloor || h.GetComponent<PlatformEffector2D>() != null) continue;
            FX.Burst(transform.position, new Color(0.85f, 0.8f, 0.7f), 7, 2.5f, 0.1f, 0.3f);
            GameManager.I?.Audio.Play("hit", 0.25f, 0.2f);
            Destroy(gameObject);
            return;
        }
        foreach (var h in hits)
        {
            if (fromPlayer)
            {
                var e = h.GetComponentInParent<EnemyBase>();
                if (e == null || !e.IsAlive || alreadyHit.Contains(e)) continue;
                alreadyHit.Add(e);
                e.TakeDamage(damage, transform.position);
                FX.Burst(transform.position, new Color(0.6f, 0.75f, 1f), 8, 3f);
                if (!pierce) { Destroy(gameObject); return; }
            }
            else
            {
                var ph = h.GetComponentInParent<PlayerHealth>();
                if (ph == null || !ph.IsAlive) continue;
                if (ph.Invulnerable) continue;
                ph.TakeDamage(damage, transform.position);
                Destroy(gameObject);
                return;
            }
        }
    }
}

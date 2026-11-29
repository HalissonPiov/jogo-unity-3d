using System.Collections;
using UnityEngine;

/// <summary>
/// Base comum de inimigos e chefes: vida, piscar ao receber dano, numero de
/// dano flutuante, dano de contato no jogador e evento de derrota.
/// Usa Rigidbody2D cinematico + BoxCollider2D marcado como trigger: o inimigo
/// nao empurra o jogador fisicamente; o contato e verificado por intersecao
/// de bounds.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public abstract class EnemyBase : MonoBehaviour
{
    public int maxHp = 4;
    public int contactDamage = 1;

    public int Hp { get; protected set; }
    public bool IsAlive => Hp > 0;
    public System.Action<EnemyBase> Died;

    protected SpriteRenderer sr;
    protected BoxCollider2D col;
    protected Rigidbody2D rb;
    protected SpriteAnimator anim;
    protected Color baseColor = Color.white;
    protected float hurtTimer;
    /// <summary>
    /// Fracao da altura do corpo (a partir dos pes) que causa dano ao encostar.
    /// Os chefes usam so a parte de baixo, entao da para pular por cima deles.
    /// </summary>
    protected float contactHeightFraction = 1f;

    protected PlayerController Player => GameManager.I != null ? GameManager.I.Player : null;
    protected StageManager Stage => GameManager.I.Stage;

    protected void SetupBody(Vector2 colliderSize, Vector2 colliderOffset)
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<SpriteAnimator>();
        if (anim == null) anim = gameObject.AddComponent<SpriteAnimator>();
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.None; // movidos pelo Transform
        col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = colliderSize;
        col.offset = colliderOffset;
        Hp = maxHp;
    }

    public virtual void TakeDamage(int amount, Vector2 from)
    {
        if (!IsAlive) return;
        Hp -= amount;
        StartCoroutine(Flash());
        FX.Burst(col.bounds.center, new Color(1f, 1f, 0.9f), 8, 3.5f, 0.12f, 0.35f);
        FX.FloatText(new Vector3(col.bounds.center.x, col.bounds.max.y + 0.2f), amount.ToString(),
                     amount >= 4 ? new Color(1f, 0.6f, 0.2f) : Color.white, 0.8f);
        GameManager.I.Audio.Play("hit", 0.6f, 0.15f);
        if (Hp <= 0)
        {
            Hp = 0;
            col.enabled = false;
            Die();
        }
        else
        {
            OnHurt(from);
        }
    }

    protected virtual void OnHurt(Vector2 from) { }
    protected abstract void Die();

    protected void RaiseDied()
    {
        Died?.Invoke(this);
    }

    IEnumerator Flash()
    {
        sr.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.08f);
        sr.color = Color.white;
        yield return new WaitForSeconds(0.04f);
        sr.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.06f);
        sr.color = baseColor;
    }

    /// <summary>Causa dano de contato se estiver encostando no jogador.</summary>
    protected void ContactDamage()
    {
        var p = Player;
        if (p == null || !IsAlive || contactDamage <= 0 || !col.enabled) return;
        Bounds a = col.bounds;
        a.Expand(new Vector3(-0.15f, -0.1f, 0f));
        if (contactHeightFraction < 1f)
        {
            float top = a.min.y + a.size.y * contactHeightFraction;
            a.SetMinMax(a.min, new Vector3(a.max.x, top, a.max.z));
        }
        if (a.Intersects(p.Bounds)) p.Health.TakeDamage(contactDamage, transform.position);
    }

    protected float DirToPlayer()
    {
        var p = Player;
        if (p == null) return 0f;
        return Mathf.Sign(p.transform.position.x - transform.position.x);
    }

    protected float DistToPlayer()
    {
        var p = Player;
        if (p == null) return 999f;
        return Mathf.Abs(p.transform.position.x - transform.position.x);
    }
}

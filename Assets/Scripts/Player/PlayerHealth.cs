using System.Collections;
using UnityEngine;

/// <summary>
/// Vida do jogador: dano com invencibilidade temporaria, empurrao, piscar,
/// cura e derrota (Game Over).
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public float invulnerableTime = 1.0f;

    public int Max { get; private set; }
    public int Current { get; private set; }
    public bool IsAlive => Current > 0;
    public bool Invulnerable => invulTimer > 0f;

    float invulTimer;
    PlayerController pc;
    SpriteRenderer sr;

    public void Init(int max)
    {
        Max = max;
        Current = max;
        pc = GetComponent<PlayerController>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (invulTimer > 0f)
        {
            invulTimer -= Time.deltaTime;
            // piscar enquanto invulneravel
            var c = sr.color;
            c.a = (Mathf.FloorToInt(invulTimer * 14f) % 2 == 0) ? 0.35f : 1f;
            if (invulTimer <= 0f) c.a = 1f;
            sr.color = c;
        }
    }

    public void TakeDamage(int amount, Vector2 sourcePos)
    {
        var gm = GameManager.I;
        if (!IsAlive || invulTimer > 0f || gm == null || !gm.IsPlaying || !pc.ControlEnabled) return;

        Current = Mathf.Max(0, Current - amount);
        invulTimer = invulnerableTime;
        gm.Audio.Play("hurt");
        gm.Cam.Shake(0.15f, 0.2f);
        FX.Burst(pc.Center, new Color(1f, 0.3f, 0.3f), 12, 4f);
        float dir = Mathf.Sign(transform.position.x - sourcePos.x);
        if (dir == 0) dir = -pc.Facing;
        pc.Knockback(new Vector2(dir * 6f, 6f), 0.25f);

        if (Current <= 0) StartCoroutine(Die());
    }

    public void Heal(int amount)
    {
        Current = Mathf.Min(Max, Current + amount);
    }

    public void RestoreFull()
    {
        Current = Max;
    }

    IEnumerator Die()
    {
        pc.ControlEnabled = false;
        pc.StopPhysics();
        sr.color = new Color(1f, 0.5f, 0.5f);
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, pc.Facing > 0 ? 90 : -90, t / 0.6f));
            yield return null;
        }
        GameManager.I?.GameOver(false);
    }
}

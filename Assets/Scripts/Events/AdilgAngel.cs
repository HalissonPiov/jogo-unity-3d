using System.Collections;
using UnityEngine;

/// <summary>
/// Adilg, o anjo: desce do ceu com brilho, mostra o balao "Siga em frente" e,
/// quando tocada pelo jogador, concede 10 s de bonus de velocidade e dano.
/// Se nao for encontrada em 10 s, vai embora.
/// </summary>
public class AdilgAngel : MonoBehaviour
{
    public float stayTime = 10f;

    SpriteRenderer sr;
    SpriteRenderer bubble;
    SpriteRenderer glow;
    Vector3 hoverPos;
    bool arrived;
    bool leaving;
    float timer;

    public static AdilgAngel Spawn(PlayerController player, Transform parent)
    {
        var gm = GameManager.I;
        Rect view = gm.Cam.ViewRect();
        float x = player.transform.position.x + player.Facing * 3.2f;
        x = Mathf.Clamp(x, Mathf.Max(view.xMin, gm.Stage.MinX) + 1.2f, Mathf.Min(view.xMax, gm.Stage.MaxX) - 1.2f);
        Vector3 hover = new Vector3(x, gm.Stage.GroundY + 0.5f, 0f);

        var sr = Art.MakeSprite("Adilg", Art.Get("NPC/adilg0"), parent, hover + Vector3.up * 9f, Layers.Npc);
        sr.gameObject.AddComponent<SpriteAnimator>().Play(Art.Frames("NPC/adilg", 2), 4f);
        var a = sr.gameObject.AddComponent<AdilgAngel>();
        a.sr = sr;
        a.hoverPos = hover;
        a.glow = Art.MakeSprite("Glow", Art.Get("FX/glow"), sr.transform, sr.transform.position + Vector3.up * 1.0f, Layers.Npc - 1);
        a.glow.transform.localScale = Vector3.one * 3.5f;
        a.bubble = Art.MakeSprite("Balao", Art.Get("UI/bubble_adilg"), sr.transform, sr.transform.position + Vector3.up * 2.6f, Layers.Bubble);
        a.bubble.enabled = false;
        gm.Audio.Play("adilg", 1f, 0f);
        gm.UI.Banner("ADILG APARECEU!", "Encontre-a para ganhar um bônus", new Color(1f, 0.95f, 0.6f), 2f);
        return a;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        float dt = gm.IsPlaying ? Time.deltaTime : 0f;

        glow.transform.localScale = Vector3.one * (3.3f + Mathf.Sin(Time.time * 4f) * 0.3f);

        if (leaving) return;

        if (!arrived)
        {
            transform.position = Vector3.MoveTowards(transform.position, hoverPos, 7f * dt);
            if (Random.value < 0.3f) FX.Sparkle(transform.position + Vector3.up, new Color(1f, 0.95f, 0.6f), 1, 1f);
            if ((transform.position - hoverPos).sqrMagnitude < 0.001f)
            {
                arrived = true;
                bubble.enabled = true;
                FX.Sparkle(transform.position + Vector3.up, new Color(1f, 0.95f, 0.6f), 16, 3f);
            }
            return;
        }

        transform.position = hoverPos + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.25f;
        timer += dt;

        var p = gm.Player;
        if (p != null && gm.IsPlaying)
        {
            Bounds b = sr.bounds;
            b.Expand(new Vector3(-0.6f, -0.2f, 10f));
            if (b.Intersects(p.Bounds))
            {
                Grant(gm, p);
                return;
            }
        }
        if (timer >= stayTime) StartCoroutine(Leave(false));
    }

    void Grant(GameManager gm, PlayerController p)
    {
        p.Combat.ApplyAdilgBuff(gm.adilgBuffDuration, gm.adilgSpeedMultiplier, gm.adilgDamageMultiplier);
        gm.Audio.Play("heal", 1f, 0f);
        gm.Audio.Play("adilg", 0.7f, 0f);
        FX.Sparkle(p.Center, new Color(1f, 0.9f, 0.4f), 24, 4f);
        FX.FloatText(p.transform.position + Vector3.up * 2.6f, "+VELOCIDADE  +DANO  (" + Mathf.RoundToInt(gm.adilgBuffDuration) + "s)",
                     new Color(1f, 0.9f, 0.4f), 0.9f);
        StartCoroutine(Leave(true));
    }

    IEnumerator Leave(bool happy)
    {
        leaving = true;
        bubble.enabled = false;
        float t = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * 6f * Time.deltaTime;
            var c = sr.color;
            c.a = 1f - t / 1.4f;
            sr.color = c;
            glow.color = c;
            if (happy && Random.value < 0.4f) FX.Sparkle(transform.position + Vector3.up, Color.white, 1, 1f);
            yield return null;
        }
        Destroy(gameObject);
    }
}

using UnityEngine;

/// <summary>
/// Ponto na materia (selo verde "+1 PT") para coletar. 10 pontos desbloqueiam os gatinhos.
/// </summary>
public class Collectible : MonoBehaviour
{
    Vector3 basePos;
    float phase;

    public static Collectible Spawn(Vector2 pos, Transform parent)
    {
        var sr = Art.MakeSprite("Ponto", Art.Get("Items/point0"), parent, pos, Layers.Item);
        sr.gameObject.AddComponent<SpriteAnimator>().Play(Art.Frames("Items/point", 4), 8f);
        var c = sr.gameObject.AddComponent<Collectible>();
        // brilho verde pulsando atras do selo
        Glow.Add(sr.transform, sr.transform.position, new Color(0.35f, 1f, 0.5f, 0.35f), 1.5f, Layers.Item - 1, 0f, 0.3f, 3f);
        c.basePos = pos;
        c.phase = Random.value * 6f;
        sr.transform.localScale = Vector3.one * 1.2f;
        return c;
    }

    void Update()
    {
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * 0.12f;
        var gm = GameManager.I;
        if (gm == null || gm.Player == null || !gm.IsPlaying) return;
        Bounds b = gm.Player.Bounds;
        b.Expand(0.3f);
        if (b.Contains(new Vector3(transform.position.x, transform.position.y, b.center.z)))
        {
            gm.AddPoint(1);
            gm.Audio.Play("coin", 0.8f, 0f);
            FX.Sparkle(transform.position, new Color(0.45f, 1f, 0.55f), 10, 2.5f);
            FX.FloatText(transform.position + Vector3.up * 0.5f, "+1 PONTO", new Color(0.55f, 1f, 0.6f), 0.8f);
            Destroy(gameObject);
        }
    }
}

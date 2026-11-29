using UnityEngine;

/// <summary>
/// Banca examinadora (o professor e a professora atras de uma mesa) que
/// assiste a luta contra o TCC ao fundo da cantina. Fica anotando e
/// comemora quando o jogador acerta o TCC e quando ele e aprovado.
/// </summary>
public class BancaExaminadora : MonoBehaviour
{
    SpriteAnimator anim;
    Sprite[] writing, cheering;
    float cheerTimer;

    public static BancaExaminadora Spawn(Vector2 groundPos, Transform parent)
    {
        var sr = Art.MakeSprite("BancaExaminadora", Art.Get("NPC/banca0"), parent,
                                new Vector3(groundPos.x, groundPos.y, 0f), Layers.DecorFar + 5);
        var b = sr.gameObject.AddComponent<BancaExaminadora>();
        b.anim = sr.gameObject.AddComponent<SpriteAnimator>();
        b.writing = Art.List("NPC/banca0", "NPC/banca1");
        b.cheering = Art.List("NPC/banca_cheer", "NPC/banca0");
        b.anim.Play(b.writing, 1.5f);
        return b;
    }

    public void Cheer(float seconds)
    {
        cheerTimer = Mathf.Max(cheerTimer, seconds);
    }

    void Update()
    {
        if (cheerTimer > 0f)
        {
            cheerTimer -= Time.deltaTime;
            anim.Play(cheering, 6f);
        }
        else
        {
            anim.Play(writing, 1.5f);
        }
    }
}

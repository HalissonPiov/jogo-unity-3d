using UnityEngine;

/// <summary>
/// Maquina de suco: ponto de recuperacao de vida com uso limitado (3 usos).
/// As opcoes Tropical, Uva Branca e Agua sao apenas visuais. Interacao com E.
/// </summary>
public class JuiceMachine : MonoBehaviour
{
    public int uses = 3;
    public int healAmount = 4;

    static readonly string[] Flavors = { "TROPICAL", "UVA BRANCA", "ÁGUA" };
    SpriteRenderer sr;
    bool playerNear;

    public static JuiceMachine Spawn(Vector2 groundPos, Transform parent)
    {
        var sr = Art.MakeSprite("MaquinaDeSuco", Art.Get("Items/juice3"), parent, groundPos, Layers.Platform + 1);
        sr.transform.localScale = Vector3.one * 1.5f;
        var m = sr.gameObject.AddComponent<JuiceMachine>();
        m.sr = sr;
        return m;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.Player == null) return;
        Vector2 d = gm.Player.transform.position - transform.position;
        bool near = gm.IsPlaying && Mathf.Abs(d.x) < 1.4f && Mathf.Abs(d.y) < 1.6f;

        if (near != playerNear)
        {
            playerNear = near;
            if (!near) gm.UI.ClearPrompt(this);
        }
        if (!near) return;

        gm.UI.SetPrompt(this, uses > 0 ? "[E] Pegar suco  (restam " + uses + ")" : "Máquina vazia...");

        if (GameInput.Down(KeyCode.E))
        {
            var hp = gm.Player.Health;
            if (uses <= 0)
            {
                gm.Audio.Play("dance_miss", 0.5f);
                return;
            }
            if (hp.Current >= hp.Max)
            {
                FX.FloatText(transform.position + Vector3.up * 3.2f, "Vida cheia!", Color.white, 0.8f);
                return;
            }
            string flavor = Flavors[(3 - uses) % Flavors.Length];
            uses--;
            hp.Heal(healAmount);
            sr.sprite = Art.Get("Items/juice" + uses);
            gm.Audio.Play("heal", 0.9f, 0f);
            FX.Burst(gm.Player.Center, new Color(0.4f, 1f, 0.5f), 16, 3f, 0.14f, 0.8f, -0.4f);
            FX.Sparkle(gm.Player.Center, new Color(0.5f, 1f, 0.6f), 8, 2f);
            FX.FloatText(transform.position + Vector3.up * 3.2f, "Suco " + flavor + "!  +" + healAmount / 2 + " corações",
                         new Color(0.5f, 1f, 0.6f), 0.8f);
        }
    }

    void OnDestroy()
    {
        var gm = GameManager.I;
        if (gm != null && gm.UI != null) gm.UI.ClearPrompt(this);
    }
}

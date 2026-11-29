using UnityEngine;

/// <summary>
/// Conta o tempo de jogo efetivo e, a cada "adilgInterval" segundos (60 s),
/// faz a Adilg aparecer perto do jogador.
/// </summary>
public class AdilgManager : MonoBehaviour
{
    public bool Enabled { get; set; }
    float timer;
    AdilgAngel current;

    public float TimeToNext
    {
        get
        {
            var gm = GameManager.I;
            return gm != null ? Mathf.Max(0f, gm.adilgInterval - timer) : 0f;
        }
    }

    public void ResetTimer() => timer = 0f;

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || !Enabled || !gm.IsPlaying || gm.Player == null) return;
        if (current != null) return;
        timer += Time.deltaTime;
        if (timer >= gm.adilgInterval)
        {
            timer = 0f;
            current = AdilgAngel.Spawn(gm.Player, gm.Stage.Root);
        }
    }

    public void DismissCurrent()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
    }
}

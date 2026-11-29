using UnityEngine;

/// <summary>
/// Contador regressivo global da partida. Ele e criado uma unica vez, por isso
/// nao reinicia nas transicoes de fase. Para durante a pausa (Time.timeScale = 0),
/// para nas cenas nao interativas (configuravel no GameManager) e e encerrado na vitoria.
/// </summary>
public class TimerManager : MonoBehaviour
{
    public float Remaining { get; private set; }
    public float Elapsed { get; private set; }
    public bool Active { get; private set; }

    public void Begin(float seconds)
    {
        Remaining = seconds;
        Elapsed = 0f;
        Active = true;
    }

    public void SetElapsed(float seconds)
    {
        Elapsed = seconds;
    }

    public void Stop()
    {
        Active = false;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!Active || gm == null) return;

        bool counts = gm.State == GameManager.GameState.Playing
                      || (gm.State == GameManager.GameState.Cutscene && gm.timerRunsDuringCutscenes);
        if (!counts) return;

        Remaining -= Time.deltaTime;
        Elapsed += Time.deltaTime;
        if (Remaining <= 0f)
        {
            Remaining = 0f;
            Active = false;
            gm.GameOver(true);
        }
    }

    public static string Format(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}

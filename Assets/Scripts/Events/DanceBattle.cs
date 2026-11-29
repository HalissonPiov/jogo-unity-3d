using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minijogo ritmico simplificado contra o TCC ressuscitado.
/// 12 setas sobem ate os alvos; o jogador pressiona a direcao correspondente
/// (setas do teclado ou WASD) no momento certo. Mostra PERFEITO / BOM / ERROU.
/// E preciso acertar pelo menos 9 das 12; caso contrario a sequencia recomeca
/// (e o relogio continua correndo).
/// </summary>
public class DanceBattle : MonoBehaviour
{
    public int requiredHits = 9;
    public float travelTime = 1.6f;
    public float perfectWindow = 0.09f;
    public float goodWindow = 0.2f;

    enum Dir { Left = 0, Down = 1, Up = 2, Right = 3 }

    class Note
    {
        public Dir dir;
        public float time;
        public Image image;
        public bool judged;
    }

    static readonly string[] DirNames = { "left", "down", "up", "right" };
    static readonly float[] LaneX = { -195f, -65f, 65f, 195f };
    const float TargetY = 330f;
    const float SpawnY = -420f;

    GameObject panel;
    Image[] receptors = new Image[4];
    Text judgeText, scoreText, infoText;
    RectTransform tccBar;
    readonly List<Note> notes = new List<Note>();
    float songTime;
    int hits, judgedCount;
    BossController tcc;
    PlayerController player;

    public IEnumerator Run(BossController boss, PlayerController pc)
    {
        tcc = boss;
        player = pc;
        var gm = GameManager.I;
        BuildUI(gm.UI.CanvasRoot);
        gm.UI.Banner("BATALHA DE DANÇA!", "Use as setas (ou WASD) no ritmo — acerte " + requiredHits + " de 12", new Color(0.8f, 0.5f, 1f), 3f);
        player.SetDancing(true);
        tcc.Dance(true);
        gm.Audio.Music("music_dance");
        yield return new WaitForSeconds(1.5f);

        bool won = false;
        int attempt = 0;
        while (!won)
        {
            attempt++;
            yield return PlaySequence(attempt);
            won = hits >= requiredHits;
            if (!won)
            {
                gm.Audio.Play("dance_miss", 1f, 0f);
                ShowJudge("REVISÃO!", new Color(1f, 0.4f, 0.4f));
                infoText.text = "O TCC pediu revisão... tente de novo! (" + hits + "/" + requiredHits + ")";
                yield return new WaitForSeconds(2.2f);
            }
        }

        gm.Victory(); // encerra o relogio imediatamente
        ShowJudge("APROVADO!", new Color(1f, 0.9f, 0.3f));
        infoText.text = "Você venceu a batalha de dança!";
        gm.Audio.Play("dance_hit", 1f, 0f);
        tcc.Dance(false);
        yield return new WaitForSeconds(1.5f);
        Destroy(panel);
    }

    IEnumerator PlaySequence(int attempt)
    {
        foreach (var n in notes) if (n.image != null) Destroy(n.image.gameObject);
        notes.Clear();
        hits = 0;
        judgedCount = 0;
        songTime = 0f;
        UpdateScore();
        infoText.text = attempt == 1 ? "Prepare-se..." : "Tentativa " + attempt;

        // padrao fixo de 12 comandos (tempos em segundos a ~120 bpm)
        Dir[] pattern = { Dir.Left, Dir.Down, Dir.Up, Dir.Right, Dir.Up, Dir.Down,
                          Dir.Left, Dir.Right, Dir.Left, Dir.Up, Dir.Down, Dir.Right };
        float[] gaps = { 0f, 0.5f, 0.5f, 1f, 0.5f, 0.5f, 1f, 0.5f, 0.5f, 0.5f, 0.5f, 1f };
        float t = 2f;
        for (int i = 0; i < pattern.Length; i++)
        {
            t += gaps[i];
            var img = UIManager.MakeImage(panel.transform, Art.Get("UI/arrow_" + DirNames[(int)pattern[i]] + "_fill"), Color.white,
                                          new Vector2(0.5f, 0.5f), new Vector2(LaneX[(int)pattern[i]], SpawnY), new Vector2(110, 110));
            img.gameObject.SetActive(false);
            notes.Add(new Note { dir = pattern[i], time = t, image = img });
        }

        float end = t + goodWindow + 0.6f;
        while (songTime < end)
        {
            var gm = GameManager.I;
            if (gm.IsPlaying)
            {
                songTime += Time.deltaTime;
                UpdateNotes();
                HandleInput();
            }
            AnimateReceptors();
            yield return null;
        }
    }

    void UpdateNotes()
    {
        foreach (var n in notes)
        {
            if (n.judged || n.image == null) continue;
            float k = 1f - (n.time - songTime) / travelTime;
            if (k < 0f) continue;
            n.image.gameObject.SetActive(true);
            float y = Mathf.LerpUnclamped(SpawnY, TargetY, k);
            n.image.rectTransform.anchoredPosition = new Vector2(LaneX[(int)n.dir], y);
            if (songTime - n.time > goodWindow)
            {
                Judge(n, false, "ERROU!");
            }
        }
    }

    void HandleInput()
    {
        for (int d = 0; d < 4; d++)
        {
            if (!Pressed((Dir)d)) continue;
            receptors[d].transform.localScale = Vector3.one * 1.25f;
            Note best = null;
            float bestDiff = float.MaxValue;
            foreach (var n in notes)
            {
                if (n.judged || (int)n.dir != d) continue;
                float diff = Mathf.Abs(n.time - songTime);
                if (diff < bestDiff) { bestDiff = diff; best = n; }
            }
            if (best == null || bestDiff > goodWindow * 1.8f)
            {
                GameManager.I.Audio.Play("dance_miss", 0.4f, 0f);
                continue;
            }
            if (bestDiff <= perfectWindow) Judge(best, true, "PERFEITO!");
            else if (bestDiff <= goodWindow) Judge(best, true, "BOM!");
            else Judge(best, false, "ERROU!");
        }
    }

    static bool Pressed(Dir d)
    {
        switch (d)
        {
            case Dir.Left: return GameInput.Down(KeyCode.LeftArrow) || GameInput.Down(KeyCode.A);
            case Dir.Down: return GameInput.Down(KeyCode.DownArrow) || GameInput.Down(KeyCode.S);
            case Dir.Up: return GameInput.Down(KeyCode.UpArrow) || GameInput.Down(KeyCode.W);
            default: return GameInput.Down(KeyCode.RightArrow) || GameInput.Down(KeyCode.D);
        }
    }

    void Judge(Note n, bool hit, string label)
    {
        var gm = GameManager.I;
        n.judged = true;
        judgedCount++;
        if (hit)
        {
            hits++;
            gm.Audio.Play("dance_hit", 0.8f, 0f);
            ShowJudge(label, label == "PERFEITO!" ? new Color(0.4f, 1f, 0.5f) : new Color(0.5f, 0.8f, 1f));
            receptors[(int)n.dir].color = new Color(1f, 1f, 0.6f);
            tcc.ShowHurt();
            FX.Sparkle(tcc.transform.position + Vector3.up * 3f, new Color(0.8f, 0.5f, 1f), 6, 3f);
            FX.Sparkle(player.Center, new Color(1f, 0.9f, 0.4f), 4, 2f);
            if (n.image != null) Destroy(n.image.gameObject);
        }
        else
        {
            gm.Audio.Play("dance_miss", 0.6f, 0f);
            ShowJudge(label, new Color(1f, 0.35f, 0.35f));
            if (n.image != null) n.image.color = new Color(0.4f, 0.4f, 0.4f, 0.5f);
        }
        UpdateScore();
    }

    void ShowJudge(string text, Color c)
    {
        judgeText.text = text;
        judgeText.color = c;
        judgeText.transform.localScale = Vector3.one * 1.4f;
    }

    void UpdateScore()
    {
        scoreText.text = "ACERTOS: " + hits + " / 12   (mínimo " + requiredHits + ")";
        float k = 1f - Mathf.Clamp01(hits / (float)requiredHits);
        tccBar.anchorMax = new Vector2(k, 1f);
    }

    void AnimateReceptors()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < 4; i++)
        {
            receptors[i].transform.localScale = Vector3.Lerp(receptors[i].transform.localScale, Vector3.one, dt * 10f);
            receptors[i].color = Color.Lerp(receptors[i].color, Color.white, dt * 6f);
        }
        judgeText.transform.localScale = Vector3.Lerp(judgeText.transform.localScale, Vector3.one, dt * 8f);
    }

    void BuildUI(Transform canvas)
    {
        panel = UIManager.MakeContainer("DanceBattle", canvas);
        // fica abaixo do banner e do fade
        panel.transform.SetSiblingIndex(1);

        var lane = UIManager.MakePanel(panel.transform, new Color(0.05f, 0.02f, 0.12f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                       new Vector2(-280, -440), new Vector2(280, 400));
        lane.raycastTarget = false;
        UIManager.AddBorder(lane.gameObject);
        for (int i = 0; i < 4; i++)
        {
            receptors[i] = UIManager.MakeImage(panel.transform, Art.Get("UI/arrow_" + DirNames[i] + "_target"), Color.white,
                                               new Vector2(0.5f, 0.5f), new Vector2(LaneX[i], TargetY), new Vector2(116, 116));
        }
        judgeText = UIManager.MakeText(panel.transform, "", 64, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(800, 90));
        judgeText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        scoreText = UIManager.MakeText(panel.transform, "", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(900, 44));
        infoText = UIManager.MakeText(panel.transform, "", 30, new Color(0.85f, 0.75f, 1f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 85), new Vector2(1200, 44));

        var barBg = UIManager.MakePanel(panel.transform, UIManager.PanelColor, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-640, 250), new Vector2(-60, 290));
        UIManager.AddBorder(barBg.gameObject);
        var fill = UIManager.MakePanel(barBg.transform, new Color(0.7f, 0.3f, 1f), Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5));
        tccBar = fill.rectTransform;
        UIManager.MakeText(panel.transform, "TCC (FANTASMA)", 28, new Color(0.85f, 0.6f, 1f), TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-60, 325), new Vector2(600, 36));
    }

    void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }
}

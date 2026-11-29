using UnityEngine;

/// <summary>
/// Animador de sprites quadro a quadro (flipbook). Troca o sprite do
/// SpriteRenderer em uma taxa fixa de quadros por segundo. E mais simples de
/// gerar por codigo do que um AnimatorController e suficiente para as
/// animacoes do jogo (parado, correndo, ataque, dano, derrota...).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    public float fps = 8f;
    public bool loop = true;
    public bool useUnscaledTime = false;

    SpriteRenderer sr;
    Sprite[] frames;
    Sprite shown;          // quadro atual (versao original, virada para a direita)
    float time;
    bool manageFacing;     // so inimigos/chefes: troca para a versao _m em vez de flipX
    bool faceLeft;

    public bool Finished { get; private set; }
    public Sprite[] Current => frames;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Play(Sprite[] newFrames, float newFps = 8f, bool newLoop = true, bool restart = false)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (!restart && newFrames == frames) return;
        frames = newFrames;
        fps = newFps;
        loop = newLoop;
        time = 0f;
        Finished = false;
        if (frames != null && frames.Length > 0) Show(frames[0]);
    }

    /// <summary>
    /// Vira o personagem. Usa a versao espelhada com texto legivel quando ela
    /// existe (Art.MirrorOf); senao, espelha com flipX.
    /// </summary>
    public void SetFacingLeft(bool left)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        bool changed = !manageFacing || faceLeft != left;
        manageFacing = true;
        faceLeft = left;
        if (changed) Show(shown != null ? shown : sr.sprite);
    }

    void Show(Sprite f)
    {
        shown = f;
        if (!manageFacing) { sr.sprite = f; return; }
        if (faceLeft)
        {
            var m = Art.MirrorOf(f);
            sr.sprite = m != null ? m : f;
            sr.flipX = m == null;
        }
        else
        {
            sr.sprite = f;
            sr.flipX = false;
        }
    }

    void Update()
    {
        if (frames == null || frames.Length <= 1) return;
        time += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        int idx = Mathf.FloorToInt(time * fps);
        if (loop) idx %= frames.Length;
        else if (idx >= frames.Length)
        {
            idx = frames.Length - 1;
            Finished = true;
        }
        if (frames[idx] != shown) Show(frames[idx]);
    }
}

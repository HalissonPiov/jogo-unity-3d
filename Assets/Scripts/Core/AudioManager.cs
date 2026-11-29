using UnityEngine;

/// <summary>
/// Toca efeitos sonoros (com um pequeno "pool" de AudioSources para permitir
/// sons simultaneos e variacao de tom) e a musica de fundo em loop.
/// Os sons ficam em Resources/Audio e foram sintetizados por tools/generate_assets.py.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager I { get; private set; }

    [Range(0f, 1f)] public float musicVolume = 0.35f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    AudioSource music;
    AudioSource[] pool;
    int next;
    string currentMusic;
    readonly System.Collections.Generic.List<AudioSource> loops = new System.Collections.Generic.List<AudioSource>();

    void Awake()
    {
        I = this;
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = musicVolume;
        pool = new AudioSource[10];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public void Play(string name, float volume = 1f, float pitchVariation = 0.05f)
    {
        var clip = Art.Clip(name);
        if (clip == null) return;
        var src = pool[next];
        next = (next + 1) % pool.Length;
        src.clip = clip;
        src.loop = false;
        src.volume = volume * sfxVolume;
        src.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        src.Play();
    }

    /// <summary>Toca um som em loop e devolve a fonte (para parar depois).</summary>
    public AudioSource PlayLoop(string name, float volume = 1f)
    {
        var clip = Art.Clip(name);
        if (clip == null) return null;
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.volume = volume * sfxVolume;
        src.Play();
        loops.Add(src);
        return src;
    }

    public void StopLoop(AudioSource src)
    {
        loops.Remove(src);
        if (src != null) Destroy(src);
    }

    public void StopAllLoops()
    {
        foreach (var s in loops) if (s != null) Destroy(s);
        loops.Clear();
    }

    public void Music(string name)
    {
        if (currentMusic == name && music.isPlaying) return;
        var clip = Art.Clip(name);
        currentMusic = name;
        music.clip = clip;
        music.volume = musicVolume;
        if (clip != null) music.Play();
    }

    public void StopMusic()
    {
        currentMusic = null;
        music.Stop();
    }

    public void PauseMusic(bool paused)
    {
        if (paused) music.Pause();
        else music.UnPause();
    }
}

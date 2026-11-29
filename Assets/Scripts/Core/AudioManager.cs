using UnityEngine;

/// <summary>
/// Toca efeitos sonoros (com um pequeno "pool" de AudioSources para permitir
/// sons simultaneos e variacao de tom) e a musica de fundo em loop.
/// Os sons ficam em Resources/Audio e foram sintetizados por tools/generate_assets.py.
/// </summary>
public class AudioManager : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    // Assets/Plugins/WebGL/AudioUnlock.jslib: libera o audio tambem pelo teclado
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void RumoAudioUnlockInit();
    static bool unlockHooked;
#endif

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
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!unlockHooked)
        {
            unlockHooked = true;
            RumoAudioUnlockInit();
        }
#endif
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
        // Carrega todos os sons ja no inicio. No navegador (WebGL) um clip so
        // toca depois de carregado, e o carregamento e assincrono.
        foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public void Play(string name, float volume = 1f, float pitchVariation = 0.05f)
    {
        var clip = Art.Clip(name);
        if (clip == null || !EnsureLoaded(clip)) return;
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
        PlayWhenReady(src);
        loops.Add(src);
        return src;
    }

    /// <summary>True se o clip ja pode tocar; senao pede o carregamento.</summary>
    static bool EnsureLoaded(AudioClip clip)
    {
        if (clip.loadState == AudioDataLoadState.Loaded) return true;
        if (clip.loadState == AudioDataLoadState.Unloaded || clip.loadState == AudioDataLoadState.Failed)
            clip.LoadAudioData();
        return false;
    }

    void PlayWhenReady(AudioSource src)
    {
        if (EnsureLoaded(src.clip)) src.Play();
        else StartCoroutine(PlayWhenLoaded(src, src.clip));
    }

    /// <summary>Musicas/loops que ainda estao carregando comecam assim que ficarem prontos.</summary>
    System.Collections.IEnumerator PlayWhenLoaded(AudioSource src, AudioClip clip)
    {
        float t = 0f;
        while (clip.loadState != AudioDataLoadState.Loaded && t < 10f)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded || clip.loadState == AudioDataLoadState.Failed)
                clip.LoadAudioData();
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (src != null && src.clip == clip && clip.loadState == AudioDataLoadState.Loaded && !src.isPlaying)
            src.Play();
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
        if (clip != null) PlayWhenReady(music);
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

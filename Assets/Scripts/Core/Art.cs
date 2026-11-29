using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Carrega (e guarda em cache) sprites, fundos e sons da pasta Resources.
/// Os PNGs sao importados como Sprite (filtro Point, 48 pixels por unidade)
/// pelos arquivos .meta e pelo PixelArtImporter do Editor. Se por algum motivo
/// o PNG vier importado como textura comum, cria o Sprite em tempo de execucao.
/// </summary>
public static class Art
{
    public const float PixelsPerUnit = 48f;

    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Sprite[]> frameSets = new Dictionary<string, Sprite[]>();
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<Sprite, string> spritePaths = new Dictionary<Sprite, string>();
    static readonly Dictionary<Sprite, Sprite> mirrors = new Dictionary<Sprite, Sprite>();

    /// <summary>Sprite em Resources/Sprites/{path}.</summary>
    public static Sprite Get(string path)
    {
        if (sprites.TryGetValue(path, out var cached)) return cached;
        Sprite s = Resources.Load<Sprite>("Sprites/" + path);
        if (s == null)
        {
            var tex = Resources.Load<Texture2D>("Sprites/" + path);
            if (tex != null)
            {
                tex.filterMode = path.StartsWith("Soft/") ? FilterMode.Bilinear : FilterMode.Point;
                Vector2 pivot = UsesBottomPivot(path) ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
            }
            else
            {
                Debug.LogWarning("[Art] Sprite nao encontrado: " + path);
            }
        }
        sprites[path] = s;
        if (s != null) spritePaths[s] = path;
        return s;
    }

    /// <summary>
    /// Versao "virada para a esquerda" com os textos legiveis (arquivo
    /// {path}_m, gerado pelo tools/generate_assets.py para inimigos e chefes).
    /// Devolve null se o sprite nao tiver essa versao (ai basta usar flipX).
    /// </summary>
    public static Sprite MirrorOf(Sprite s)
    {
        if (s == null) return null;
        if (mirrors.TryGetValue(s, out var m)) return m;
        m = null;
        if (spritePaths.TryGetValue(s, out var path) && !path.EndsWith("_m"))
        {
            string mp = path + "_m";
            m = Resources.Load<Sprite>("Sprites/" + mp);
            if (m == null)
            {
                var tex = Resources.Load<Texture2D>("Sprites/" + mp);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    Vector2 pivot = UsesBottomPivot(path) ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
                    m = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
                }
            }
        }
        mirrors[s] = m;
        return m;
    }

    /// <summary>Sequencia prefix0, prefix1, ... prefix(count-1).</summary>
    public static Sprite[] Frames(string prefix, int count)
    {
        string key = prefix + "#" + count;
        if (frameSets.TryGetValue(key, out var cached)) return cached;
        var arr = new Sprite[count];
        for (int i = 0; i < count; i++) arr[i] = Get(prefix + i);
        frameSets[key] = arr;
        return arr;
    }

    /// <summary>Lista explicita de sprites (cacheada pela concatenacao dos nomes).</summary>
    public static Sprite[] List(params string[] paths)
    {
        string key = string.Join("|", paths);
        if (frameSets.TryGetValue(key, out var cached)) return cached;
        var arr = new Sprite[paths.Length];
        for (int i = 0; i < paths.Length; i++) arr[i] = Get(paths[i]);
        frameSets[key] = arr;
        return arr;
    }

    /// <summary>Fundo (foto) em Resources/Backgrounds/{name}.</summary>
    public static Sprite Background(string name)
    {
        string key = "BG/" + name;
        if (sprites.TryGetValue(key, out var cached)) return cached;
        Sprite s = Resources.Load<Sprite>("Backgrounds/" + name);
        if (s == null)
        {
            var tex = Resources.Load<Texture2D>("Backgrounds/" + name);
            if (tex != null)
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            else
                Debug.LogWarning("[Art] Fundo nao encontrado: " + name);
        }
        sprites[key] = s;
        return s;
    }

    static readonly Dictionary<string, Sprite> slicedCache = new Dictionary<string, Sprite>();

    /// <summary>
    /// Versao "9-slice" de um sprite (cantos preservados ao esticar), usada nos
    /// paineis e botoes arredondados da interface. A borda e definida aqui, em
    /// pixels, para nao depender da configuracao de importacao.
    /// </summary>
    public static Sprite Sliced(string path, float border)
    {
        string key = path + "#" + border;
        if (slicedCache.TryGetValue(key, out var c)) return c;
        var s = Get(path);
        Sprite r = null;
        if (s != null)
            r = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), s.pixelsPerUnit, 0,
                              SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        slicedCache[key] = r;
        return r;
    }

    static Material additive;
    static bool additiveTried;

    /// <summary>
    /// Material de mistura aditiva para luzes (shader Rumo/SpriteAdditive em
    /// Resources/Shaders). Null se o shader nao estiver disponivel; nesse
    /// caso as luzes usam o material padrao de sprite.
    /// </summary>
    public static Material AdditiveMaterial
    {
        get
        {
            if (!additiveTried)
            {
                additiveTried = true;
                var sh = Resources.Load<Shader>("Shaders/SpriteAdditive");
                if (sh == null) sh = Shader.Find("Rumo/SpriteAdditive");
                if (sh != null && sh.isSupported) additive = new Material(sh) { name = "SpriteAdditive" };
            }
            return additive;
        }
    }

    public static AudioClip Clip(string name)
    {
        if (clips.TryGetValue(name, out var c)) return c;
        c = Resources.Load<AudioClip>("Audio/" + name);
        if (c == null) Debug.LogWarning("[Art] Audio nao encontrado: " + name);
        else if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();   // necessario no WebGL
        clips[name] = c;
        return c;
    }

    /// <summary>
    /// Sprites com pivot embaixo (ficam "em pe" no chao). Tambem usado pelo
    /// PixelArtImporter do Editor, para as duas regras nunca divergirem.
    /// Mosaicos de chao/parede e plataformas flutuantes usam o centro.
    /// </summary>
    public static bool UsesBottomPivot(string path)
    {
        if (path.StartsWith("Props/"))
        {
            string n = path.Substring(6);
            return !(n.EndsWith("_top") || n.EndsWith("_fill") || n.StartsWith("wall_")
                     || n.StartsWith("plat_") || n == "ledge");
        }
        return path.StartsWith("Player/") || path.StartsWith("Enemies/") || path.StartsWith("Bosses/")
            || path.StartsWith("NPC/") || path.StartsWith("Items/juice");
    }

    /// <summary>Cria um GameObject com SpriteRenderer.</summary>
    public static SpriteRenderer MakeSprite(string name, Sprite sprite, Transform parent, Vector3 pos, int order)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }
}

/// <summary>Ordens de desenho (sorting order) usadas no jogo.</summary>
public static class Layers
{
    public const int Background = -100;
    public const int BackgroundOver = -99;
    public const int DecorFar = -60;
    public const int DecorNear = -30;
    public const int Ground = -20;
    public const int Platform = -10;
    public const int Item = 0;
    public const int Npc = 4;
    public const int Enemy = 5;
    public const int Boss = 6;
    public const int Player = 10;
    public const int Projectile = 15;
    public const int Fx = 30;
    public const int Bubble = 40;
    public const int Text = 60;
}

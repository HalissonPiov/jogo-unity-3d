using UnityEngine;

/// <summary>
/// Sombra de contato suave sob personagens, inimigos e chefes. A cada quadro
/// procura o chao (ou plataforma) logo abaixo e encolhe/clareia a sombra
/// conforme a altura, o que ajuda a ler pulos e da peso aos personagens.
/// Fica fora da hierarquia do dono para nao herdar espelhamento/escala.
/// </summary>
public class BlobShadow : MonoBehaviour
{
    const float MaxHeight = 5f;

    Transform owner;
    SpriteRenderer ownerSr;
    Collider2D[] ownCols;
    SpriteRenderer sr;
    float width, baseAlpha;
    bool hasFixedGround;
    float fixedGround;

    public static BlobShadow Attach(Component owner, float width, float alpha = 0.55f)
    {
        var go = new GameObject("Sombra");
        if (owner.transform.parent != null) go.transform.SetParent(owner.transform.parent, false);
        var s = go.AddComponent<BlobShadow>();
        s.owner = owner.transform;
        s.ownerSr = owner.GetComponent<SpriteRenderer>();
        s.ownCols = owner.GetComponentsInChildren<Collider2D>(true);
        s.width = width;
        s.baseAlpha = alpha;
        s.sr = go.AddComponent<SpriteRenderer>();
        s.sr.sprite = Art.Get("Soft/shadow");
        s.sr.color = new Color(0f, 0f, 0f, alpha);
        s.sr.sortingOrder = Layers.Platform + 1;
        s.sr.enabled = false;
        return s;
    }

    /// <summary>Usa uma altura de chao fixa (cenas sem colisores).</summary>
    public BlobShadow OnFloor(float y)
    {
        hasFixedGround = true;
        fixedGround = y;
        return this;
    }

    void LateUpdate()
    {
        if (owner == null) { Destroy(gameObject); return; }
        bool visible = ownerSr == null || (ownerSr.enabled && ownerSr.gameObject.activeInHierarchy);
        float gy = fixedGround;
        bool onFloor = true;
        bool found = hasFixedGround || FindGround(out gy, out onFloor);
        if (!visible || !found || sr.sprite == null) { sr.enabled = false; return; }

        float h = Mathf.Max(0f, owner.position.y - gy);
        float k = 1f - Mathf.Clamp01(h / MaxHeight);
        sr.enabled = k > 0.02f;
        float native = sr.sprite.bounds.size.x;
        float s = width * (0.55f + 0.45f * k) / native;
        sr.transform.localScale = new Vector3(s, s * 1.8f, 1f);
        // no piso, a sombra cai sobre a faixa do chao; em plataformas, logo acima do topo
        sr.transform.position = new Vector3(owner.position.x, gy + (onFloor ? -0.12f : 0.02f), 0f);
        float ownerA = ownerSr != null ? ownerSr.color.a : 1f;
        sr.color = new Color(0f, 0f, 0f, baseAlpha * (0.35f + 0.65f * k) * ownerA);
        // no chao fica atras dos objetos; em cima de caixas/plataformas, sobre elas
        sr.sortingOrder = onFloor ? Layers.Ground + 1 : Layers.Platform + 1;
    }

    bool FindGround(out float gy, out bool floor)
    {
        Vector2 from = (Vector2)owner.position + Vector2.up * 0.15f;
        var hits = Physics2D.RaycastAll(from, Vector2.down, 14f);
        foreach (var h in hits)
        {
            var c = h.collider;
            if (c == null || c.isTrigger || System.Array.IndexOf(ownCols, c) >= 0) continue;
            var sg = c.GetComponent<SolidGround>();
            if (sg == null || h.point.y > from.y - 0.05f) continue;
            gy = h.point.y;
            floor = sg.isFloor;
            return true;
        }
        gy = 0f;
        floor = true;
        return false;
    }
}

/// <summary>
/// Luz suave (sprite radial com mistura aditiva): lampadas, monitores, LEDs,
/// maquina de suco e pontos. Pode pulsar ou tremeluzir.
/// </summary>
public class Glow : MonoBehaviour
{
    SpriteRenderer sr;
    Color baseColor;
    float flicker, pulse, speed, seed;

    public static SpriteRenderer Add(Transform parent, Vector3 pos, Color color, float size, int order,
                                     float flicker = 0f, float pulse = 0f, float speed = 2f)
    {
        var sr = Art.MakeSprite("Luz", Art.Get("Soft/glow"), parent, pos, order);
        var mat = Art.AdditiveMaterial;
        if (mat != null) sr.sharedMaterial = mat;
        sr.color = color;
        if (sr.sprite != null)
        {
            float s = size / sr.sprite.bounds.size.x;
            Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;
            sr.transform.localScale = new Vector3(s / Mathf.Max(0.01f, ps.x), s / Mathf.Max(0.01f, ps.y), 1f);
        }
        if (flicker > 0f || pulse > 0f)
        {
            var g = sr.gameObject.AddComponent<Glow>();
            g.sr = sr;
            g.baseColor = color;
            g.flicker = flicker;
            g.pulse = pulse;
            g.speed = speed;
            g.seed = Random.value * 10f;
        }
        return sr;
    }

    void Update()
    {
        float t = Time.time * speed + seed;
        float k = 1f + pulse * Mathf.Sin(t) - flicker * Mathf.PerlinNoise(t * 3f, seed);
        var c = baseColor;
        c.a = Mathf.Clamp01(baseColor.a * k);
        sr.color = c;
    }
}

/// <summary>
/// Atmosfera da cena, presa a camera: neblina de profundidade sobre a foto de
/// fundo (separa o cenario da jogabilidade sem apagar a foto), raios de luz
/// aditivos que balancam devagar e particulas no ar (polen, poeira...).
/// Tudo fica atras dos personagens, entao nao altera a aparencia deles.
/// </summary>
[DefaultExecutionOrder(110)]
public class Atmosphere : MonoBehaviour
{
    class Ray { public SpriteRenderer sr; public float x, angle, width, phase; }

    SpriteRenderer haze;
    Ray[] rays = new Ray[0];
    ParticleSystem motes;
    Color rayColor;
    float hazeHeight;

    public static Atmosphere Create(string key, Transform parent)
    {
        var go = new GameObject("Atmosfera");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<Atmosphere>();
        a.Build(key);
        return a;
    }

    void Build(string key)
    {
        // valores por cenario: cor da neblina, raios (posicao x na tela -1..1,
        // inclinacao, largura) e particulas
        Color hazeColor = new Color(0.85f, 0.9f, 1f, 0.16f);
        hazeHeight = 0.45f;
        rayColor = new Color(1f, 0.95f, 0.8f, 0.17f);
        float[][] rayDefs = { new[] { -0.55f, 18f, 0.22f }, new[] { -0.15f, 18f, 0.14f }, new[] { 0.3f, 18f, 0.26f } };
        Color moteColor = new Color(1f, 1f, 0.85f, 0.55f);
        float moteRate = 5f, moteDrift = 0.25f, moteRise = 0.05f;
        switch (key)
        {
            case "tras":
                hazeColor = new Color(0.55f, 0.55f, 0.62f, 0.22f);
                rayColor = new Color(1f, 0.92f, 0.78f, 0.12f);
                moteColor = new Color(0.9f, 0.86f, 0.8f, 0.4f);
                moteRate = 9f; moteDrift = 0.4f;
                break;
            case "lab":
                hazeColor = new Color(0.78f, 0.88f, 1f, 0.14f);
                rayColor = new Color(0.85f, 0.95f, 1f, 0.15f);
                rayDefs = new[] { new[] { -0.6f, 0f, 0.2f }, new[] { -0.1f, 0f, 0.2f }, new[] { 0.45f, 0f, 0.2f } };
                moteColor = new Color(0.9f, 0.96f, 1f, 0.45f);
                moteRate = 7f; moteDrift = 0.1f; moteRise = 0.12f;
                break;
            case "cantina":
                hazeColor = new Color(1f, 0.85f, 0.7f, 0.14f);
                rayColor = new Color(1f, 0.86f, 0.62f, 0.15f);
                moteColor = new Color(1f, 0.95f, 0.85f, 0.4f);
                moteRate = 4f; moteRise = 0.2f;
                break;
            case "auditorio":
                hazeColor = new Color(0.4f, 0.3f, 0.5f, 0.12f);
                rayColor = new Color(1f, 0.95f, 0.8f, 0.2f);
                rayDefs = new[] { new[] { -0.7f, -22f, 0.12f }, new[] { 0f, 0f, 0.12f }, new[] { 0.7f, 22f, 0.12f } };
                moteColor = new Color(1f, 0.85f, 0.4f, 0.7f);
                moteRate = 10f; moteRise = -0.3f;
                break;
        }

        haze = Art.MakeSprite("Neblina", Art.Get("Soft/haze"), transform, Vector3.zero, Layers.Background + 10);
        haze.color = hazeColor;

        var mat = Art.AdditiveMaterial;
        rays = new Ray[rayDefs.Length];
        for (int i = 0; i < rayDefs.Length; i++)
        {
            var sr = Art.MakeSprite("RaioDeLuz", Art.Get("Soft/ray"), transform, Vector3.zero, Layers.Background + 20);
            if (mat != null) sr.sharedMaterial = mat;
            rays[i] = new Ray { sr = sr, x = rayDefs[i][0], angle = rayDefs[i][1], width = rayDefs[i][2], phase = i * 1.7f };
        }

        motes = CreateMotes(moteColor, moteRate, moteDrift, moteRise);
    }

    ParticleSystem CreateMotes(Color color, float rate, float drift, float rise)
    {
        var go = new GameObject("Particulas");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(20f, 12f, 0.1f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-drift, drift);
        vel.y = new ParticleSystem.MinMaxCurve(rise - 0.08f, rise + 0.08f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.3f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var tex = Art.Get("Soft/mote");
        var shader = Art.AdditiveMaterial != null ? Art.AdditiveMaterial.shader : Shader.Find("Sprites/Default");
        var m = new Material(shader);
        if (tex != null) m.mainTexture = tex.texture;
        rend.material = m;
        rend.sortingOrder = Layers.DecorNear + 5;
        ps.Play();
        return ps;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float viewH = cam.orthographicSize * 2f;
        float viewW = viewH * cam.aspect;
        Vector3 c = cam.transform.position;
        float t = Time.time;

        if (haze != null && haze.sprite != null)
        {
            Vector2 n = haze.sprite.bounds.size;
            float h = viewH * hazeHeight;
            haze.transform.localScale = new Vector3((viewW + 2f) / n.x, h / n.y, 1f);
            haze.transform.position = new Vector3(c.x, c.y - viewH / 2f + h / 2f, 0f);
        }

        foreach (var r in rays)
        {
            if (r.sr.sprite == null) continue;
            Vector2 n = r.sr.sprite.bounds.size;
            float len = viewH * 1.25f;
            r.sr.transform.localScale = new Vector3(viewW * r.width / n.x, len / n.y, 1f);
            float ang = r.angle + Mathf.Sin(t * 0.25f + r.phase) * 2.5f;
            r.sr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            // o topo do feixe fica acima da tela; o centro desce na direcao da inclinacao
            Vector3 top = new Vector3(c.x + r.x * viewW / 2f, c.y + viewH / 2f + 0.5f, 0f);
            Vector3 dir = Quaternion.Euler(0f, 0f, ang) * Vector3.down;
            r.sr.transform.position = top + dir * (len / 2f);
            var col = rayColor;
            col.a *= 0.75f + 0.25f * Mathf.Sin(t * 0.6f + r.phase * 2f);
            r.sr.color = col;
        }

        if (motes != null)
        {
            motes.transform.position = new Vector3(c.x, c.y, 0f);
            var shape = motes.shape;
            shape.scale = new Vector3(viewW + 2f, viewH + 1f, 0.1f);
        }
    }
}

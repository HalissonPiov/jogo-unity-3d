using UnityEngine;

/// <summary>
/// Efeitos visuais simples criados por codigo: explosoes de particulas
/// (ParticleSystem com textura de pixel), brilhos, fogos de artificio e
/// textos flutuantes.
/// </summary>
public static class FX
{
    static Material pixelMat;
    static Material sparkleMat;

    static Material MakeMat(string spritePath)
    {
        var sprite = Art.Get(spritePath);
        var shader = Shader.Find("Sprites/Default");
        var mat = new Material(shader);
        if (sprite != null) mat.mainTexture = sprite.texture;
        return mat;
    }

    static Material PixelMat => pixelMat != null ? pixelMat : (pixelMat = MakeMat("FX/pixel"));
    static Material SparkleMat => sparkleMat != null ? sparkleMat : (sparkleMat = MakeMat("FX/sparkle"));

    static ParticleSystem Create(Vector3 pos, Material mat, Color a, Color b, int count, float speed,
                                 float size, float life, float gravity, float radius, bool loop = false)
    {
        var go = new GameObject("FX");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = loop ? 1f : 0.25f;
        main.loop = loop;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;
        if (!loop) main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        if (loop)
        {
            emission.rateOverTime = count;
        }
        else
        {
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = mat;
        rend.sortingOrder = Layers.Fx;

        ps.Play();
        return ps;
    }

    /// <summary>Explosao de "pixels" (impacto, papel rasgado, cura...).</summary>
    public static void Burst(Vector3 pos, Color color, int count = 14, float speed = 4f, float size = 0.14f,
                             float life = 0.5f, float gravity = 1f)
    {
        Create(pos, PixelMat, color, Color.Lerp(color, Color.white, 0.4f), count, speed, size, life, gravity, 0.1f);
    }

    public static void Sparkle(Vector3 pos, Color color, int count = 10, float speed = 2.5f)
    {
        Create(pos, SparkleMat, color, Color.white, count, speed, 0.3f, 0.8f, -0.1f, 0.4f);
    }

    public static void Firework(Vector3 pos)
    {
        Color c = Color.HSVToRGB(Random.value, 0.8f, 1f);
        Color c2 = Color.HSVToRGB(Random.value, 0.6f, 1f);
        Create(pos, PixelMat, c, c2, 70, 6f, 0.18f, 1.3f, 0.5f, 0.05f);
        Create(pos, SparkleMat, Color.white, c, 12, 3f, 0.35f, 1.0f, 0.2f, 0.1f);
    }

    /// <summary>Particulas continuas presas a um objeto (aura do bonus da Adilg).</summary>
    public static ParticleSystem Aura(Transform parent, Color color)
    {
        var ps = Create(parent.position + Vector3.up, SparkleMat, color, Color.white, 14, 1.2f, 0.25f, 0.8f, -0.3f, 0.6f, true);
        ps.transform.SetParent(parent, true);
        return ps;
    }

    public static void FloatText(Vector3 pos, string text, Color color, float scale = 1f)
    {
        var go = new GameObject("FloatText");
        go.transform.position = pos;
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIManager.UIFont;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = 0.06f * scale;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        if (tm.font != null) mr.material = tm.font.material;
        mr.sortingOrder = Layers.Text;
        go.AddComponent<FloatAway>();
    }
}

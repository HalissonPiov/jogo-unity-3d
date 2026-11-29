using UnityEngine;

/// <summary>Faz um texto flutuante subir e desaparecer.</summary>
public class FloatAway : MonoBehaviour
{
    public float duration = 1.1f;
    public float speed = 1.4f;
    float t;
    TextMesh tm;
    Color baseColor;

    void Start()
    {
        tm = GetComponent<TextMesh>();
        if (tm != null) baseColor = tm.color;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position += Vector3.up * speed * Time.deltaTime;
        if (tm != null)
        {
            var c = baseColor;
            c.a = Mathf.Clamp01(1f - (t / duration) * (t / duration));
            tm.color = c;
        }
        if (t >= duration) Destroy(gameObject);
    }
}

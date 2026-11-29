using System.Collections;
using UnityEngine;

/// <summary>
/// Cena de encerramento no auditorio: o personagem caminha ate o centro, o
/// diretor (personagem corpulento) entrega o diploma, fogos de artificio,
/// musica de comemoracao e a mensagem de vitoria com opcao de reiniciar.
/// </summary>
public static class GraduationScene
{
    public static IEnumerator Play(StageManager sm)
    {
        var gm = GameManager.I;
        var ui = gm.UI;
        yield return ui.Fade(1f, 0.8f);

        sm.ClearStage();
        gm.Player.SetVisible(false);
        gm.Player.ControlEnabled = false;
        ui.ShowHUD(false);

        const float H = 12f;
        Rect r = sm.CreateBackground("auditorio", H, out _);
        gm.Cam.ShowRect(r, true);
        Rect view = gm.Cam.CoverView(r);   // parte da foto que aparece (sem bordas)
        float floorY = Mathf.Max(r.yMin + H * 0.13f, view.yMin + 0.4f);
        string id = gm.CharacterId;

        var hero = Art.MakeSprite("Formando", Art.Get("Player/" + id + "_idle0"), sm.Root,
                                  new Vector3(view.xMin + 1.5f, floorY, 0f), Layers.Player);
        hero.transform.localScale = Vector3.one * 1.3f;
        var heroAnim = hero.gameObject.AddComponent<SpriteAnimator>();
        heroAnim.Play(Art.List("Player/" + id + "_run0", "Player/" + id + "_run1", "Player/" + id + "_run2", "Player/" + id + "_run3"), 10f);

        var dean = Art.MakeSprite("Diretor", Art.Get("NPC/dean0"), sm.Root,
                                  new Vector3(view.xMax + 2f, floorY, 0f), Layers.Npc);
        dean.transform.localScale = Vector3.one * 1.4f;
        dean.flipX = true;
        Atmosphere.Create("auditorio", sm.Root);
        BlobShadow.Attach(hero, 1.1f).OnFloor(floorY);
        BlobShadow.Attach(dean, 1.6f).OnFloor(floorY);

        gm.Audio.Music("music_grad");
        yield return ui.Fade(0f, 0.8f);

        // formando caminha ate o centro
        Vector3 heroTarget = new Vector3(r.center.x - 1.6f, floorY, 0f);
        while ((hero.transform.position - heroTarget).sqrMagnitude > 0.0004f)
        {
            hero.transform.position = Vector3.MoveTowards(hero.transform.position, heroTarget, 3.2f * Time.deltaTime);
            yield return null;
        }
        heroAnim.Play(Art.List("Player/" + id + "_idle0", "Player/" + id + "_idle1"), 2f);

        // diretor chega
        Vector3 deanTarget = new Vector3(r.center.x + 1.6f, floorY, 0f);
        while ((dean.transform.position - deanTarget).sqrMagnitude > 0.0004f)
        {
            dean.transform.position = Vector3.MoveTowards(dean.transform.position, deanTarget, 2.6f * Time.deltaTime);
            dean.transform.position += Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.02f;
            yield return null;
        }
        dean.transform.position = deanTarget;
        var bubble = Art.MakeSprite("Balao", Art.Get("UI/bubble_dean"), sm.Root,
                                    deanTarget + Vector3.up * 3.9f, Layers.Bubble);
        yield return new WaitForSeconds(1.2f);

        // entrega do diploma
        dean.sprite = Art.Get("NPC/dean1");
        gm.Audio.Play("select", 1f, 0f);
        var diploma = Art.MakeSprite("Diploma", Art.Get("Items/diploma"), sm.Root,
                                     deanTarget + new Vector3(-1.0f, 1.7f, 0f), Layers.Fx);
        diploma.transform.localScale = Vector3.one * 1.5f;
        yield return new WaitForSeconds(0.6f);
        Vector3 dFrom = diploma.transform.position;
        Vector3 dTo = heroTarget + new Vector3(0.6f, 1.6f, 0f);
        float t = 0f;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            float k = t / 0.9f;
            diploma.transform.position = Vector3.Lerp(dFrom, dTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
            diploma.transform.Rotate(0, 0, 360f * Time.deltaTime);
            yield return null;
        }
        diploma.transform.rotation = Quaternion.identity;
        diploma.transform.SetParent(hero.transform, true);
        dean.sprite = Art.Get("NPC/dean0");
        Object.Destroy(bubble.gameObject);

        // comemoracao
        gm.Audio.Play("victory", 1f, 0f);
        heroAnim.Play(Art.List("Player/" + id + "_grad0", "Player/" + id + "_grad1"), 3f);
        FX.Sparkle(hero.bounds.center, new Color(1f, 0.9f, 0.4f), 30, 4f);
        ui.ShowVictory();

        Vector3 heroBase = hero.transform.position;
        float fwTimer = 0f;
        float time = 0f;
        while (true)
        {
            time += Time.deltaTime;
            hero.transform.position = heroBase + Vector3.up * Mathf.Abs(Mathf.Sin(time * 4f)) * 0.5f;
            fwTimer -= Time.deltaTime;
            if (fwTimer <= 0f)
            {
                fwTimer = Random.Range(0.35f, 0.8f);
                FX.Firework(new Vector3(Random.Range(r.xMin + 1.5f, r.xMax - 1.5f), Random.Range(r.center.y, r.yMax - 1f)));
                gm.Audio.Play("firework", 0.5f, 0.25f);
            }
            yield return null;
        }
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// Evento especial apos a fase 2:
///  1. fundo suspensao.png;
///  2. personagem (louco.png) flutuando no centro com o balao
///     "Me da prejuizo pra ver...", durante 5 s;
///  3. uma viatura policial pixelizada chega e o leva embora;
///  4. o fundo muda suavemente (crossfade) para retorno.png por ~5 s.
/// </summary>
public static class SuspensionEvent
{
    public static IEnumerator Play(StageManager sm)
    {
        var gm = GameManager.I;
        var ui = gm.UI;
        gm.SetCutscene(true);
        yield return ui.Fade(1f, 0.6f);

        sm.ClearStage();
        gm.Player.SetVisible(false);
        gm.Player.ControlEnabled = false;
        ui.ShowHUD(false);
        gm.Audio.StopMusic();

        const float H = 12f;
        Rect r1 = sm.CreateBackground("suspensao", H, out var bg1);
        gm.Cam.ShowRect(r1, true);
        // area realmente visivel (a camera corta o que sobra para nao ter bordas)
        Rect view = gm.Cam.CoverView(r1);

        float floorY = view.yMin + 0.8f;
        Vector3 center = new Vector3(view.center.x, view.yMin + view.height * 0.3f, 0f);
        var louco = Art.MakeSprite("Louco", Art.Get("NPC/louco0"), sm.Root, center, Layers.Npc);
        BlobShadow.Attach(louco, 1.2f).OnFloor(floorY);
        louco.gameObject.AddComponent<SpriteAnimator>().Play(Art.Frames("NPC/louco", 2), 1.5f);
        louco.transform.localScale = Vector3.one * 1.4f;
        var bubble = Art.MakeSprite("Balao", Art.Get("UI/bubble_louco"), louco.transform,
                                    center + Vector3.up * 3.4f, Layers.Bubble);
        bubble.transform.localScale = Vector3.one * 0.85f;

        yield return ui.Fade(0f, 0.8f);

        // 5 segundos flutuando no centro
        float t = 0f;
        while (t < 5f)
        {
            t += Time.deltaTime;
            louco.transform.position = center + Vector3.up * Mathf.Sin(t * 2.2f) * 0.25f;
            yield return null;
        }
        bubble.enabled = false;

        // viatura chega
        var siren = gm.Audio.PlayLoop("siren", 0.6f);
        var car = Art.MakeSprite("Viatura", Art.Get("NPC/police0"), sm.Root,
                                 new Vector3(view.xMin - 4f, floorY, 0f), Layers.Npc + 1);
        car.gameObject.AddComponent<SpriteAnimator>().Play(Art.Frames("NPC/police", 2), 6f);
        car.transform.localScale = Vector3.one * 1.6f;
        BlobShadow.Attach(car, 4.2f, 0.5f).OnFloor(floorY);
        Vector3 stop = new Vector3(center.x - 0.3f, floorY, 0f);
        while (car.transform.position.x < stop.x)
        {
            car.transform.position = Vector3.MoveTowards(car.transform.position, stop, 6f * Time.deltaTime);
            louco.transform.position = center + Vector3.up * Mathf.Sin(Time.time * 2.2f) * 0.25f;
            yield return null;
        }
        gm.Cam.Shake(0.15f, 0.1f);
        yield return new WaitForSeconds(0.5f);

        // personagem entra na viatura
        Vector3 from = louco.transform.position;
        Vector3 into = car.transform.position + Vector3.up * 1.0f;
        Vector3 s0 = louco.transform.localScale;
        t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float k = t / 0.8f;
            louco.transform.position = Vector3.Lerp(from, into, k);
            louco.transform.localScale = s0 * (1f - k);
            yield return null;
        }
        Object.Destroy(louco.gameObject);
        gm.Audio.Play("whoosh");
        yield return new WaitForSeconds(0.4f);

        // viatura vai embora
        Vector3 exit = new Vector3(view.xMax + 5f, floorY, 0f);
        while (car.transform.position.x < exit.x)
        {
            car.transform.position = Vector3.MoveTowards(car.transform.position, exit, 9f * Time.deltaTime);
            yield return null;
        }
        gm.Audio.StopLoop(siren);

        // crossfade suave para retorno.png, que cobre a mesma area visivel
        // (escala uniforme: corta o excesso em vez de esticar ou deixar bordas)
        var bg2 = sm.CreateCoverBackground("retorno", view, Layers.BackgroundOver);
        bg2.color = new Color(1f, 1f, 1f, 0f);
        t = 0f;
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 1.8f);
            bg2.color = new Color(1f, 1f, 1f, k);
            bg1.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
        }
        gm.Audio.Music("music_menu");
        yield return new WaitForSeconds(5f);

        yield return ui.Fade(1f, 0.8f);
        ui.ShowHUD(true); // o jogador reaparece quando a Fase 3 for montada
    }
}

using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Modo de captura para desenvolvimento: so liga quando o executavel e aberto
/// com "-autoshot &lt;pasta&gt;". Passa pelo menu e pelas quatro fases, salva
/// capturas de tela e fecha o jogo. Nao afeta o jogo normal.
/// </summary>
public class DevCapture : MonoBehaviour
{
    string dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] != "-autoshot") continue;
            var go = new GameObject("DevCapture");
            DontDestroyOnLoad(go);
            go.AddComponent<DevCapture>().dir = args[i + 1];
            return;
        }
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        // abertura: frase, logotipo e letreiro
        yield return new WaitForSeconds(2.5f);
        yield return Shot("0_intro_frase");
        yield return new WaitForSeconds(4.5f);
        yield return Shot("0_intro_logo");
        yield return new WaitForSeconds(14f);
        yield return Shot("0_intro_letreiro");
        if (IntroCrawl.Current != null) IntroCrawl.Current.Skip();
        yield return new WaitForSeconds(2.5f);
        yield return Shot("0_menu");
        GameManager.I.UI.ShowHelp(true);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("0_menu_ajuda");
        GameManager.I.UI.ShowHelp(false);
        float[][] spots = { new[] { 8f, 30f, 55f }, new[] { 10f, 40f, 70f }, new[] { 12f, 45f, 80f }, new[] { 6f } };
        for (int stage = 1; stage <= 4; stage++)
        {
            var gm = GameManager.I;
            gm.startStage = stage;
            gm.StartGame();
            yield return new WaitForSeconds(3.2f);
            for (int k = 0; k < spots[stage - 1].Length; k++)
            {
                gm = GameManager.I;
                if (gm.Player != null) gm.Player.Teleport(new Vector2(spots[stage - 1][k], 0.05f));
                yield return new WaitForSeconds(1.6f);
                yield return Shot("fase" + stage + "_" + k);
            }
            if (stage == 1)
            {
                GameManager.I.Player.SetCelebrating(true);
                yield return new WaitForSeconds(0.35f);
                yield return Shot("fase1_rebolando");
                GameManager.I.Player.SetCelebrating(false);
                GameManager.I.Pause();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("fase1_pausa");
                GameManager.I.Resume();
                GameManager.I.GameOver(false);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("fase1_gameover");
            }
            GameManager.I.BackToMenu();
            yield return new WaitForSeconds(1.5f);
        }
        Application.Quit();
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        // le a tela e grava um TGA sem compressao (nao depende de modulos extras)
        int w = Screen.width, h = Screen.height;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        var px = tex.GetPixels32();
        Destroy(tex);
        using (var fs = new FileStream(Path.Combine(dir, name + ".tga"), FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write(new byte[] { 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
            bw.Write((short)w);
            bw.Write((short)h);
            bw.Write((byte)24);
            bw.Write((byte)0);
            foreach (var c in px) { bw.Write(c.b); bw.Write(c.g); bw.Write(c.r); }
        }
        yield return null;
    }
}

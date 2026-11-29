using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Garante que o jogo funcione ao apertar Play em qualquer cena: se nao houver
/// um GameManager, cria um automaticamente (tambem apos recarregar a cena).
/// Toda a montagem do jogo (camera, interface, fases, jogador) e feita por
/// codigo a partir do GameManager.
/// </summary>
public static class GameBootstrap
{
    static bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (scene, mode) => EnsureGame();
        }
        EnsureGame();
    }

    static void EnsureGame()
    {
        if (GameManager.I != null) return;
        new GameObject("Game").AddComponent<GameManager>();
    }
}

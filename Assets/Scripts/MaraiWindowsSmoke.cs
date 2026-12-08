#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

// Opt-in smoke test exercised by the Windows runner using the packaged player.
public sealed class MaraiWindowsSmoke : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-marai-smoke")>=0)
            new GameObject("Teste do jogador Windows").AddComponent<MaraiWindowsSmoke>();
    }

    IEnumerator Start()
    {
        var game=FindAnyObjectByType<OZGame>();
        for(int i=0;i<120 && game && !game.Player;i++)yield return null;
        try
        {
            if(!game || !game.Player || !game.GetComponent<OZLobby>() || !game.GetComponent<OZHud>())
                throw new InvalidOperationException("Lobby ou jogador indisponível");
            game.Begin(OZGame.Mode.Treino);
            if(!game.Playing || game.Contestants.Count!=5)
                throw new InvalidOperationException("Falha ao abrir o treinamento");
            game.Powers.Select(2);
            if(!game.Powers.Cast(true) || !game.Powers.Hidden || game.Powers.Charge!=50)
                throw new InvalidOperationException("Poder do Dublê indisponível");
            game.Powers.BreakCloak();
            game.SetWeapon(1);
        }
        catch(Exception e){Debug.LogException(e);Application.Quit(1);yield break;}

        for(int i=0;i<12;i++)yield return null;
        var floor=game.Player.GetComponent<CharacterController>();
        if(!game.Playing || game.Player.Dead || game.Powers.Hidden || game.Weapon!=1 ||
           !floor || !floor.isGrounded || !game.view || !game.view.enabled)
        {
            Debug.LogError("MARAI_WINDOWS_FAIL: física, câmera ou equipamento no treinamento");
            Application.Quit(1);
            yield break;
        }
        Debug.Log("MARAI_WINDOWS_PASS: lobby, treino com 5 participantes, poder, arma, câmera e solo");
        Application.Quit(0);
    }
}
#endif

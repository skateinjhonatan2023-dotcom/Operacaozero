using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Only loaded into a disposable copy of the released Windows player.
[DefaultExecutionOrder(-5)]
public sealed class MaraiPreview : MonoBehaviour
{
    const int Rate=20, End=360;
    const int Play=54, Walk=83, Jump=138, Flight=185, Map=258, CloseMap=330;
    int frame=-1;
    OZGame game;
    OZHud hud;
    Vector3 startPosition;
    FieldInfo expanded;
    string output;

    public static void Install()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-marai-preview")>=0)
            new GameObject("Gravador de prévia").AddComponent<MaraiPreview>();
    }

    void Update()
    {
        if(frame<0 || !game || !game.Playing)return;
        game.Look=Vector2.zero;
        if(frame>=Play+2 && frame<Walk)game.Look=new Vector2(12,0);
        if(frame>=Walk && frame<Map){
            game.Move=Vector2.up;
            game.Sprint=frame>=Walk+23;
            if(frame<Jump)game.Look=new Vector2(2,0);
            if(frame==Jump)game.Jump=true;
            if(frame==Flight)game.MainPower=true;
        }else{game.Move=Vector2.zero;game.Sprint=false;}
    }

    IEnumerator Start()
    {
        output=Environment.GetEnvironmentVariable("MARAI_PREVIEW_DIR");
        if(string.IsNullOrEmpty(output))yield break;
        Directory.CreateDirectory(output);
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;
        game=UnityEngine.Object.FindAnyObjectByType<OZGame>();
        for(int i=0;i<150 && (!game || !game.Player);i++)yield return null;
        if(!game || !game.Player){Debug.LogError("PREVIEW: game not initialized");Application.Quit(2);yield break;}
        hud=game.GetComponent<OZHud>();
        expanded=typeof(OZHud).GetField("expanded",BindingFlags.Instance|BindingFlags.NonPublic);
        Time.captureFramerate=Rate;
        var eof=new WaitForEndOfFrame();
        for(int i=0;i<8;i++)yield return eof;
        var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        for(frame=0;frame<End;frame++){
            if(frame==Play){game.Begin(OZGame.Mode.Treino);startPosition=game.Player.transform.position;}
            if(frame==Map)expanded.SetValue(hud,true);
            if(frame==CloseMap)expanded.SetValue(hud,false);
            yield return eof;
            screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0,false);
            screen.Apply(false,false);
            File.WriteAllBytes(Path.Combine(output,frame.ToString("D4")+".jpg"),screen.EncodeToJPG(86));
        }
        float distance=Vector3.Distance(startPosition,game.Player.transform.position);
        Debug.Log("PREVIEW: frames="+frame+" distance="+distance+" GPU="+SystemInfo.graphicsDeviceName);
        Application.Quit(distance>1 && game.Playing?0:3);
    }
}

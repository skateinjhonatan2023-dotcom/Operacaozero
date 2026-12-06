using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class MaraiChecks
{
    static void Require(bool value,string reason)
    {
        if(!value)throw new InvalidOperationException("Marai: "+reason);
    }

    internal static void Validate(OZGame source)
    {
        var chart=UnityEngine.Object.FindAnyObjectByType<OZMapChart>();
        Require(chart && chart.image && chart.regions.Length==10 && chart.districts.Length==10,"regiões do mapa");
        Require(UnityEngine.Object.FindObjectsByType<OZVehicle>(FindObjectsSortMode.None).Count(v=>v.Watercraft)==3,"frota de jet skis");
        var rig=source.soldier.GetComponent<OZFieldRig>();
        Require(rig && rig.heroFabrics.Length==4 && rig.heroFabrics.All(t=>t && t.width==512 && t.height==512) &&
            rig.heroFabrics.Distinct().Count()==4,"quatro estampas de roupa");
        foreach(var skin in source.soldier.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach(var material in skin.sharedMaterials)
                Require(material && material.shader && material.shader.name=="Universal Render Pipeline/Lit" &&
                    !UnityEditor.ShaderUtil.ShaderHasError(material.shader),"material do herói");
        float radius=1;
        for(int t=0;t<=1200;t++){
            float next=MaraiRules.RadiusFraction(t);
            Require(next<=radius && next>=0,"a zona voltou a crescer");
            radius=next;
        }
        Require(radius==0,"zona aos vinte minutos");
        for(int month=1;month<=12;month++){
            var rally=new MaraiFestival(month);
            for(int i=0;i<3;i++)Require(rally.Visit(rally.NextPoint),"roteiro da rádio");
            Require(rally.Complete && !rally.Visit(Vector3.zero),"recompensa duplicada");
        }

        var original=SceneManager.GetActiveScene();
        string[] keys={"Marai.Lotacao","Marai.Formation","Marai.Hero"};
        var values=keys.Select(k=>PlayerPrefs.GetInt(k,-1)).ToArray();
        try
        {
            PlayerPrefs.SetInt(keys[0],48);PlayerPrefs.SetInt(keys[1],2);PlayerPrefs.SetInt(keys[2],2);
            CheckMatch(source,original,OZGame.Mode.Treino);
            CheckMatch(source,original,OZGame.Mode.BattleRoyale);
        }
        finally
        {
            for(int i=0;i<keys.Length;i++)
                if(values[i]==-1)PlayerPrefs.DeleteKey(keys[i]);else PlayerPrefs.SetInt(keys[i],values[i]);
        }
        File.WriteAllText("Assets/StreamingAssets/Marai-Teste.txt",
            "Unity Editor: treino iniciado; invisibilidade e energia verificadas; BR iniciou com 48 participantes em 12 equipes; 8 kits representados; aliado protegido; zona encerrou em 1200 s na simulação; 12 roteiros mensais percorridos; mapa e 3 jet skis carregados.");
    }

    static void CheckMatch(OZGame source,Scene original,OZGame.Mode mode)
    {
        var temporary=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(temporary);
        try
        {
            var game=new GameObject("Partida de verificação").AddComponent<OZGame>();
            game.soldier=source.soldier;game.spawns=source.spawns;game.effectsMaterial=source.effectsMaterial;
            game.view=new GameObject("Câmera de verificação").AddComponent<Camera>();
            game.PreparePlayer();
            game.Begin(mode);
            Require(game.Playing && game.Supplies.Any(),"entrada e loot");
            if(mode==OZGame.Mode.Treino)
            {
                Require(game.Contestants.Count==5 && game.Powers.Cast(true),"poder no treino");
                Require(game.Powers.Hidden && game.Powers.Charge==50,"custo da invisibilidade");
                game.Powers.BreakCloak();Require(!game.Powers.Hidden,"retorno à visibilidade");
            }
            else
            {
                Require(game.Deploying && game.Survivors==48,"lotação na largada");
                var teams=game.Contestants.GroupBy(a=>a.team).ToArray();
                Require(teams.Length==12 && teams.All(t=>t.Count()==4),"formação do squad");
                Require(game.Contestants.Select(a=>a.powers.Hero).Distinct().Count()==8,"oito heróis");
                var ally=game.Contestants[1];float old=ally.hp;
                game.Strike(game.Player,ally,200);Require(ally.hp==old && !ally.Dead,"proteção do aliado");
            }
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            EditorSceneManager.CloseScene(temporary,true);
        }
    }
}

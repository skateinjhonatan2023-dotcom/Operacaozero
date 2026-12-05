using System.Collections.Generic;
using UnityEngine;

public sealed partial class OZGame
{
    public readonly List<OZActor> Contestants=new(48);
    public MaraiPowers Powers {get;private set;}
    public bool MainPower,SidePower;
    public MaraiFestival Festival {get;private set;}
    int formationSize;
    readonly RaycastHit[] sightHits=new RaycastHit[16];
    public bool Enemies(OZActor a,OZActor b)=>a && b && a!=b && !a.Dead && !b.Dead && a.team!=b.team;
    void AddContestant(OZActor actor,int hero,int team)
    {
        actor.team=team;actor.powers=actor.gameObject.AddComponent<MaraiPowers>();actor.powers.Bind(this,actor,hero,team);
        if(actor==Player)Powers=actor.powers;
        Contestants.Add(actor);
    }
    public OZActor ClosestRival(OZActor self,float range,bool requireSight,OZActor skip=null,Vector3? origin=null)
    {
        float best=range*range;OZActor selected=null;Vector3 from=origin??self.transform.position;
        foreach(var a in Contestants)
        {
            if(!Enemies(self,a)||a==skip||a.powers.Hidden)continue;
            float distance=(a.transform.position-from).sqrMagnitude;
            if(distance>best || requireSight && !Sight(self,a,range+(from-self.transform.position).magnitude))continue;
            selected=a;best=distance;
        }
        return selected;
    }
    public OZActor HurtAlly(OZActor self,float range,bool shield)
    {
        OZActor target=null;float need=0;
        foreach(var a in Contestants)
        {
            if(!a || a.Dead || a.team!=self.team || (!shield && a==self) || (a.transform.position-self.transform.position).sqrMagnitude>range*range)continue;
            float missing=shield?50-a.armor:100-a.hp;if(missing>need){target=a;need=missing;}
        }
        return target;
    }
    public bool Sight(OZActor from,OZActor to,float range)
    {
        Vector3 origin=from.transform.position+Vector3.up*1.35f, delta=to.transform.position+Vector3.up*1.05f-origin;
        float d=delta.magnitude;if(d>range || d<.001f)return false;
        int n=Physics.RaycastNonAlloc(origin,delta/d,sightHits,d,~0,QueryTriggerInteraction.Ignore);
        if(n>=sightHits.Length)return false;
        for(int i=0;i<n;i++){var a=sightHits[i].collider.GetComponentInParent<OZActor>();if(a!=from && a!=to)return false;}
        return true;
    }
    public Vector3 GroundedPoint(Vector3 pos)
    {
        if(GroundHeight(pos,out float y))pos.y=y+.04f;
        return pos;
    }
    public bool ClearLanding(OZActor a,Vector3 dest)=>GroundHeight(dest,out float y) && y>0 &&
        !Physics.CheckCapsule(dest+Vector3.up*.39f,dest+Vector3.up*1.42f,.31f,~0,QueryTriggerInteraction.Ignore);
    public void Strike(OZActor from,OZActor to,float damage,bool head=false)
    {
        if(!Enemies(from,to))return;
        if(to==Player){BotHit(damage,from.transform.position);return;}
        if(to.Damage(damage,head)&&from==Player)Kills++;
    }
    void PopulateMarai(Mode m)
    {
        formationSize=m==Mode.BattleRoyale?MaraiRules.TeamSize(MaraiRules.Formation):1;
        int count=m==Mode.BattleRoyale?MaraiRules.Entrants-1:4;
        int teams=(count+1+formationSize-1)/formationSize;
        for(int n=1;n<=count;n++)
        {
            int team=n/formationSize;
            int site=m==Mode.BattleRoyale?team*spawns.Length/teams:n;
            Vector3 anchor=spawns[site%spawns.Length].position;
            if(m!=Mode.BattleRoyale&&(anchor-spawns[0].position).sqrMagnitude>130*130)
                anchor=spawns[0].position+Quaternion.Euler(0,n*90,0)*Vector3.forward*24;
            Vector3 local=Quaternion.Euler(0,n*137.5f,0)*Vector3.forward*(team==0?4:2+n%4*2);
            var bot=Spawn(anchor+local);
            AddContestant(bot,(n+MaraiRules.HeroIndex)%8,team);
            bot.gameObject.AddComponent<OZBot>().Init(this,bot);bots.Add(bot);
        }
    }
    bool TeamHasWinner()=>!Contestants.Exists(a=>a && !a.Dead && a.team!=0);
    void AwardMarai(bool won)
    {
        if(mode!=Mode.BattleRoyale)return;
        int awards=1+Mathf.Min(3,Kills)+(won?3:0)+(Festival!=null && Festival.Complete?3:0);
        MaraiRules.Set("Selos",MaraiRules.Stamps+awards);
        if(MaraiRules.League)
        {
            int points=PlayerPrefs.GetInt("Marai.Liga");
            MaraiRules.Set("Liga",Mathf.Max(0,points+(won?30:-4)+Mathf.Min(8,Kills)*3));
        }
    }
    public IEnumerable<OZLoot> Supplies=>loot;
}

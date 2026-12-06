using UnityEngine;
using System.Collections;

public sealed class MaraiPowers : MonoBehaviour
{
    OZGame game;
    OZActor actor;
    CharacterController body;
    public int Hero {get; private set;}
    public int Team {get; private set;}
    public float Charge {get;private set;}=100;
    public float Cooldown=>Mathf.Max(0,secondaryAt-Time.time);
    public bool Hidden=>Time.time<hiddenUntil;
    public bool Stuck=>Time.time<stuckUntil;
    public bool Scanning=>Time.time<scanUntil;
    public bool Flying=>Time.time<flyUntil;
    public bool Surfing=>Time.time<surfUntil;
    public Transform Decoy {get;private set;}
    float secondaryAt,hiddenUntil,flyUntil,surfUntil,stuckUntil,scanUntil,beatAt;
    Vector3 beatSpot;
    Renderer[] costume;
    MaterialPropertyBlock paint;
    public void Bind(OZGame match,OZActor a,int id,int team)
    {
        game=match;actor=a;body=a.GetComponent<CharacterController>();Hero=id;Team=team;
        costume=a.GetComponentsInChildren<Renderer>(true);
        paint=new MaterialPropertyBlock();Dress();costume=a.GetComponentsInChildren<Renderer>(true);
    }
    public void Select(int id){Hero=Mathf.Clamp(id,0,7);Dress();}
    public void Dress()
    {
        if(costume==null)return;
        var rig=actor.GetComponent<OZFieldRig>();
        if(rig)MaraiCostume.Fit(transform,rig.spine,Hero,game.effectsMaterial);
        foreach(var r in costume)
        {
            if(!r || !(r is SkinnedMeshRenderer))continue;
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                if(!materials[i] || !materials[i].name.StartsWith("Operative",System.StringComparison.Ordinal))continue;
                int print=actor==game.Player?PlayerPrefs.GetInt("Marai.Estampa"):Team%4;
                r.GetPropertyBlock(paint,i);
                paint.SetColor("_BaseColor",MaraiRules.Heroes[Hero].Color);
                if(rig && rig.heroFabrics!=null && rig.heroFabrics.Length>0)
                    paint.SetTexture("_BaseMap",rig.heroFabrics[Mathf.Clamp(print,0,rig.heroFabrics.Length-1)]);
                r.SetPropertyBlock(paint,i);
            }
        }
    }
    public void Refill()=>Charge=Mathf.Min(100,Charge+40);
    public void BreakCloak(){if(hiddenUntil==0)return;hiddenUntil=0;Show(true);}
    void Show(bool value){foreach(var r in costume)if(r)r.forceRenderingOff=!value;}
    void Update()
    {
        if(!game || !game.Playing)return;
        if(actor.Dead){if(hiddenUntil!=0)BreakCloak();return;}
        Charge=Mathf.Min(100,Charge+Time.deltaTime*3.2f);
        if(hiddenUntil!=0 && !Hidden)BreakCloak();
        if(beatAt>0 && Time.time>=beatAt)Beat(7,38);
    }
    public bool Cast(bool main)
    {
        if(!game || !game.Playing || actor.Dead || game.Deploying || (actor==game.Player && game.Driving))return false;
        if(main?Charge<50:Time.time<secondaryAt)return false;
        bool applied=main?Primary():Secondary();
        if(!applied)return false;
        if(main)Charge-=50;else secondaryAt=Time.time+9;
        return true;
    }
    Color Ink=>MaraiRules.Heroes[Hero].Color;
    Vector3 Nose=>transform.forward;
    Vector3 Spot(float distance)=>game.GroundedPoint(transform.position+Nose*distance);
    bool Primary()
    {
        switch(Hero)
        {
            case 0: flyUntil=Time.time+4;Pulse(transform.position,1);return true;
            case 1: Piece("Placa de Jandira",Spot(2.5f)+Vector3.up, new Vector3(3.5f,2,.3f),12,true);return true;
            case 2: hiddenUntil=Time.time+4;Show(false);return true;
            case 3:
                var target=game.ClosestRival(actor,32,true);
                if(!target)return false;
                StartCoroutine(Current(target));return true;
            case 4: surfUntil=Time.time+2;Pulse(transform.position,2);return true;
            case 5: beatSpot=Spot(5);beatAt=Time.time+1.3f;StartCoroutine(CountBeats());return true;
            case 6:
                for(int i=-2;i<=2;i++)
                {
                    Vector3 radial=Quaternion.Euler(0,i*30,0)*Nose;
                    var root=Piece("Raiz",game.GroundedPoint(transform.position+radial*3)+Vector3.up*.92f,new Vector3(.75f,2,.8f),11,true);
                    root.transform.rotation=Quaternion.LookRotation(radial)*Quaternion.Euler(i*7,0,i*9);
                }
                return true;
            case 7:
                Vector3 dest=Spot(11);
                if(!game.ClearLanding(actor,dest))return false;
                var sign=Piece("Placa de troca",dest+Vector3.up,new Vector3(.75f,.55f,.12f),.6f,false);
                StartCoroutine(Trade(sign.transform,dest));return true;
            default:return false;
        }
    }
    bool Secondary()
    {
        switch(Hero)
        {
            case 0:
                Vector3 from=transform.position, to=Spot(14)+Vector3.up*.1f;
                if((to-from).sqrMagnitude<9)return false;
                var line=Beam(from+Vector3.up*1.4f,to+Vector3.up*1.4f,8);
                var cable=line.AddComponent<MaraiCable>();cable.Open(game,from,to);return true;
            case 1: Shove(transform.position+Nose*2,3,18,3);return true;
            case 2:
                if(Decoy)Destroy(Decoy.gameObject);
                var fake=Piece("Dublê de cena",transform.position+Nose*1.6f,new Vector3(.9f,1.75f,.55f),4,false);
                // Bake the currently evaluated pose instead of cloning scripts or colliders.
                var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
                if(skin){var mesh=new Mesh();skin.BakeMesh(mesh);fake.GetComponent<MeshFilter>().sharedMesh=mesh;
                    fake.transform.SetPositionAndRotation(skin.transform.position+Nose*1.6f,skin.transform.rotation);
                    fake.transform.localScale=skin.transform.lossyScale;Destroy(mesh,4.1f);}
                Decoy=fake.transform;return true;
            case 3:
                var mate=game.HurtAlly(actor,13,true);
                if(!mate)return false;
                mate.armor=Mathf.Min(50,mate.armor+28);Beam(transform.position+Vector3.up,mate.transform.position+Vector3.up,.3f);return true;
            case 4:
                var friend=game.HurtAlly(actor,20,false);
                if(!friend){if(actor.hp>=100)return false;actor.Heal();return true;}
                StartCoroutine(Pull(friend));return true;
            case 5:
                if(beatAt<=0)return false;Beat(4.5f,28);return true;
            case 6: StartCoroutine(Trap(Spot(2)));return true;
            case 7: scanUntil=Time.time+7;return true;
            default:return false;
        }
    }
    IEnumerator CountBeats(){for(int i=0;i<3 && beatAt>0;i++){Pulse(beatSpot,2.5f+i*1.5f);yield return new WaitForSeconds(.4f);}}
    void Beat(float size,float damage){beatAt=0;Pulse(beatSpot,size);Shove(beatSpot,size,damage,1.8f);}
    public void Shove(Vector3 spot,float radius,float damage,float push)
    {
        foreach(var a in game.Contestants)if(game.Enemies(actor,a) && (a.transform.position-spot).sqrMagnitude<radius*radius)
        {game.Strike(actor,a,damage);if(!a.Dead)a.GetComponent<CharacterController>().Move(((a.transform.position-spot).normalized+Vector3.up*.18f)*push);}
    }
    IEnumerator Current(OZActor target)
    {
        for(int i=0;i<4 && game.Playing && game.Enemies(actor,target);i++)
        {
            if(!game.Sight(actor,target,32))yield break;
            Beam(transform.position+Vector3.up,target.transform.position+Vector3.up,.18f);game.Strike(actor,target,9);
            var other=game.ClosestRival(actor,8,true,target,target.transform.position);
            if(other){Beam(target.transform.position+Vector3.up,other.transform.position+Vector3.up,.18f);game.Strike(actor,other,6);}
            yield return new WaitForSeconds(.4f);
        }
    }
    IEnumerator Trade(Transform sign,Vector3 dest)
    {
        yield return new WaitForSeconds(.45f);
        if(!actor.Dead && game.Playing && !game.Driving && game.ClearLanding(actor,dest))
        {body.enabled=false;transform.position=dest;body.enabled=true;}
    }
    IEnumerator Pull(OZActor friend)
    {
        for(float t=0;t<.85f && game.Playing && !friend.Dead;t+=Time.deltaTime)
        {var delta=transform.position-friend.transform.position;if(delta.magnitude<2)break;
         friend.GetComponent<CharacterController>().Move(delta.normalized*12*Time.deltaTime);yield return null;}
        if(!friend.Dead && Vector3.Distance(transform.position,friend.transform.position)<4)friend.Heal();
    }
    IEnumerator Trap(Vector3 spot)
    {
        var fruit=Piece("Fruto pega-pega",spot+Vector3.up*.25f,Vector3.one*.5f,12,false);
        while(fruit && game.Playing && !actor.Dead)
        {
            var near=game.ClosestRival(actor,2.5f,false,null,spot);
            if(near){near.GetComponent<MaraiPowers>().stuckUntil=Time.time+2.5f;Pulse(spot,2.4f);Destroy(fruit);break;}
            yield return new WaitForSeconds(.18f);
        }
    }
    GameObject Piece(string title,Vector3 p,Vector3 size,float life,bool solid)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=title;o.transform.SetPositionAndRotation(p,transform.rotation);
        o.transform.localScale=size;o.GetComponent<Collider>().enabled=solid;
        var r=o.GetComponent<Renderer>();r.sharedMaterial=game.effectsMaterial;
        var tint=new MaterialPropertyBlock();tint.SetColor("_BaseColor",Ink);tint.SetColor("_Color",Ink);r.SetPropertyBlock(tint);
        Destroy(o,life);return o;
    }
    GameObject Beam(Vector3 a,Vector3 b,float life)
    {
        var o=Piece("Traço de poder",(a+b)*.5f,new Vector3(.06f,.06f,Mathf.Max(.05f,(b-a).magnitude)),life,false);
        if(a!=b)o.transform.rotation=Quaternion.LookRotation(b-a);return o;
    }
    void Pulse(Vector3 p,float radius)
    {
        Vector3 prev=p+Vector3.forward*radius+Vector3.up*.18f;
        for(int i=1;i<=8;i++){var next=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*radius+Vector3.up*.18f;Beam(prev,next,.34f);prev=next;}
    }
}

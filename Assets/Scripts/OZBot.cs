using UnityEngine;
public sealed class OZBot:MonoBehaviour
{
    OZGame game;OZActor actor,target;CharacterController body;
    float nextDecision,nextShot,nextPower,reload,vy,detourUntil;
    Vector3 patrol,detour,desired;
    int rounds=12;
    public void Init(OZGame g,OZActor a)
    {
        game=g;actor=a;body=GetComponent<CharacterController>();patrol=transform.position;
        nextDecision=Time.time+Random.value;nextPower=Time.time+Random.Range(6,16);
    }
    void Update()
    {
        if(!game||!game.Playing||actor.Dead||game.Deploying)return;
        if(game.mode==OZGame.Mode.Treino){actor.Pose(0,false);return;}
        float now=Time.time;bool br=game.mode==OZGame.Mode.BattleRoyale;
        if(now>=nextDecision)
        {
            nextDecision=now+Random.Range(.27f,.52f);
            target=game.ClosestRival(actor,90,false);
            bool outside=br && new Vector2(transform.position.x,transform.position.z).magnitude>game.Zone*.94f;
            Vector3 dest=patrol;
            if(outside)dest=Vector3.zero;
            else if(target)dest=target.powers.Decoy?target.powers.Decoy.position:target.transform.position;
            else if(actor.team==0 && !game.Player.Dead)dest=game.Player.transform.position;
            else if((dest-transform.position).sqrMagnitude<9 || Random.value<.04f)
            {var r=Random.insideUnitCircle*28;dest=patrol=transform.position+new Vector3(r.x,0,r.y);}
            Vector3 delta=Vector3.ProjectOnPlane(dest-transform.position,Vector3.up);
            desired=delta.magnitude<(target&&!outside?11:3)?Vector3.zero:delta.normalized*(outside?4.6f:3.1f);
            if(desired.sqrMagnitude>0 && Physics.SphereCast(transform.position+Vector3.up*1.1f,.25f,desired.normalized,out var hit,1.8f) && hit.collider.GetComponentInParent<OZActor>()!=actor)
            {detour=Quaternion.Euler(0,Random.value>.5f?72:-72,0)*desired;detourUntil=now+.65f;}
            if(target && now>=nextPower && game.Sight(actor,target,23))
            {actor.powers.Cast(Random.value>.33f);nextPower=now+Random.Range(8,16);}
        }
        var velocity=now<detourUntil?detour:desired;
        if(actor.powers.Stuck)velocity=Vector3.zero;
        if(actor.powers.Surfing)velocity=transform.forward*10;
        Vector3 facing=target?Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up):velocity;
        if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),Time.deltaTime*300);
        if(OZGame.RecoverGround(body))vy=0;
        vy=body.isGrounded?-2:Mathf.Max(-36,vy-20*Time.deltaTime);
        if(actor.powers.Flying && OZGame.GroundHeight(transform.position,out float ground))vy=Mathf.Clamp(ground+7-transform.position.y,-1,3);
        body.Move((velocity+Vector3.up*vy)*Time.deltaTime);
        actor.Pose(Vector3.ProjectOnPlane(body.velocity,Vector3.up).magnitude,target,false,!body.isGrounded,reload>now);
        if(!target || !game.Enemies(actor,target)||target.powers.Hidden || now<nextShot || now<reload || !game.Sight(actor,target,38))return;
        nextShot=now+Random.Range(.75f,1.55f);actor.Fire();actor.powers.BreakCloak();
        if(!target.powers.Decoy && Random.value<(.32f+.11f*game.BotDifficulty))game.Strike(actor,target,9);
        if(--rounds<=0){reload=now+1.8f;rounds=12;}
    }
}

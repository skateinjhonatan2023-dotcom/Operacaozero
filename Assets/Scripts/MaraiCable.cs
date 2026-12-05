using System.Collections.Generic;
using UnityEngine;

public sealed class MaraiCable : MonoBehaviour
{
    OZGame game;Vector3 start,end;
    readonly HashSet<OZActor> riders=new();
    public void Open(OZGame owner,Vector3 from,Vector3 to){game=owner;start=from;end=to;}
    void Update()
    {
        if(!game||!game.Playing)return;
        foreach(var actor in game.Contestants)
        {
            if(!actor||actor.Dead)continue;
            var body=actor.GetComponent<CharacterController>();if(!body.enabled)continue;
            if((actor.transform.position-start).sqrMagnitude<2.25f)riders.Add(actor);
            if(!riders.Contains(actor))continue;
            Vector3 d=end-actor.transform.position;
            if(d.magnitude<.7f || (body.Move(Vector3.ClampMagnitude(d,14*Time.deltaTime))&CollisionFlags.Sides)!=0)riders.Remove(actor);
        }
    }
}

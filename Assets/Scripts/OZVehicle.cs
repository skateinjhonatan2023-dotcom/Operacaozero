using UnityEngine;
[RequireComponent(typeof(CharacterController))]
public sealed class OZVehicle:MonoBehaviour {
 public bool Watercraft;
 public string Title="Veículo";public float MaxSpeed=15;float speed,vertical;
 CharacterController body;
 public Vector3 Seat=>transform.position+Vector3.up*.85f;
 void Awake(){body=GetComponent<CharacterController>();}
 public void BeginDrive(){speed=0;vertical=0;}
 public void EndDrive(){speed=0;vertical=0;}
 public void Tick(Vector2 input,float dt){
  float target=input.y>=0?input.y*MaxSpeed:input.y*MaxSpeed*.4f;
  speed=Mathf.MoveTowards(speed,target,dt*(Mathf.Abs(target)<.1f?12:7));
  transform.Rotate(0,input.x*95f*dt*Mathf.Clamp01(Mathf.Abs(speed)/3f)*(speed<0?-1:1),0);
  if(Watercraft)
  {
   Vector3 step=transform.forward*speed*dt;
   var next=transform.position+step;
   if(!OZGame.GroundHeight(next,out var floor) || floor>-.15f){speed=0;return;}
   body.Move(step+Vector3.up*(.17f-transform.position.y));
   return;
  }
  vertical=body.isGrounded?-2:vertical-18*dt;
  if(OZGame.RecoverGround(body))vertical=0;
  var collision=body.Move((transform.forward*speed+Vector3.up*vertical)*dt);
  if((collision&CollisionFlags.Sides)!=0)speed=0;
 }
}
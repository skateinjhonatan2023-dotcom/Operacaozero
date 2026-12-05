using System.Collections.Generic;
using UnityEngine;

// Lightweight original silhouettes. One flat-shaded mesh per hero, shared by all instances.
public static class MaraiCostume
{
    static readonly Mesh[] designs=new Mesh[8];
    public static void Fit(Transform actor,Transform upper,int hero,Material material)
    {
        if(!upper || !material)return;
        var badge=upper.Find("Insígnia de Marai");
        if(!badge){badge=new GameObject("Insígnia de Marai").transform;badge.SetParent(upper,false);
            badge.gameObject.AddComponent<MeshFilter>();badge.gameObject.AddComponent<MeshRenderer>();}
        badge.gameObject.layer=upper.gameObject.layer;
        badge.SetPositionAndRotation(upper.position-actor.forward*.15f,actor.rotation);
        var s=upper.lossyScale;badge.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(s.x)),1/Mathf.Max(.001f,Mathf.Abs(s.y)),1/Mathf.Max(.001f,Mathf.Abs(s.z)));
        if(!designs[hero])designs[hero]=Make(hero);
        badge.GetComponent<MeshFilter>().sharedMesh=designs[hero];
        var renderer=badge.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
        var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",MaraiRules.Heroes[hero].Color);props.SetColor("_Color",MaraiRules.Heroes[hero].Color);
        props.SetColor("_HeroTint",MaraiRules.Heroes[hero].Color);renderer.SetPropertyBlock(props);
    }
    static Mesh Make(int hero)
    {
        var v=new List<Vector3>();var triangles=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c){int i=v.Count;v.Add(a);v.Add(b);v.Add(c);triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);}
        void Plate(Vector2[] xy,float depth)
        {
            var center=Vector2.zero;foreach(var p in xy)center+=p;center/=xy.Length;
            for(int i=0;i<xy.Length;i++){Vector3 a=xy[i],b=xy[(i+1)%xy.Length],c=center;c.z=-depth;
                Tri(a,b,c);Tri(b,a,c);Tri(a,(Vector3)center,b);}
        }
        void Ring(float x,float y,float r,float inner)
        {
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));var e=new Vector3(Mathf.Cos(b),Mathf.Sin(b));var c=new Vector3(x,y,-.08f);
                Tri(c+r*e,c+r*d,c+inner*d);Tri(c+inner*d,c+inner*e,c+r*e);}
        }
        switch(hero)
        {
            case 0: Plate(new[]{new Vector2(-.65f,.24f),new Vector2(0,.43f),new Vector2(.65f,.24f),new Vector2(0,-.52f)},.18f);break;
            case 1: Plate(new[]{new Vector2(-.33f,.25f),new Vector2(.34f,.25f),new Vector2(.28f,-.26f),new Vector2(-.19f,-.37f)},.13f);break;
            case 2: Plate(new[]{new Vector2(-.21f,.25f),new Vector2(.2f,.25f),new Vector2(.38f,-.53f),new Vector2(0,-.32f),new Vector2(-.38f,-.53f)},.1f);break;
            case 3: Plate(new[]{new Vector2(.18f,.38f),new Vector2(-.19f,0),new Vector2(-.01f,-.01f),new Vector2(-.14f,-.37f),new Vector2(.20f,.07f),new Vector2(.03f,.06f)},.075f);break;
            case 4: Ring(0,0,.33f,.18f);break;
            case 5: Ring(-.14f,-.05f,.18f,.07f);Ring(.14f,-.05f,.18f,.07f);break;
            case 6: for(int i=-1;i<=1;i++)Plate(new[]{new Vector2(0,-.23f),new Vector2(i*.27f-.10f,.12f),new Vector2(i*.37f,.32f),new Vector2(i*.27f+.10f,.12f)},.08f);break;
            default: Plate(new[]{new Vector2(-.28f,.21f),new Vector2(.19f,.26f),new Vector2(.33f,.02f),new Vector2(-.12f,-.3f),new Vector2(-.29f,-.12f)},.09f);break;
        }
        var mesh=new Mesh{name=MaraiRules.Heroes[hero].Name};mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
}

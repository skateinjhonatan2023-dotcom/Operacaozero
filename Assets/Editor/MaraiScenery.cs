using UnityEditor;
using UnityEngine;

internal static class MaraiScenery
{
    static Transform Part(Transform parent,string name,Vector3 local,Vector3 size,Material m,bool collision=true)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);
        o.transform.localPosition=local;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;
        if(!collision)Object.DestroyImmediate(o.GetComponent<Collider>());return o.transform;
    }
    static Transform Site(Transform parent,Terrain t,string name,float x,float z)
    {
        var root=new GameObject(name).transform;root.SetParent(parent,false);
        var p=new Vector3(x,0,z);p.y=t.SampleHeight(p)+t.transform.position.y;root.position=p;return root;
    }
    internal static void Install(Transform parent,Terrain t)
    {
        var mango=OZIsland.Solid("Manga",new Color(1,.59f,.09f));
        var coral=OZIsland.Solid("Goiaba",new Color(.98f,.22f,.29f));
        var lagoon=OZIsland.Solid("Azulejo",new Color(.07f,.69f,.78f));
        var pale=OZIsland.Solid("Cal",new Color(.99f,.93f,.7f));
        var wood=OZIsland.Solid("Madeira de feira",new Color(.35f,.18f,.09f));
        var navy=OZIsland.Solid("Anil",new Color(.07f,.13f,.28f));
        var inks=new[]{mango,coral,lagoon,pale};
        for(int n=0;n<8;n++)
        {
            var stall=Site(parent,t,"Banca da Feira das Sete",-13+3.8f*(n%4),n<4?-7:7);
            for(int k=0;k<4;k++)Part(stall,"Poste",new Vector3((k%2-.5f)*2.8f,1.25f,(k/2-.5f)*1.8f),new Vector3(.11f,2.5f,.11f),wood);
            Part(stall,"Balcão",Vector3.up*.72f,new Vector3(2.8f,.28f,1.4f),navy);
            for(int k=0;k<5;k++)Part(stall,"Toldo",new Vector3((k-2)*.67f,2.55f,0),new Vector3(.68f,.11f,2.5f),k%2==0?inks[n%3]:pale,false).localRotation=Quaternion.Euler(8,0,0);
        }
        var court=Site(parent,t,"Quadra do Alto do Varal",-313,-326);
        Part(court,"Piso azul",Vector3.up*.06f,new Vector3(15,.12f,22),lagoon);
        for(int i=-1;i<=1;i+=2){
            Part(court,"Linha lateral",new Vector3(7*i,.14f,0),new Vector3(.16f,.02f,20),pale,false);
            Part(court,"Linha de fundo",new Vector3(0,.14f,10*i),new Vector3(14,.02f,.16f),pale,false);
            for(int j=-1;j<=1;j+=2)Part(court,"Trave",new Vector3(j*2,1.15f,9.8f*i),new Vector3(.12f,2.3f,.12f),pale);
            Part(court,"Travessão",new Vector3(0,2.25f,9.8f*i),new Vector3(4.1f,.13f,.13f),pale);
        }
        Part(court,"Meio-campo",new Vector3(0,.14f,0),new Vector3(14,.02f,.16f),pale,false);
        var dock=Site(parent,t,"Cais das voadeiras",-750,-270);
        dock.position=new Vector3(-750,.4f,-270);
        for(int i=0;i<32;i++)
        {
            float x=-774+i*1.7f;var p=new Vector3(x,0,-270);float floor=t.SampleHeight(p)+t.transform.position.y;
            var plank=Part(dock,"Prancha",new Vector3(x+750,Mathf.Max(.4f,floor+.10f)-.4f,0),new Vector3(1.73f,.18f,3),wood);
            var q=new Vector3(x+1.7f,0,-270);float next=Mathf.Max(.4f,t.SampleHeight(q)+t.transform.position.y+.10f);
            plank.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(next-plank.position.y,1.7f)*Mathf.Rad2Deg);
        }
        for(int i=0;i<3;i++)
        {
            var ski=new GameObject("Jet ski da Maré").transform;ski.SetParent(parent,false);ski.position=new Vector3(-771-i*5,.15f,-273);
            var hull=new GameObject("Casco").transform;hull.SetParent(ski,false);
            Vector3[] v={new(-.5f,.05f,-1.1f),new(.5f,.05f,-1.1f),new(.48f,.18f,.55f),new(0,.32f,1.36f),new(-.48f,.18f,.55f),new(0,-.21f,-.75f),new(0,-.13f,.65f)};
            int[] faces={0,4,1,1,4,2,2,4,3,0,1,5,1,2,6,1,6,5,2,3,6,3,4,6,4,0,5,4,5,6};
            var mesh=new Mesh{name="Casco Marai"};mesh.vertices=v;mesh.triangles=faces;mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path="Assets/Content/Generated/CascoMarai.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else Object.DestroyImmediate(mesh);
            hull.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;hull.gameObject.AddComponent<MeshRenderer>().sharedMaterial=inks[i];
            Part(ski,"Banco",new Vector3(0,.28f,-.32f),new Vector3(.48f,.26f,1.05f),navy,false);
            Part(ski,"Coluna",new Vector3(0,.43f,.5f),new Vector3(.13f,.7f,.16f),navy,false).localRotation=Quaternion.Euler(-16,0,0);
            Part(ski,"Guidão",new Vector3(0,.75f,.40f),new Vector3(.67f,.11f,.12f),pale,false);
            var ctrl=ski.gameObject.AddComponent<CharacterController>();ctrl.radius=.42f;ctrl.height=1.2f;ctrl.center=Vector3.up*.6f;
            var vehicle=ski.gameObject.AddComponent<OZVehicle>();vehicle.Watercraft=true;vehicle.Title="Jet ski";vehicle.MaxSpeed=23;
        }
    }
}

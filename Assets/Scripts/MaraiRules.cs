using UnityEngine;

public static class MaraiRules
{
    public struct Hero
    {
        public readonly string Name, Primary, Secondary, Bio;
        public readonly Color Color;
        public Hero(string name,string primary,string secondary,string bio,Color color)
        {Name=name;Primary=primary;Secondary=secondary;Bio=bio;Color=color;}
    }
    public static readonly Hero[] Heroes={
        new("Rabiola","Puxa o Vento","Linha de Passe","Raíssa costura asas na oficina de toldos da mãe. Voe e deixe uma travessia para a próxima pessoa.",new Color(.12f,.83f,.76f)),
        new("Dona Brita","Mão de Obra","Tranco","Jandira ergueu metade da ilha. Levanta uma placa de cobertura e abre espaço com um encontrão.",new Color(.98f,.52f,.18f)),
        new("Dublê","Sai de Cena","Figura de Fundo","Nando sumiu na primeira transmissão ao vivo. Fica invisível e deixa um chamariz que distrai os rivais.",new Color(.72f,.35f,.98f)),
        new("Benjamim","Fase Dupla","Carga de Chupeta","Bento ouviu a Ressaca no canal três. Liga dois rivais por corrente e repõe colete na equipe.",new Color(.95f,.83f,.13f)),
        new("Pororoca","Onda de Bolso","Bóia Aí","Lia conhece a baía no escuro. Surfa em terra e mar e puxa um parceiro ferido para perto.",new Color(.13f,.61f,1)),
        new("Baqueta","Virada de Chão","Contratempo","Iara ensaia na quadra. Marca uma área em três tempos e pode adiantar o impacto.",new Color(1,.28f,.42f)),
        new("Enxertia","Fecha a Roda","Pega-Pega","Zeca trouxe o viveiro para a disputa. Cria um semicírculo de raízes e planta uma armadilha.",new Color(.44f,.83f,.20f)),
        new("Faísca de Feira","Troca-Troca","Olha a Oferta","Cida jamais perde a maquininha de vista. Troca de lugar com uma placa e localiza suprimentos.",new Color(1,.40f,.70f))
    };
    public static readonly string[] Formations={"Solo","Dupla","Squad"};
    public static int TeamSize(int formation)=>formation==2?4:formation==1?2:1;
    // Five pauses and five contractions. The last safe area disappears at minute twenty.
    public static float RadiusFraction(float seconds)
    {
        float[] r=Radii;
        float t=Mathf.Clamp(seconds,0,1200)/240;
        int i=Mathf.Min(4,(int)t);
        return Mathf.Lerp(r[i],r[i+1],Mathf.InverseLerp(.30f,1f,t-i));
    }
    static readonly float[] Radii={1f,.72f,.46f,.25f,.10f,0f};
    public static int RemainingPause(float seconds)=>Mathf.Max(0,Mathf.CeilToInt(72-seconds%240));
    public static int HeroIndex=>Mathf.Clamp(PlayerPrefs.GetInt("Marai.Hero",0),0,7);
    public static int Formation=>Mathf.Clamp(PlayerPrefs.GetInt("Marai.Formation",0),0,2);
    public static bool League=>PlayerPrefs.GetInt("Marai.League",0)==1;
    public static int Entrants=>PlayerPrefs.GetInt("Marai.Lotacao",20)==48?48:20;
    public static int Stamps=>PlayerPrefs.GetInt("Marai.Selos",0);
    public static readonly string[] Rewards={"Caldo de Cana","Domingo de Várzea","Chita de São João","Bloco da Ressaca"};
    public static int Unlocked=>Mathf.Min(3,Stamps/5);
    public static Color Trim(int index)=>index switch {1=>new Color(.30f,.89f,.35f),2=>new Color(1,.32f,.53f),3=>new Color(.45f,.46f,1),_=>new Color(1,.82f,.22f)};
    public static void Set(string key,int value){PlayerPrefs.SetInt("Marai."+key,value);PlayerPrefs.Save();}
}

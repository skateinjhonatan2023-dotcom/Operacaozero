using System;
using UnityEngine;

// The radio rotates its free stamp rally with the calendar. Routes use authored island landmarks.
public sealed class MaraiFestival
{
    readonly Vector2[] stops;
    public readonly string Title;
    public int Visited { get; private set; }
    public bool Complete => Visited == stops.Length;
    public Vector3 NextPoint => Complete ? Vector3.zero : new Vector3(stops[Visited].x,0,stops[Visited].y);

    public MaraiFestival(int month)
    {
        switch(month)
        {
            case 2: case 3:
                Title="Atrás do Trio"; stops=new[]{new Vector2(-15,2),new Vector2(0,13),new Vector2(18,4)};break;
            case 6: case 7:
                Title="Arraiá do Varal"; stops=new[]{new Vector2(-320,-330),new Vector2(-308,-316),new Vector2(-310,-338)};break;
            case 8:
                Title="Pegadas do Curupira"; stops=new[]{new Vector2(-154,640),new Vector2(-137,660),new Vector2(-126,648)};break;
            case 12: case 1:
                Title="Verão da Rádio"; stops=new[]{new Vector2(-685,-263),new Vector2(-706,-252),new Vector2(-723,-270)};break;
            default:
                Title="Carimbo da Feira"; stops=new[]{new Vector2(-16,0),new Vector2(-4,12),new Vector2(4,-5)};break;
        }
    }

    public static string Now => new MaraiFestival(DateTime.UtcNow.Month).Title;
    public bool Visit(Vector3 position)
    {
        if(Complete || Vector2.Distance(new Vector2(position.x,position.z),stops[Visited])>5)return false;
        Visited++;
        return true;
    }
}

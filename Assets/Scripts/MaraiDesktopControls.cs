using UnityEngine;

public sealed partial class OZHud
{
    internal static bool Windows => Application.platform==RuntimePlatform.WindowsPlayer;
    bool suppressClick;

    void UpdateWindowsInput()
    {
        bool overlay=inventory || settings || expanded;
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            inventory=false;
            expanded=false;
            settings=!overlay;
        }
        else if(!settings && Input.GetKeyDown(KeyCode.Tab))
        {
            inventory=!inventory;
            expanded=false;
        }
        else if(!settings && Input.GetKeyDown(KeyCode.M))
        {
            expanded=!expanded;
            inventory=false;
        }

        bool blocked=inventory || settings || expanded || !Application.isFocused || game.Player.Dead;
        game.DesktopMenuOpen=blocked;
        SetPointer(!blocked);
        game.Trigger=false;
        game.Aim=false;
        game.Look=Vector2.zero;
        if(blocked){suppressClick=true;return;}

        if(!Input.GetMouseButton(0))suppressClick=false;
        game.Trigger=!suppressClick && Input.GetMouseButton(0);
        game.Aim=Input.GetMouseButton(1);
        game.Look=new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"))*12;
        if(Input.GetKeyDown(KeyCode.G))game.GrenadeRequested=true;
        if(Input.GetKeyDown(KeyCode.V))game.FPS=!game.FPS;
        if(Input.GetKeyDown(KeyCode.B))game.LeftShoulder=!game.LeftShoulder;
        for(int i=0;i<game.WeaponCount && i<9;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))game.SetWeapon(i);
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0)game.SetWeapon((game.Weapon+(wheel>0?1:-1)+game.WeaponCount)%game.WeaponCount);
    }

    static void SetPointer(bool capture)
    {
        var state=capture?CursorLockMode.Locked:CursorLockMode.None;
        if(Cursor.lockState!=state)Cursor.lockState=state;
        if(Cursor.visible==capture)Cursor.visible=!capture;
    }

    void OnDisable(){if(Windows)SetPointer(false);}
}

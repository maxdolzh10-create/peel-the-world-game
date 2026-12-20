using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public partial class PeelGame
{
    Texture2D pixel, mapTexture;
    GUIStyle titleStyle, textStyle, smallStyle, buttonStyle, centerStyle;
    Font uiFont;
    float mapTimer;
    int shopGroup;
    Vector2 shopScroll;
    readonly Color ink=new Color(.065f,.12f,.15f,.94f);
    readonly Color accent=new Color(.25f,.89f,.72f);
    readonly Color muted=new Color(.66f,.76f,.79f);
    void InitUI()
    {
        pixel=new Texture2D(1,1); pixel.SetPixel(0,0,Color.white); pixel.Apply();
        mapTexture=new Texture2D(N,N,TextureFormat.RGBA32,false);
        mapTexture.filterMode=FilterMode.Point;
        uiFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18);
        titleStyle=new GUIStyle { font=uiFont, fontSize=22, fontStyle=FontStyle.Bold };
        titleStyle.normal.textColor=Color.white;
        textStyle=new GUIStyle { font=uiFont, fontSize=17 };
        textStyle.normal.textColor=Color.white;
        smallStyle=new GUIStyle { font=uiFont, fontSize=14 };
        smallStyle.normal.textColor=muted;
        centerStyle=new GUIStyle(textStyle) { alignment=TextAnchor.MiddleCenter };
        buttonStyle=new GUIStyle(GUI.skin.button) { font=uiFont, fontSize=16, fontStyle=FontStyle.Bold };
    }
    void Box(Rect r, Color c)
    { Color prev=GUI.color; GUI.color=c; GUI.DrawTexture(r,pixel); GUI.color=prev; }
    void Label(float x,float y,float w,float h,string s,GUIStyle style)
    { GUI.Label(new Rect(x,y,w,h),s,style); }
    void UpdateMap()
    {
        var pixels=new Color32[Total];
        for(int z=0;z<N;z++) for(int x=0;x<N;x++)
            pixels[Index(x,z)]=peeled[Index(x,z)] ? LandColor(x,z) : new Color(.32f,.39f,.42f);
        pixels[Index(N/2,N/2-18)]=new Color32(255,185,55,255);
        mapTexture.SetPixels32(pixels);
        mapTexture.Apply();
    }
    void OnGUI()
    {
        if(!initialized) return;
        if(pixel==null) { InitUI(); UpdateMap(); }
        float scale=Mathf.Min(Screen.width/760f,Screen.height/850f,1.7f);
        Matrix4x4 old=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale, h=Screen.height/scale;
        if(menu){ DrawMenu(w,h); GUI.matrix=old; return; }
        if(Event.current.type==EventType.Repaint && Time.time>=mapTimer) { UpdateMap(); mapTimer=Time.time+2; }
        Box(new Rect(18,18,310,118),ink);
        Box(new Rect(18,18,4,118),accent);
        Label(34,26,280,30,islands[biome],titleStyle);
        Label(34,59,280,24,"Жетоны   "+data.coins+"     Плёнка   "+data.bag+" / "+BagLimit,textStyle);
        Label(34,87,280,22,"Шпатель  "+(data.tool+1)+"     Катушки  "+motorCells.Count+"/"+(12+data.motorSlots*4),smallStyle);
        Box(new Rect(34,115,278,5),new Color(.18f,.25f,.28f));
        Box(new Rect(34,115,278*Progress,5),accent);
        Box(new Rect(w-172,18,154,183),ink);
        GUI.DrawTexture(new Rect(w-160,28,130,130),mapTexture);
        if(player!=null)
        {
            float px=Mathf.Clamp01((player.position.x+Half)/N), pz=Mathf.Clamp01((player.position.z+Half)/N);
            Box(new Rect(w-163+px*130,155-pz*130,6,6),Color.white);
        }
        Label(w-157,165,140,26,"Остров  "+(Progress*100).ToString("F1")+"%",smallStyle);
        if(!shop)
        {
            Box(new Rect(w/2-3,h/2-3,6,6),hasTarget ? accent : Color.white);
            if(hasTarget) GUI.Label(new Rect(w/2-150,h/2+14,300,26),"Удерживай ЛКМ · снять плёнку",centerStyle);
            Box(new Rect(18,h-58,Mathf.Min(w-36,670),40),ink);
            Label(30,h-51,650,28,"WASD  ходьба    F  сдать    Q  катушка    TAB  магазин    ESC  меню",smallStyle);
            if(DistToStation<6) Label(w/2-165,h-100,330,28,"F — сдать плёнку на станции",centerStyle);
            if(artifact && data.artifact==0 && ArtifactVisible() && Vector3.Distance(player.position,artifact.position)<3)
                Label(w/2-165,h-130,330,28,"F — забрать журнал",centerStyle);
        }
        if(noticeTimer>0)
        {
            Box(new Rect(w/2-245,155,490,38),ink);
            GUI.Label(new Rect(w/2-240,157,480,34),notice,centerStyle);
        }
        if(shop)
        {
            Box(new Rect(0,0,w,h),new Color(.02f,.05f,.07f,.6f));
            float x=w/2-300, y=h/2-280;
            Box(new Rect(x,y,600,560),ink); Box(new Rect(x,y,600,4),accent);
            Label(x+22,y+15,540,32,"Мастерская",titleStyle);
            Label(x+22,y+49,540,24,"На счету  "+data.coins+" жет.   •   Цена: "+Price+"   •   Ещё "+(100-data.sold%100)+" до бонуса +150",smallStyle);
            if(GUI.Button(new Rect(x+22,y+79,270,34),"Инструменты",buttonStyle)) { shopGroup=0; shopScroll=Vector2.zero; }
            if(GUI.Button(new Rect(x+302,y+79,276,34),"Автоматика",buttonStyle)) { shopGroup=1; shopScroll=Vector2.zero; }
            Box(new Rect(x+22,y+115,556,2),accent);
            int rows=0;
            foreach(var u in upgrades) if(u.Group==shopGroup) rows++;
            shopScroll=GUI.BeginScrollView(new Rect(x+22,y+123,556,345),shopScroll,new Rect(0,0,532,rows*82));
            int row=0;
            for(int i=0;i<upgrades.Length;i++)
            {
                var u=upgrades[i]; if(u.Group!=shopGroup) continue;
                float ry=row++*82;
                int level=UpgradeLevel(i),cost=UpgradeCost(i);
                Box(new Rect(0,ry,528,76),new Color(.11f,.19f,.22f));
                Label(10,ry+5,335,23,u.Name+"  "+level+"/"+u.Max,textStyle);
                Label(10,ry+30,345,40,u.Description,smallStyle);
                GUI.enabled=level<u.Max && data.coins>=cost;
                if(GUI.Button(new Rect(363,ry+18,153,39),level>=u.Max?"Максимум":cost+" жет.",buttonStyle)) BuyUpgrade(i);
                GUI.enabled=true;
            }
            GUI.EndScrollView();
            Label(x+22,y+473,556,25,"Q на плёнке — поставить катушку за 120 жетонов.",smallStyle);
            if(GUI.Button(new Rect(x+22,y+505,180,35),"Вернуться",buttonStyle)) { shop=false; LockCursor(true); }
            if(GUI.Button(new Rect(x+210,y+505,180,35),"Сохранить",buttonStyle)) { if(Save()) { Say("Игра сохранена."); shop=false; LockCursor(true); } }
            if(!confirmReset)
            {
                if(GUI.Button(new Rect(x+398,y+505,180,35),"Сброс",buttonStyle)) confirmReset=true;
            }
            else
            {
                if(GUI.Button(new Rect(x+398,y+505,180,35),"Подтвердить сброс",buttonStyle))
                {
                    File.Delete(SavePath+".bak"); File.Delete(SavePath); initialized=false;
                    LockCursor(true); SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                if(GUI.Button(new Rect(x+398,y+473,180,30),"Отмена",buttonStyle)) confirmReset=false;
            }
        }
        GUI.matrix=old;
    }
}


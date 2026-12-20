using UnityEngine;
using UnityEngine.SceneManagement;

public partial class PeelGame
{
    readonly string[] islands={"Солнечная бухта","Янтарные дюны","Ледяной пик"};
    readonly string[] covers={"coast","dune","frost"};
    static bool travelling;
    int biome,panel;
    bool menu,shadows;
    float sensitivity,musicVolume,effectsVolume,day;
    AudioSource soundtrack;
    AudioClip pulse;
    Texture2D cover;
    GUIStyle logo;
    void PrepareBiome()
    {
        biome=Mathf.Clamp(PlayerPrefs.GetInt("island"),0,2);
        cover=Resources.Load<Texture2D>(covers[biome]);
        if(biome==0)return;
        for(int i=0;i<4;i++) {
            float v=i*.04f;
            land[i]=biome==1?new Color(1,.72f+v,.33f+v):new Color(.75f+v,.88f+v,1);
            foliage[i]=biome==1?new Color(.18f+v,.54f,.24f):new Color(.42f+v,.72f+v,.81f+v);
        }
    }
    void LaunchMenu()
    {
        menu=!travelling; travelling=false; LockCursor(!menu);
        sensitivity=PlayerPrefs.GetFloat("look",2.1f);
        musicVolume=PlayerPrefs.GetFloat("music",.38f);
        effectsVolume=PlayerPrefs.GetFloat("sounds",.55f);
        shadows=PlayerPrefs.GetInt("shadows",1)==1;
        soundtrack=gameObject.AddComponent<AudioSource>();
        soundtrack.clip=Melody(false); pulse=Melody(true); soundtrack.loop=true;
        ApplyOptions(); soundtrack.Play();
        RenderSettings.fogColor=biome==1?new Color(1,.82f,.58f):new Color(.71f,.88f,1);
        Atmosphere(0);
    }
    void ApplyOptions(){
        soundtrack.volume=musicVolume; audioSource.volume=effectsVolume;
        QualitySettings.shadows=shadows?ShadowQuality.All:ShadowQuality.Disable;
    }
    void Atmosphere(float dt){
        day+=dt*.025f;
        float t=.5f+.5f*Mathf.Sin(day+biome*2);
        var light=RenderSettings.sun;
        if(!light)return;
        light.transform.rotation=Quaternion.Euler(24+36*t,-32+18*Mathf.Sin(day),0);
        light.color=Color.Lerp(new Color(1,.68f,.4f),biome==2?new Color(.8f,.92f,1):new Color(1,.98f,.91f),t);
        light.intensity=.88f+.32f*t;
    }
    AudioClip Melody(bool hit){
        const int rate=22050;
        int beat=hit?rate/10:rate/2;
        float[] pcm=new float[beat*(hit?4:48)];
        int[] notes={0,4,7,12,7,4,-3,0,4,9,4,0,-5,0,4,7,4,0,-7,-3,0,5,0,-3};
        for(int n=0;n<pcm.Length/beat;n++){
            float hz=261.63f*Mathf.Pow(2,(notes[n%24]+biome*2+(n>=24&&n%3==1?12:0))/12f);
            for(int j=0;j<beat*4 && n*beat+j<pcm.Length;j++){
                float t=(float)j/rate,u=(float)j/(beat*4),a=t*hz*6.283185f;
                float env=Mathf.Min(1,t*80)*Mathf.Exp(-5*u)*(1-u);
                pcm[n*beat+j]+=env*(.18f*Mathf.Sin(a)+.045f*Mathf.Sin(2*a)+(n%6==0?.16f*Mathf.Sin(a*.5f):0));
            }
        }
        var clip=AudioClip.Create(hit?"Pulse":"Coastal waltz",pcm.Length,1,rate,false);
        clip.SetData(pcm,0);return clip;
    }
    bool ActionButton(float x,float y,string label,bool primary=false){
        var rect=new Rect(x,y,360,54);
        Box(rect,rect.Contains(Event.current.mousePosition)?new Color(.1f,.53f,.57f):primary?new Color(.03f,.64f,.48f):new Color(.12f,.24f,.32f));
        GUI.Label(rect,label,centerStyle);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    float Slider(float x,float y,string name,float value,float max){
        Label(x,y,360,28,name+"    "+Mathf.RoundToInt(value/max*100)+"%",textStyle);
        return GUI.HorizontalSlider(new Rect(x,y+32,360,24),value,.05f*(max>1?5:0),max);
    }
    void DrawMenu(float w,float h){
        if(cover)GUI.DrawTexture(new Rect(0,0,w,h),cover,ScaleMode.ScaleAndCrop);
        float x=w*.065f,y=h/2-260;
        Box(new Rect(x-36,y-44,432,608),ink);
        Box(new Rect(x-36,y-44,432,5),accent);
        if(logo==null)logo=new GUIStyle(titleStyle){fontSize=37};
        Label(x,y,380,60,"PEEL THE WORLD",logo);
        Label(x,y+60,360,35,islands[biome]+"   /   "+Progress.ToString("P1")+"   /   "+data.coins+" жет.",smallStyle);
        y+=115;
        if(panel==0){
            if(ActionButton(x,y,data.hasPosition?"Продолжить":"Играть",true)){menu=false; LockCursor(true); PlaySound(coinSound);}
            if(ActionButton(x,y+68,"Выбор острова"))panel=1;
            if(ActionButton(x,y+136,"Настройки"))panel=2;
            if(ActionButton(x,y+204,"Сохранить"))panel=Save()?3:4;
            if(ActionButton(x,y+272,"Сохранить и выйти")){if(Save())Application.Quit();else panel=4;}
            Label(x,y+365,360,26,"TAB   Магазин           ESC   Пауза",smallStyle);
        } else if(panel==1){
            Label(x,y,370,35,"На каждом острове свой прогресс",textStyle);
            for(int i=0;i<3;i++)if(ActionButton(x,y+49+i*67,islands[i]+"   /   от "+(2+i)+" жет.",i==biome)){
                if(i==biome){menu=false;LockCursor(true);}
                else if(Save()){
                    PlayerPrefs.SetInt("island",i); PlayerPrefs.Save(); travelling=true; initialized=false;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name); return;
                }else panel=4;
            }
            if(ActionButton(x,y+272,"Назад"))panel=0;
        } else if(panel==2){
            musicVolume=Slider(x,y,"Музыка",musicVolume,1);
            effectsVolume=Slider(x,y+67,"Эффекты",effectsVolume,1);
            sensitivity=Slider(x,y+134,"Чувствительность",sensitivity,5);
            if(ActionButton(x,y+204,shadows?"Тени: включены":"Тени: выключены"))shadows=!shadows;
            ApplyOptions();
            if(GUI.changed || PlayerPrefs.GetInt("shadows",1)!=(shadows?1:0)){
                PlayerPrefs.SetFloat("music",musicVolume);PlayerPrefs.SetFloat("sounds",effectsVolume);
                PlayerPrefs.SetFloat("look",sensitivity);PlayerPrefs.SetInt("shadows",shadows?1:0);
            }
            if(ActionButton(x,y+272,"Готово",true)){PlayerPrefs.Save();panel=0;}
        } else {
            Label(x,y,370,55,panel==3?"Прогресс сохранён":"Не удалось сохранить игру",titleStyle);
            if(ActionButton(x,y+80,"Назад"))panel=0;
        }
    }
    void OnDestroy(){
        if(soundtrack && soundtrack.clip) Destroy(soundtrack.clip);
        if(pulse)Destroy(pulse);
        if(peelSound)Destroy(peelSound);
        if(coinSound)Destroy(coinSound);
        if(pixel)Destroy(pixel);
        if(mapTexture)Destroy(mapTexture);
    }
}

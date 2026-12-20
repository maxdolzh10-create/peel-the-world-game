using System.Collections.Generic;
using UnityEngine;

public partial class PeelGame
{
    readonly Dictionary<string,GameObject> yumePrefabs=new Dictionary<string,GameObject>();
    readonly List<Transform> reelDrums=new List<Transform>();

    public static bool AttachScraper(Transform hand)
    {
        var prefab=Resources.Load<GameObject>("Tools/ScraperMKII");
        if(!prefab) return false;
        var tool=Instantiate(prefab,hand,false);
        tool.transform.localPosition=new Vector3(-.04f,-.015f,0);
        tool.transform.localRotation=Quaternion.Euler(-13,-17,-12);
        tool.transform.localScale=Vector3.one*.085f;
        foreach(var renderer in tool.GetComponentsInChildren<Renderer>())
        {
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        return true;
    }

    GameObject PlaceYume(string name,Vector3 position,float scale,Transform parent=null)
    {
        if(!yumePrefabs.TryGetValue(name,out GameObject prefab))
        {
            prefab=Resources.Load<GameObject>("Yume/"+name);
            if(!prefab) return null;
            yumePrefabs[name]=prefab;
        }
        var instance=Instantiate(prefab);
        instance.name=name;
        if(parent) instance.transform.SetParent(parent,false);
        instance.transform.position=position;
        instance.transform.localScale=Vector3.one*scale;
        return instance;
    }
    void UpdateReels(float dt)
    {
        float angle=dt*(95+data.motorSpeed*15);
        foreach(var drum in reelDrums)
            if(drum) drum.Rotate(Vector3.right,angle,Space.Self);
    }
}

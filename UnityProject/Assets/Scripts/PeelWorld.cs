using System.Collections.Generic;
using UnityEngine;

public partial class PeelGame
{
    readonly Color[] land = {
        new Color(.32f,.68f,.36f), new Color(.84f,.67f,.33f),
        new Color(.28f,.68f,.64f), new Color(.49f,.65f,.38f)
    };
    Color FilmColor(float x, float z)
    {
        float v=(Mathf.PerlinNoise(x*.075f,z*.075f)-.5f)*.055f;
        Color c=biome==1 ? new Color(.66f,.43f,.27f) : biome==2 ? new Color(.49f,.65f,.73f) : new Color(.34f,.42f,.44f);
        return c+new Color(v,v,v,0);
    }
    Color LandColor(float x, float z)
    {
        float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(N/2-9,N/2+9,x));
        float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(N/2-9,N/2+9,z));
        Color c=Color.Lerp(Color.Lerp(land[0],land[1],u),Color.Lerp(land[2],land[3],u),w);
        float roadX=N/2+Mathf.Sin((z-N/2)*.055f)*8;
        float roadZ=N/2+Mathf.Sin((x-N/2)*.05f)*7;
        float edge=(Mathf.PerlinNoise(x*.35f,z*.35f)-.5f)*.55f;
        float distance=Mathf.Min(Mathf.Abs(x-roadX)-2,Mathf.Abs(z-roadZ)-1.5f)+edge;
        c=Color.Lerp(new Color(.77f,.65f,.43f),c,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.2f,.7f,distance)));
        float v=(Mathf.PerlinNoise(x*.13f,z*.13f)-.5f)*.09f+(Mathf.PerlinNoise(x*.48f,z*.48f)-.5f)*.035f;
        return c + new Color(v,v,v,0);
    }
    Material Solid(Color c)
    {
        Color32 key = c;
        if (!mats.TryGetValue(key, out Material m))
        {
            m = new Material(standardShader ? standardShader : Shader.Find("Standard"));
            m.color = c; m.SetFloat("_Glossiness", .22f); mats[key] = m;
        }
        return m;
    }
    GameObject Shape(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, Transform parent = null, bool collider = false)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.position = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Solid(color);
        if (!collider)
        {
            var col=g.GetComponent<Collider>();
            if(col) { if(Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        }
        return g;
    }
    void CreateWorld()
    {
        Shader shader = surfaceShader ? surfaceShader : Shader.Find("Peel/Surface");
        surface = new Material(shader); filmMat = new Material(shader); groundMat = new Material(shader);
        var detail=Resources.Load<Texture2D>("surface_detail");
        if(detail)
        {
            surface.SetTexture("_DetailTex",detail); filmMat.SetTexture("_DetailTex",detail);
            groundMat.SetTexture("_DetailTex",detail);
        }
        groundMat.SetFloat("_Ground",1);
        filmMat.SetFloat("_Glossiness", .30f); filmMat.SetFloat("_Film",1);
        plain = Solid(new Color(.2f,.25f,.28f));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.72f,.81f,.94f);
        RenderSettings.ambientEquatorColor = new Color(.64f,.70f,.73f);
        RenderSettings.ambientGroundColor = new Color(.43f,.47f,.49f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(.69f,.83f,.88f);
        RenderSettings.fogStartDistance = 95; RenderSettings.fogEndDistance = 300;
        if(skyShader)
        {
            var sky=new Material(skyShader);
            sky.SetFloat("_AtmosphereThickness",.90f);
            sky.SetFloat("_SunSize",.035f);
            sky.SetFloat("_Exposure",1.7f);
            RenderSettings.skybox=sky;
        }
        QualitySettings.antiAliasing=4;
        QualitySettings.shadowCascades=4;
        QualitySettings.shadowResolution=ShadowResolution.High;
        QualitySettings.shadowDistance=85;
        QualitySettings.shadows=ShadowQuality.All;
        var sun = new GameObject("Island sunlight").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.1f;
        sun.color = new Color(1,.92f,.77f); sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48,-32,0); RenderSettings.sun = sun;
        Shape(PrimitiveType.Cube, new Vector3(0,-.99f,0), new Vector3(N,1.9f,N), new Color(.40f,.35f,.25f), null, true);
        CreateOcean(detail);
        for (int z=0;z<N/Chunk;z++) for (int x=0;x<N/Chunk;x++)
        {
            MakeGrid(x,z,false);
            films[x,z] = MakeGrid(x,z,true);
        }
        CreateScenery();
        CreateStation();
        CreateArtifact();
        foreach (var m in motorCells) CreateMotor(m);
    }
    MeshFilter MakeGrid(int cx, int cz, bool film)
    {
        var go = new GameObject((film ? "Film " : "Terrain ") + cx + "," + cz);
        var mf = go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>().sharedMaterial = film ? filmMat : groundMat;
        mf.sharedMesh = GridMesh(cx,cz,film);
        return mf;
    }
    Mesh GridMesh(int cx, int cz, bool film)
    {
        var v = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>();
        for (int z=cz*Chunk;z<(cz+1)*Chunk;z++) for (int x=cx*Chunk;x<(cx+1)*Chunk;x++)
        {
            if (film && peeled[Index(x,z)]) continue;
            float a=x-Half, b=z-Half, y=film ? .065f : .002f;
            int i=v.Count;
            v.Add(new Vector3(a,y,b)); v.Add(new Vector3(a,y,b+1));
            v.Add(new Vector3(a+1,y,b+1)); v.Add(new Vector3(a+1,y,b));
            colors.Add(film?FilmColor(x,z):LandColor(x,z));
            colors.Add(film?FilmColor(x,z+1):LandColor(x,z+1));
            colors.Add(film?FilmColor(x+1,z+1):LandColor(x+1,z+1));
            colors.Add(film?FilmColor(x+1,z):LandColor(x+1,z));
            tris.Add(i); tris.Add(i+1); tris.Add(i+2); tris.Add(i); tris.Add(i+2); tris.Add(i+3);
        }
        Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetColors(colors); mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();
        var tangents=new List<Vector4>(v.Count);
        for(int i=0;i<v.Count;i++) tangents.Add(new Vector4(1,0,0,-1));
        mesh.SetTangents(tangents); mesh.RecalculateBounds(); return mesh;
    }
    void RebuildFilm(int cx, int cz)
    {
        var f = films[cx,cz]; var old = f.sharedMesh;
        f.sharedMesh = GridMesh(cx,cz,true); if (old) Destroy(old);
    }
    void CreateStation()
    {
        station = new GameObject("Recycling station").transform;
        station.position = new Vector3(0,0,-18);
        if(PlaceYume("Station",station.position,.9f,station))
        {
            var collider=station.gameObject.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,1.20f,0); collider.size=new Vector3(2.5f,2.4f,1.5f);
            return;
        }
        Color teal=new Color(.08f,.53f,.52f), gold=new Color(1,.68f,.19f);
        Shape(PrimitiveType.Cube,station.position+Vector3.up*.12f,new Vector3(4,.24f,3),plain.color);
        Shape(PrimitiveType.Cube,station.position+Vector3.up*.9f,new Vector3(2.5f,1.5f,1.6f),teal,null,true);
        Shape(PrimitiveType.Cube,station.position+Vector3.up*1.72f,new Vector3(2.7f,.18f,1.8f),gold);
        Shape(PrimitiveType.Cube,station.position+new Vector3(0,1.1f,-.83f),new Vector3(1.7f,.52f,.06f),new Color(.14f,.25f,.29f));
        for(int i=-1;i<=1;i++) Shape(PrimitiveType.Sphere,station.position+new Vector3(i*.46f,1.1f,-.89f),Vector3.one*.19f,gold);
        Shape(PrimitiveType.Cylinder,station.position+new Vector3(1.5f,1.3f,0),new Vector3(.24f,1.3f,.24f),teal);
        CreateStationDetails();
    }
    void CreateArtifact()
    {
        var journal=PlaceYume("Journal",Cell(N/2,N/2+6,.09f),.22f);
        if(journal) { artifact=journal.transform; return; }
        artifact=Shape(PrimitiveType.Cube,Cell(N/2,N/2+6,.32f),new Vector3(.65f,.22f,.48f),new Color(1,.66f,.12f)).transform;
        artifact.name="Island journal";
    }
    void UpdateArtifact()
    {
        if(artifact) artifact.gameObject.SetActive(ArtifactVisible() && data.artifact==0);
    }
    void CreateMotor(Vector2Int p)
    {
        var reel=PlaceYume("AutoReel",Cell(p.x,p.y,.075f),.63f);
        if(reel)
        {
            var drum=reel.transform.Find("Drum_X");
            if(drum) reelDrums.Add(drum);
            return;
        }
        Vector3 v=Cell(p.x,p.y,.22f);
        Color c=new Color(.95f,.48f,.13f);
        Shape(PrimitiveType.Cylinder,v,new Vector3(.7f,.2f,.7f),plain.color);
        Shape(PrimitiveType.Sphere,v+Vector3.up*.32f,Vector3.one*.46f,c);
    }
    void AnimatePeel(Vector3 point, Vector2Int dir)
    {
        var strip=new GameObject("Curling film");
        strip.AddComponent<FilmFlake>().Launch(point,new Vector3(dir.x,0,dir.y),filmMat,FilmColor(target.x,target.y));
    }
    void CreatePlayer()
    {
        var g=new GameObject("Player"); player=g.transform;
        controller=g.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.32f; controller.center=Vector3.up*.9f;
        player.position=data.hasPosition ? data.position : new Vector3(0,.18f,-21.5f);
        yaw=data.hasPosition ? data.yaw : 0; pitch=data.hasPosition ? data.pitch : 12;
        player.rotation=Quaternion.Euler(0,yaw,0);
        var cam=new GameObject("First person camera"); cam.transform.SetParent(player,false); cam.transform.localPosition=Vector3.up*1.62f;
        cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
        eyes=cam.AddComponent<Camera>(); eyes.fieldOfView=70; eyes.nearClipPlane=.07f;
        eyes.allowHDR=true; eyes.allowMSAA=true;
        eyes.clearFlags=skyShader ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; eyes.backgroundColor=RenderSettings.fogColor;
        cam.AddComponent<AudioListener>();
        hand=new GameObject("Scraper").transform;
        hand.SetParent(cam.transform,false); hand.localPosition=new Vector3(.43f,-.35f,.7f);
        if(!AttachScraper(hand))
        {
            var grip=Shape(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.075f,.22f,.075f),new Color(.12f,.29f,.30f),hand);
            grip.transform.localPosition=new Vector3(0,-.07f,0); grip.transform.localRotation=Quaternion.Euler(55,0,-18);
            var blade=Shape(PrimitiveType.Cube,Vector3.zero,new Vector3(.24f,.035f,.15f),new Color(.75f,.81f,.82f),hand);
            blade.transform.localPosition=new Vector3(.02f,.06f,.15f); blade.transform.localRotation=Quaternion.Euler(25,0,-12);
            CreateToolDetails();
        }
    }
}

public class FilmFlake : MonoBehaviour
{
    const int Segments=12;
    Vector3 origin, direction, side;
    float life;
    Mesh mesh;
    Material material;
    readonly Vector3[] vertices=new Vector3[(Segments+1)*2];
    public void Launch(Vector3 point, Vector3 dir, Material mat, Color color)
    {
        origin=point; direction=dir.normalized; side=Vector3.Cross(Vector3.up,direction);
        transform.position=point;
        var filter=gameObject.AddComponent<MeshFilter>();
        material=new Material(mat); material.SetFloat("_Glossiness",.5f);
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        mesh=new Mesh(); filter.sharedMesh=mesh;
        var triangles=new int[Segments*12]; var colors=new Color[vertices.Length];
        for(int i=0;i<colors.Length;i++) colors[i]=color;
        for(int i=0;i<Segments;i++)
        {
            int a=i*2, k=i*12;
            triangles[k]=a; triangles[k+1]=a+2; triangles[k+2]=a+1;
            triangles[k+3]=a+1; triangles[k+4]=a+2; triangles[k+5]=a+3;
            triangles[k+6]=a+1; triangles[k+7]=a+2; triangles[k+8]=a;
            triangles[k+9]=a+3; triangles[k+10]=a+2; triangles[k+11]=a+1;
        }
        mesh.vertices=vertices; mesh.colors=colors; mesh.triangles=triangles;
        Bend();
    }
    void Bend()
    {
        float t=Mathf.Clamp01(life/.48f);
        float length=(.85f+.65f*Mathf.Sin(t*Mathf.PI))*(1-t*.65f);
        for(int i=0;i<=Segments;i++)
        {
            float u=(float)i/Segments;
            float angle=u*2.7f*t;
            Vector3 p=direction*(u*length-.35f*t)+Vector3.up*(.08f+Mathf.Sin(angle)*u*.65f+t*.3f);
            vertices[i*2]=p-side*.38f*(1-t*.5f);
            vertices[i*2+1]=p+side*.38f*(1-t*.5f);
        }
        mesh.vertices=vertices; mesh.RecalculateNormals(); mesh.RecalculateBounds();
    }
    void Update()
    {
        life+=Time.deltaTime;
        if(life>.48f) { Destroy(gameObject); return; }
        if(mesh) Bend();
    }
    void OnDestroy() { if(mesh) Destroy(mesh); if(material) Destroy(material); }
}


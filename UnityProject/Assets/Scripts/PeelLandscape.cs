using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class PeelGame
{
    // Static scenery is batched by region so the larger island stays inexpensive to draw.
    sealed class LandMesh
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            int i=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        { Tri(a,b,c,color); Tri(a,c,d,color); }
        public void Box(Vector3 p,Vector3 size,Color c)
        {
            Vector3 h=size*.5f;
            Vector3 a=p+new Vector3(-h.x,-h.y,-h.z), b=p+new Vector3(h.x,-h.y,-h.z);
            Vector3 d=p+new Vector3(-h.x,-h.y,h.z), e=p+new Vector3(h.x,-h.y,h.z);
            Vector3 u=Vector3.up*size.y;
            Quad(a,a+u,b+u,b,c); Quad(b,b+u,e+u,e,c);
            Quad(e,e+u,d+u,d,c); Quad(d,d+u,a+u,a,c); Quad(a+u,d+u,e+u,b+u,c);
        }
        public void Form(Vector3 p,Vector3 scale,int sides,float[] radii,float[] heights,Color c,System.Random rng,float rough=.08f)
        {
            var rings=new Vector3[radii.Length,sides];
            float phase=(float)rng.NextDouble()*6.28f;
            for(int j=0;j<radii.Length;j++) for(int i=0;i<sides;i++)
            {
                float a=phase+i*Mathf.PI*2/sides;
                float r=radii[j]*(1+((float)rng.NextDouble()*2-1)*rough);
                rings[j,i]=p+new Vector3(Mathf.Cos(a)*scale.x*r,heights[j]*scale.y,Mathf.Sin(a)*scale.z*r);
            }
            for(int j=0;j<radii.Length-1;j++) for(int i=0;i<sides;i++)
            {
                int n=(i+1)%sides;
                float v=.94f+(float)rng.NextDouble()*.1f;
                Color shade=c*v; shade.a=1;
                Quad(rings[j,i],rings[j+1,i],rings[j+1,n],rings[j,n],shade);
            }
        }
        public void Blob(Vector3 p,Vector3 scale,Color c,System.Random rng,int sides=7)
        { Form(p,scale,sides,new[]{.12f,.83f,1f,.68f,.08f},new[]{-.85f,-.48f,.05f,.64f,.95f},c,rng,.18f); }
        public void Finish(string name,Material mat,bool collision=false)
        {
            if(vertices.Count==0) return;
            var go=new GameObject(name);
            var mesh=new Mesh { indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(collision)
            {
                go.GetComponent<MeshRenderer>().enabled=false;
                go.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
        }
    }
    readonly Color[] foliage={
        new Color(.22f,.53f,.20f), new Color(.39f,.66f,.22f),
        new Color(.12f,.48f,.34f), new Color(.46f,.58f,.24f)
    };
    bool NearLandmark(int x,int z)
    {
        if(Mathf.Abs(x-N/2)<9 && Mathf.Abs(z-(N/2-18))<9) return true;
        foreach(var p in landmarks)
            if(Mathf.Abs(x-p.x)<7 && Mathf.Abs(z-p.y)<7) return true;
        return false;
    }
    readonly Vector2Int[] landmarks={
        new Vector2Int(28,32),new Vector2Int(110,30),new Vector2Int(28,105),
        new Vector2Int(112,110),new Vector2Int(N/2,N/2+20)
    };
    bool OnRoad(int x,int z) =>
        Mathf.Abs(x-(N/2+Mathf.Sin((z-N/2)*.055f)*8))<4 ||
        Mathf.Abs(z-(N/2+Mathf.Sin((x-N/2)*.05f)*7))<3.5f;
    void CreateScenery()
    {
        const int tile=24;
        for(int tz=0;tz<N;tz+=tile) for(int tx=0;tx<N;tx+=tile)
        {
            var rng=new System.Random(1403+tx*71+tz*173);
            var mesh=new LandMesh();
            var collision=new LandMesh();
            for(int i=0;i<42;i++)
            {
                int x=tx+rng.Next(tile), z=tz+rng.Next(tile);
                if(x<3 || z<3 || x>N-4 || z>N-4 || OnRoad(x,z) || NearLandmark(x,z)) continue;
                Vector3 p=Cell(x,z,.06f);
                int zone=(x>=N/2?1:0)+(z>=N/2?2:0);
                float h=2.5f+(float)rng.NextDouble()*2.2f;
                Color bark=new Color(.39f,.23f,.12f);
                mesh.Form(p,new Vector3(.20f,h*.52f,.20f),6,new[]{1.35f,.85f},new[]{0f,1f},bark,rng);
                collision.Form(p,new Vector3(.26f,h*.52f,.26f),6,new[]{1f,1f},new[]{0f,1f},bark,new System.Random(x*431+z*79));
                Color leaf=foliage[zone]*((float)rng.NextDouble()*.18f+.91f);
                if(zone==2 || rng.Next(4)==0)
                {
                    for(int j=0;j<3;j++)
                    {
                        float s=h*(.34f-j*.065f);
                        mesh.Form(p+Vector3.up*(h*(.34f+j*.19f)),new Vector3(s,h*.38f,s),7,
                            new[]{.72f,1f,.03f},new[]{0f,.18f,1f},leaf,rng);
                    }
                }
                else
                {
                    mesh.Blob(p+Vector3.up*h*.78f,new Vector3(h*.36f,h*.38f,h*.36f),leaf,rng);
                    mesh.Blob(p+new Vector3(h*.25f,h*.66f,0),new Vector3(h*.23f,h*.26f,h*.23f),leaf,rng,6);
                    mesh.Blob(p+new Vector3(-h*.2f,h*.7f,h*.13f),new Vector3(h*.23f,h*.27f,h*.23f),leaf,rng,6);
                }
            }
            for(int i=0;i<18;i++)
            {
                int x=tx+rng.Next(tile),z=tz+rng.Next(tile);
                if(OnRoad(x,z)||NearLandmark(x,z)) continue;
                Vector3 p=Cell(x,z,.05f);
                float s=.25f+(float)rng.NextDouble()*1.25f;
                Color stone=new Color(.39f,.43f,.44f);
                mesh.Blob(p,new Vector3(s,s*.7f,s*.82f),stone,rng,6);
                mesh.Blob(p+new Vector3(s*.7f,0,s*.35f),Vector3.one*s*.35f,stone,rng,5);
            }
            for(int i=0;i<115;i++)
            {
                int x=tx+rng.Next(tile),z=tz+rng.Next(tile);
                if(OnRoad(x,z)||NearLandmark(x,z)) continue;
                Vector3 p=Cell(x,z,.07f);
                p.x+=(float)rng.NextDouble()*.7f-.35f; p.z+=(float)rng.NextDouble()*.7f-.35f;
                Color grass=new Color(.25f,.53f,.20f);
                for(int j=0;j<3;j++)
                {
                    float a=j*2.094f;
                    Vector3 side=new Vector3(Mathf.Cos(a)*.06f,0,Mathf.Sin(a)*.06f);
                    mesh.Tri(p-side,p+Vector3.up*(.20f+(float)rng.NextDouble()*.23f)+side*2,p+side,grass);
                }
                if(i%3==0)
                {
                    Color flower=i%2==0?new Color(.98f,.54f,.64f):new Color(1f,.78f,.21f);
                    mesh.Blob(p+Vector3.up*.33f,Vector3.one*.095f,flower,rng,5);
                }
            }
            mesh.Finish("Island vegetation "+tx+","+tz,surface);
            collision.Finish("Tree trunks "+tx+","+tz,surface,true);
        }
        var architecture=new LandMesh();
        var arng=new System.Random(913);
        for(int i=0;i<4;i++) MakeCottage(architecture,Cell(landmarks[i].x,landmarks[i].y),i);
        var solid=new LandMesh();
        for(int i=0;i<4;i++)
            solid.Box(Cell(landmarks[i].x,landmarks[i].y)+Vector3.up*1.35f,new Vector3(4.4f,2.7f,3.8f),Color.white);
        Vector3 tower=Cell(landmarks[4].x,landmarks[4].y);
        Color cream=new Color(.87f,.77f,.54f), roof=new Color(.20f,.43f,.45f);
        architecture.Form(tower,new Vector3(2.4f,11,2.4f),8,new[]{1.1f,.7f},new[]{0f,1f},cream,arng);
        architecture.Form(tower+Vector3.up*10,new Vector3(2.1f,2,2.1f),8,new[]{1f,1f},new[]{0f,1f},new Color(.98f,.70f,.25f),arng);
        architecture.Form(tower+Vector3.up*12,new Vector3(2.5f,2,2.5f),8,new[]{1f,.02f},new[]{0f,1f},roof,arng);
        architecture.Finish("Island landmarks",surface);
        solid.Finish("Cottage collision",surface,true);
        CreateShoreAndFurniture();
        CreateHorizon();
    }
    void CreateShoreAndFurniture()
    {
        var m=new LandMesh();
        Color sand=new Color(.83f,.72f,.48f), wet=new Color(.57f,.54f,.39f);
        // Sloping beach around the playable square.
        Vector3 Edge(int side,float t,float radius,float y)
        {
            float s=(t*2-1)*radius;
            switch(side)
            {
                case 0:return new Vector3(s,y,-radius);
                case 1:return new Vector3(radius,y,s);
                case 2:return new Vector3(-s,y,radius);
                default:return new Vector3(-radius,y,-s);
            }
        }
        for(int side=0;side<4;side++) for(int j=0;j<48;j++)
        {
            float a=j/48f,b=(j+1)/48f;
            Vector3 p=Edge(side,a,Half,.001f),q=Edge(side,b,Half,.001f);
            Vector3 r=Edge(side,b,Half+3,-1.05f),s=Edge(side,a,Half+3,-1.05f);
            m.Quad(p,q,r,s,sand);
            m.Quad(s,r,Edge(side,b,Half+7,-2.85f),Edge(side,a,Half+7,-2.85f),wet);
        }
        Color wood=new Color(.46f,.29f,.15f), metal=new Color(.19f,.32f,.33f);
        Color light=new Color(1f,.77f,.32f);
        for(int z=8;z<N-8;z+=14)
        {
            float x=N/2+Mathf.Sin((z-N/2)*.055f)*8;
            Vector3 p=Cell(Mathf.RoundToInt(x)+3,z,.06f);
            m.Box(p+Vector3.up*1.45f,new Vector3(.13f,2.9f,.13f),metal);
            m.Box(p+Vector3.up*2.9f,new Vector3(.5f,.64f,.5f),light);
            m.Box(p+Vector3.up*3.27f,new Vector3(.68f,.13f,.68f),metal);
        }
        Vector3 stationP=new Vector3(0,0,-18);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 p=stationP+new Vector3(side*3.5f,0,0);
            m.Box(p+Vector3.up*.45f,new Vector3(.16f,.9f,.16f),wood);
            m.Box(p+new Vector3(0,.62f,.6f),new Vector3(.22f,.19f,1.3f),wood);
            m.Box(p+new Vector3(0,.62f,-.6f),new Vector3(.22f,.19f,1.3f),wood);
        }
        m.Finish("Beach and path lamps",surface);
        var rng=new System.Random(348);
        var rocks=new LandMesh();
        foreach(var mark in landmarks)
        {
            Vector3 p=Cell(mark.x+7,mark.y+6);
            rocks.Blob(p+Vector3.up*1.4f,new Vector3(2.4f,2.2f,2.1f),new Color(.43f,.46f,.45f),rng,7);
            rocks.Blob(p+new Vector3(2,0,1),new Vector3(1.5f,1.2f,1.5f),new Color(.48f,.49f,.43f),rng,6);
        }
        rocks.Finish("Landmark outcrops",surface);
    }
    void MakeCottage(LandMesh m,Vector3 p,int variant)
    {
        Color[] walls={new Color(.87f,.69f,.42f),new Color(.73f,.78f,.82f),new Color(.85f,.55f,.46f),new Color(.76f,.68f,.80f)};
        Color roof=new Color(.28f,.42f,.42f), glass=new Color(.25f,.59f,.69f), wood=new Color(.40f,.25f,.14f);
        m.Box(p+Vector3.up*1.35f,new Vector3(4.4f,2.7f,3.8f),walls[variant]);
        Vector3 a=p+new Vector3(-2.6f,2.7f,-2.3f),b=p+new Vector3(2.6f,2.7f,-2.3f);
        Vector3 c=p+new Vector3(2.6f,2.7f,2.3f),d=p+new Vector3(-2.6f,2.7f,2.3f);
        Vector3 r=p+new Vector3(0,4.35f,-2.3f),s=p+new Vector3(0,4.35f,2.3f);
        m.Quad(a,d,s,r,roof); m.Quad(r,s,c,b,roof);
        m.Tri(a,r,b,walls[variant]); m.Tri(d,c,s,walls[variant]);
        m.Box(p+new Vector3(0,1,-1.94f),new Vector3(.9f,2,.12f),wood);
        for(int i=-1;i<=1;i+=2)
        {
            m.Box(p+new Vector3(i*1.55f,1.65f,-1.95f),new Vector3(.88f,.95f,.13f),wood);
            m.Box(p+new Vector3(i*1.55f,1.65f,-2.03f),new Vector3(.68f,.73f,.05f),glass);
        }
        m.Box(p+new Vector3(1.3f,4,1),new Vector3(.55f,1.25f,.55f),wood);
        m.Box(p+new Vector3(0,.1f,-2.6f),new Vector3(2,.2f,1.1f),wood);
    }
    void CreateHorizon()
    {
        var rng=new System.Random(5129); var mesh=new LandMesh();
        for(int i=0;i<34;i++)
        {
            float a=i*Mathf.PI*2/34, r=175+(float)rng.NextDouble()*60;
            Vector3 p=new Vector3(Mathf.Cos(a)*r,-6,Mathf.Sin(a)*r);
            float h=14+(float)rng.NextDouble()*31;
            mesh.Form(p,new Vector3(17+(float)rng.NextDouble()*18,h,17+(float)rng.NextDouble()*18),8,
                new[]{1f,.8f,.42f,.04f},new[]{0f,.28f,.68f,1f},new Color(.29f,.42f,.42f),rng,.24f);
        }
        mesh.Finish("Distant mountain ranges",surface);
        var clouds=new LandMesh();
        for(int i=0;i<22;i++)
        {
            float a=i*6.283f/22, r=95+(float)rng.NextDouble()*65;
            Vector3 p=new Vector3(Mathf.Cos(a)*r,24+(float)rng.NextDouble()*18,Mathf.Sin(a)*r);
            Color white=new Color(.92f,.95f,.93f);
            clouds.Blob(p,new Vector3(10,2.3f,5),white,rng);
            clouds.Blob(p+Vector3.up*1.5f,new Vector3(5,2.8f,4),white,rng);
        }
        clouds.Finish("Cloud banks",surface);
        var waves=new LandMesh();
        for(int i=0;i<500;i++)
        {
            float x=(float)(rng.NextDouble()*520-260),z=(float)(rng.NextDouble()*520-260);
            if(Mathf.Abs(x)<Half+2 && Mathf.Abs(z)<Half+2) continue;
            Vector3 p=new Vector3(x,-2.70f,z);
            float w=.5f+(float)rng.NextDouble()*2.5f;
            waves.Quad(p+Vector3.left*w,p+Vector3.forward*.07f,p+Vector3.right*w,p+Vector3.back*.07f,new Color(.38f,.67f,.70f));
        }
        waves.Finish("Water glints",surface);
    }
}

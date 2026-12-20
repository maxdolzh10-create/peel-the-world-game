using UnityEngine;

public partial class PeelGame
{
    void CreateOcean(Texture2D detail)
    {
        Shader shader=oceanShader ? oceanShader : Shader.Find("Peel/Ocean");
        if(!shader) return;
        waterMat=new Material(shader);
        if(detail) waterMat.SetTexture("_DetailTex",detail);
        waterMat.SetFloat("_IslandHalf",Half);
        if(biome==2)
        {
            waterMat.SetColor("_DeepColor",new Color(.045f,.22f,.39f));
            waterMat.SetColor("_ShallowColor",new Color(.25f,.68f,.78f));
        }
        else if(biome==1)
        {
            waterMat.SetColor("_DeepColor",new Color(.05f,.29f,.37f));
            waterMat.SetColor("_ShallowColor",new Color(.16f,.67f,.60f));
        }
        const int n=144; const float extent=450;
        var v=new Vector3[(n+1)*(n+1)]; var normal=new Vector3[v.Length];
        var tangent=new Vector4[v.Length]; var tris=new int[n*n*6];
        for(int z=0;z<=n;z++) for(int x=0;x<=n;x++)
        {
            int i=z*(n+1)+x;
            v[i]=new Vector3(-extent+x*(2*extent/n),-2.72f,-extent+z*(2*extent/n));
            normal[i]=Vector3.up; tangent[i]=new Vector4(1,0,0,-1);
        }
        for(int z=0;z<n;z++) for(int x=0;x<n;x++)
        {
            int i=z*(n+1)+x,k=(z*n+x)*6;
            tris[k]=i; tris[k+1]=i+n+1; tris[k+2]=i+n+2;
            tris[k+3]=i; tris[k+4]=i+n+2; tris[k+5]=i+1;
        }
        var mesh=new Mesh { name="Ocean surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices=v; mesh.normals=normal; mesh.tangents=tangent; mesh.triangles=tris;
        mesh.RecalculateBounds();
        var go=new GameObject("Animated ocean");
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=waterMat;
    }
    static Color Tint(Color c,float value)
    {
        return new Color(Mathf.Clamp01(c.r*value),Mathf.Clamp01(c.g*value),Mathf.Clamp01(c.b*value),1);
    }
    static float Rand(System.Random r,float lo,float hi) => lo+(hi-lo)*(float)r.NextDouble();
    static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));

    // Tapered timber, metal and stems can point in any direction.
    static void Tube(LandMesh m,Vector3 a,Vector3 b,float ra,float rb,Color c,int sides=6)
    {
        Vector3 axis=b-a;
        if(axis.sqrMagnitude<.00001f) return;
        Quaternion q=Quaternion.FromToRotation(Vector3.up,axis.normalized);
        for(int i=0;i<sides;i++)
        {
            Vector3 u=q*Radial(i*Mathf.PI*2/sides),v=q*Radial((i+1)*Mathf.PI*2/sides);
            m.Quad(a+u*ra,b+u*rb,b+v*rb,a+v*ra,Tint(c,1-(i%3)*.035f));
            m.Tri(b,b+v*rb,b+u*rb,c);
        }
    }
    static void TopTri(LandMesh m,Vector3 a,Vector3 b,Vector3 c,Color col)
    {
        if(Vector3.Cross(b-a,c-a).y<0) { Vector3 t=b;b=c;c=t; }
        m.Tri(a,b,c,col);
        m.Tri(c,b,a,Tint(col,.79f));
    }
    static void TopQuad(LandMesh m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col)
    {
        TopTri(m,a,b,c,col); TopTri(m,a,c,d,col);
    }
    static void Leaf(LandMesh m,Vector3 root,Vector3 tip,float width,float arch,Color c)
    {
        Vector3 dir=tip-root;
        Vector3 side=Vector3.Cross(Vector3.up,dir).normalized*width;
        Vector3 mid=Vector3.Lerp(root,tip,.52f)+Vector3.up*arch;
        Vector3 ridge=mid+Vector3.up*width*.3f;
        TopTri(m,root,mid-side,ridge,c);
        TopTri(m,root,ridge,mid+side,Tint(c,1.10f));
        TopTri(m,mid-side,tip,ridge,c);
        TopTri(m,ridge,tip,mid+side,Tint(c,1.10f));
    }
    void Broadleaf(LandMesh m,Vector3 p,float h,Color leaf,System.Random r)
    {
        Color bark=new Color(.40f,.25f,.14f), lightBark=new Color(.53f,.34f,.19f);
        Vector3 bend=p+new Vector3(Rand(r,-.22f,.22f),h*.48f,Rand(r,-.22f,.22f));
        Tube(m,p,bend,.26f,.17f,bark,7);
        Tube(m,bend,p+Vector3.up*h*.76f,.17f,.07f,lightBark,6);
        for(int j=0;j<3;j++)
        {
            Vector3 d=Radial(j*2.094f+Rand(r,0,.5f));
            Tube(m,p+Vector3.up*.27f,p+d*.48f,.12f,.045f,bark,5);
        }
        float phase=Rand(r,0,6.28f);
        for(int j=0;j<4;j++)
        {
            Vector3 d=Radial(phase+j*1.571f);
            Vector3 crown=p+d*h*Rand(r,.18f,.27f)+Vector3.up*h*Rand(r,.67f,.78f);
            Tube(m,bend,crown,.105f,.045f,bark,5);
            m.Blob(crown,new Vector3(h*.22f,h*.18f,h*.22f),Tint(leaf,Rand(r,.89f,1.08f)),r,6);
            Vector3 edge=crown+d*h*.14f+Vector3.up*h*.04f;
            m.Blob(edge,new Vector3(h*.12f,h*.13f,h*.12f),Tint(leaf,1.08f),r,5);
        }
        m.Blob(p+Vector3.up*h*.88f,new Vector3(h*.24f,h*.20f,h*.24f),Tint(leaf,1.12f),r,7);
    }
    void Palm(LandMesh m,Vector3 p,float h,Color leaf,System.Random r)
    {
        Color bark=new Color(.55f,.34f,.17f), ring=new Color(.69f,.46f,.24f);
        Vector3 lean=Radial(Rand(r,0,6.28f))*h*.20f, prev=p;
        for(int j=1;j<=7;j++)
        {
            float t=j/7f;
            Vector3 next=p+Vector3.up*h*t+lean*t*t;
            Tube(m,prev,next,.23f-.10f*(j-1)/7,.23f-.10f*t,bark,7);
            Vector3 along=(next-prev).normalized;
            Tube(m,next-along*.055f,next,.245f-.10f*t,.23f-.10f*t,ring,7);
            prev=next;
        }
        for(int j=0;j<3;j++)
            m.Blob(prev+Radial(j*2.094f)*.16f-Vector3.up*.16f,Vector3.one*.16f,new Color(.42f,.27f,.10f),r,5);
        float phase=Rand(r,0,6.28f);
        for(int j=0;j<8;j++)
        {
            Vector3 d=Radial(phase+j*6.283f/8),side=Vector3.Cross(Vector3.up,d);
            float len=h*Rand(r,.37f,.50f);
            Vector3 tip=prev+d*len-Vector3.up*len*.28f;
            Leaf(m,prev,tip,len*.105f,len*.23f,Tint(leaf,1.05f));
            for(int k=1;k<=3;k++)
            {
                float t=k/4f;
                Vector3 root=Vector3.Lerp(prev,tip,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*len*.20f;
                for(int s=-1;s<=1;s+=2)
                    TopTri(m,root,root+d*len*.23f+side*s*len*(.19f-.07f*t)-Vector3.up*.05f,
                        root+d*len*.16f,Tint(leaf,.90f+k*.055f));
            }
        }
        for(int j=0;j<3;j++) Leaf(m,prev,prev+Radial(j*2.094f)*h*.19f+Vector3.up*h*.13f,h*.045f,.06f,leaf);
    }
    void Pine(LandMesh m,Vector3 p,float h,Color leaf,System.Random r)
    {
        Tube(m,p,p+Vector3.up*h*.79f,.21f,.075f,new Color(.35f,.23f,.15f),7);
        Color snow=new Color(.83f,.93f,.96f);
        for(int j=0;j<4;j++)
        {
            float y=h*(.25f+j*.16f),w=h*(.34f-j*.058f),height=h*(.35f-j*.018f);
            m.Form(p+Vector3.up*y,new Vector3(w,height,w),8,
                new[]{.72f,1f,.07f},new[]{0f,.12f,1f},Tint(leaf,.91f+j*.055f),r,.12f);
            if(biome==2)
                m.Form(p+Vector3.up*(y+height*.27f),new Vector3(w*.74f,height*.73f,w*.74f),8,
                    new[]{.88f,1f,.035f},new[]{0f,.12f,1f},Tint(snow,.96f+j*.01f),r,.10f);
        }
    }
    void Cactus(LandMesh m,Vector3 p,float h,Color leaf,System.Random r)
    {
        Color ridge=Tint(leaf,1.20f);
        Tube(m,p,p+Vector3.up*h,.29f,.19f,leaf,9);
        m.Blob(p+Vector3.up*h,new Vector3(.20f,.22f,.20f),leaf,r,7);
        for(int j=0;j<2;j++)
        {
            Vector3 d=Radial(j*3.14f+Rand(r,-.3f,.3f));
            Vector3 a=p+Vector3.up*h*(.38f+j*.19f),b=a+d*h*.24f;
            Vector3 end=b+Vector3.up*h*Rand(r,.20f,.30f);
            Tube(m,a,b,.16f,.16f,leaf,7); Tube(m,b,end,.16f,.12f,leaf,7);
            m.Blob(end,Vector3.one*.13f,ridge,r,5);
        }
        for(int j=0;j<6;j++)
        {
            Vector3 d=Radial(j*1.047f);
            Tube(m,p+d*.27f+Vector3.up*.1f,p+d*.19f+Vector3.up*h*.95f,.014f,.009f,ridge,3);
        }
        m.Blob(p+Vector3.up*(h+.17f),Vector3.one*.13f,new Color(1,.48f,.24f),r,5);
    }
    void Flower(LandMesh m,Vector3 p,Color bloom,System.Random r)
    {
        Color stem=new Color(.22f,.49f,.17f);
        Vector3 top=p+Vector3.up*Rand(r,.25f,.53f);
        Tube(m,p,top,.018f,.012f,stem,3);
        Leaf(m,p+Vector3.up*.10f,p+new Vector3(.18f,.23f,.06f),.055f,.03f,stem);
        for(int j=0;j<5;j++)
        {
            Vector3 d=Radial(j*1.2566f),s=Vector3.Cross(Vector3.up,d)*.05f;
            TopQuad(m,top,top+d*.075f-s+Vector3.up*.03f,top+d*.12f+Vector3.up*.045f,
                top+d*.075f+s+Vector3.up*.03f,bloom);
        }
        m.Blob(top+Vector3.up*.025f,Vector3.one*.035f,new Color(1,.72f,.13f),r,5);
    }
    bool OnStructure(int x,int z)
    {
        if(Mathf.Abs(x-N/2)<3 && Mathf.Abs(z-(N/2-18))<3) return true;
        foreach(var p in landmarks)
            if(Mathf.Abs(x-p.x)<3 && Mathf.Abs(z-p.y)<3) return true;
        return false;
    }
    void Shrub(LandMesh m,Vector3 p,float h,Color c,System.Random r)
    {
        if(biome==1)
        {
            for(int j=0;j<7;j++)
            {
                Vector3 d=Radial(j*.898f+Rand(r,0,.2f));
                Leaf(m,p,p+d*h*.65f+Vector3.up*h*Rand(r,.45f,.85f),h*.10f,h*.12f,c);
            }
            return;
        }
        for(int j=0;j<4;j++)
        {
            Vector3 d=Radial(j*1.571f+Rand(r,-.3f,.3f));
            Vector3 q=p+d*h*.29f+Vector3.up*h*Rand(r,.30f,.50f);
            m.Blob(q,new Vector3(h*.36f,h*.35f,h*.36f),Tint(c,Rand(r,.88f,1.08f)),r,6);
            Leaf(m,q,q+d*h*.34f+Vector3.up*h*.13f,h*.11f,h*.04f,Tint(c,1.12f));
        }
    }
    void CreateScenery()
    {
        const int tile=24;
        for(int tz=0;tz<N;tz+=tile) for(int tx=0;tx<N;tx+=tile)
        {
            var r=new System.Random(1403+biome*231+tx*71+tz*173);
            var m=new LandMesh(); var coll=new LandMesh();
            for(int i=0;i<21;i++)
            {
                int x=tx+r.Next(tile),z=tz+r.Next(tile);
                if(x<3||z<3||x>N-4||z>N-4||OnRoad(x,z)||NearLandmark(x,z)) continue;
                Vector3 p=Cell(x,z,.045f); float h=Rand(r,3.0f,5.7f);
                Color leaf=Tint(foliage[(x>=N/2?1:0)+(z>=N/2?2:0)],Rand(r,.91f,1.10f));
                if(biome==1) Cactus(m,p,h*.75f,leaf,r);
                else if(biome==2) Pine(m,p,h,leaf,r);
                else if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))>Half-17 || r.Next(3)==0) Palm(m,p,h,leaf,r);
                else if(r.Next(4)==0) Pine(m,p,h,leaf,r);
                else Broadleaf(m,p,h,leaf,r);
                coll.Form(p,new Vector3(.28f,h*.62f,.28f),6,new[]{1f,1f},new[]{0f,1f},Color.white,new System.Random(x*431+z*79));
            }
            for(int i=0;i<20;i++)
            {
                int x=tx+r.Next(tile),z=tz+r.Next(tile);
                if(OnRoad(x,z)||NearLandmark(x,z)) continue;
                Vector3 p=Cell(x,z,.035f); float s=Rand(r,.28f,1.25f);
                Color stone=biome==1?new Color(.65f,.43f,.27f):biome==2?new Color(.54f,.66f,.73f):new Color(.39f,.46f,.44f);
                m.Blob(p,new Vector3(s,s*.65f,s*.82f),stone,r,6);
                m.Blob(p+new Vector3(s*.7f,0,s*.35f),Vector3.one*s*.35f,Tint(stone,1.1f),r,5);
            }
            for(int i=0;i<15;i++)
            {
                int x=tx+r.Next(tile),z=tz+r.Next(tile);
                if(OnRoad(x,z)||OnStructure(x,z)) continue;
                Color c=biome==1?new Color(.25f,.53f,.34f):biome==2?new Color(.37f,.58f,.59f):new Color(.29f,.55f,.19f);
                Shrub(m,Cell(x,z,.035f),Rand(r,.55f,1.20f),Tint(c,Rand(r,.88f,1.12f)),r);
            }
            for(int i=0;i<100;i++)
            {
                int x=tx+r.Next(tile),z=tz+r.Next(tile);
                if(OnRoad(x,z)||OnStructure(x,z)) continue;
                Vector3 p=Cell(x,z,.045f)+new Vector3(Rand(r,-.36f,.36f),0,Rand(r,-.36f,.36f));
                Color grass=biome==1?new Color(.75f,.54f,.23f):biome==2?new Color(.58f,.77f,.76f):new Color(.28f,.53f,.18f);
                for(int j=0;j<7;j++)
                {
                    Vector3 d=Radial(j*.898f+Rand(r,0,.5f)),s=Vector3.Cross(Vector3.up,d)*.028f;
                    Vector3 root=p+d*.045f;
                    TopTri(m,root-s,root+d*Rand(r,.07f,.20f)+Vector3.up*Rand(r,.16f,.41f),root+s,Tint(grass,Rand(r,.87f,1.13f)));
                }
                if(i%8==0 && biome!=1)
                    Flower(m,p, i%3==0?new Color(.96f,.39f,.54f):new Color(.98f,.77f,.25f),r);
                if(i%19==0 && biome==1)
                    for(int j=0;j<5;j++) Leaf(m,p,p+Radial(j*1.257f)*.36f+Vector3.up*.26f,.08f,.04f,grass);
            }
            m.Finish("Detailed vegetation "+tx+","+tz,surface);
            coll.Finish("Tree trunks "+tx+","+tz,surface,true);
        }
        var buildings=new LandMesh(); var solids=new LandMesh(); var ar=new System.Random(913);
        for(int i=0;i<4;i++)
        {
            Vector3 p=Cell(landmarks[i].x,landmarks[i].y);
            var cottage=PlaceYume("Cottage",p,2.2f);
            if(cottage && i%2==1) cottage.transform.rotation=Quaternion.Euler(0,180,0);
            if(!cottage) DetailedCottage(buildings,p,i,ar);
            solids.Box(p+Vector3.up*1.35f,new Vector3(4.4f,2.7f,3.8f),Color.white);
        }
        Vector3 beacon=Cell(landmarks[4].x,landmarks[4].y);
        if(!PlaceYume("Lighthouse",beacon,2.45f)) DetailedBeacon(buildings,beacon,ar);
        buildings.Finish("Island architecture",surface); solids.Finish("Cottage collision",surface,true);
        CreateShoreAndFurniture(); CreateHorizon();
    }
    static void Window(LandMesh m,Vector3 p,float face,Color trim,Color glass)
    {
        m.Box(p,new Vector3(1.02f,1.04f,.16f),trim);
        m.Box(p+Vector3.forward*face*.09f,new Vector3(.82f,.83f,.055f),glass);
        m.Box(p+Vector3.forward*face*.13f,new Vector3(.055f,.85f,.045f),trim);
        m.Box(p+Vector3.forward*face*.13f,new Vector3(.85f,.055f,.045f),trim);
        m.Box(p+new Vector3(0,-.55f,face*.08f),new Vector3(1.14f,.10f,.33f),trim);
        for(int s=-1;s<=1;s+=2)
        {
            m.Box(p+new Vector3(s*.69f,0,0),new Vector3(.27f,.96f,.12f),Tint(trim,.75f));
            for(int k=-1;k<=1;k++) m.Box(p+new Vector3(s*.69f,k*.25f,face*.07f),new Vector3(.24f,.045f,.035f),trim);
        }
    }
    void DetailedCottage(LandMesh m,Vector3 p,int variant,System.Random r)
    {
        Color[] walls={new Color(.83f,.60f,.34f),new Color(.57f,.73f,.78f),new Color(.80f,.44f,.34f),new Color(.70f,.60f,.73f)};
        Color wood=new Color(.39f,.23f,.13f),trim=new Color(.91f,.80f,.60f),stone=new Color(.43f,.46f,.43f);
        Color roof=variant%2==0?new Color(.21f,.37f,.39f):new Color(.47f,.25f,.17f);
        Color glass=new Color(.24f,.59f,.69f);
        m.Box(p+Vector3.up*.20f,new Vector3(4.75f,.40f,4.12f),stone);
        for(int j=0;j<10;j++)
        {
            float x=-2.15f+j*.46f;
            for(int s=-1;s<=1;s+=2)
                m.Box(p+new Vector3(x,.23f,s*2.06f),new Vector3(.43f,.29f,.08f),Tint(stone,Rand(r,.84f,1.19f)));
        }
        m.Box(p+Vector3.up*1.54f,new Vector3(4.4f,2.32f,3.8f),walls[variant]);
        for(int j=0;j<10;j++)
        {
            float y=.49f+j*.225f;
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(p+new Vector3(0,y,s*1.92f),new Vector3(4.43f,.045f,.055f),Tint(walls[variant],.78f));
                m.Box(p+new Vector3(s*2.22f,y,0),new Vector3(.055f,.045f,3.8f),Tint(walls[variant],.78f));
            }
        }
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            m.Box(p+new Vector3(x*2.2f,1.55f,z*1.9f),new Vector3(.15f,2.4f,.15f),trim);
        Vector3 ridgeA=p+new Vector3(0,4.38f,-2.32f),ridgeB=p+new Vector3(0,4.38f,2.32f);
        m.Tri(p+new Vector3(-2.2f,2.69f,-1.91f),ridgeA,p+new Vector3(2.2f,2.69f,-1.91f),walls[variant]);
        m.Tri(p+new Vector3(2.2f,2.69f,1.91f),ridgeB,p+new Vector3(-2.2f,2.69f,1.91f),walls[variant]);
        for(int side=-1;side<=1;side+=2)
        {
            for(int row=0;row<5;row++) for(int col=0;col<10;col++)
            {
                float t0=row/5f,t1=(row+1)/5f;
                float x0=side*(2.62f*(1-t0)),x1=side*(2.62f*(1-t1));
                float z0=-2.32f+col*.464f,z1=z0+.453f;
                float y0=2.69f+1.69f*t0+row*.012f,y1=2.69f+1.69f*t1+row*.012f;
                Vector3 a=p+new Vector3(x0,y0,z0),b=p+new Vector3(x0,y0,z1);
                Vector3 c=p+new Vector3(x1,y1,z1),d=p+new Vector3(x1,y1,z0);
                Color tile=Tint(roof,Rand(r,.86f,1.16f));
                if(side<0) m.Quad(a,b,c,d,tile); else m.Quad(a,d,c,b,tile);
            }
            m.Box(p+new Vector3(side*2.58f,2.64f,0),new Vector3(.16f,.20f,4.75f),trim);
        }
        m.Box(p+Vector3.up*4.43f,new Vector3(.23f,.16f,4.75f),Tint(roof,.83f));
        m.Box(p+new Vector3(1.30f,3.90f,.96f),new Vector3(.60f,1.30f,.60f),stone);
        m.Box(p+new Vector3(1.30f,4.58f,.96f),new Vector3(.76f,.16f,.76f),Tint(stone,.8f));
        m.Box(p+new Vector3(0,1.35f,-1.97f),new Vector3(1.08f,2.08f,.17f),trim);
        m.Box(p+new Vector3(0,1.34f,-2.07f),new Vector3(.87f,1.91f,.12f),wood);
        m.Box(p+new Vector3(0,1.69f,-2.14f),new Vector3(.48f,.54f,.055f),glass);
        m.Blob(p+new Vector3(.31f,1.22f,-2.16f),Vector3.one*.075f,new Color(1,.70f,.19f),r,6);
        for(int s=-1;s<=1;s+=2)
        {
            Window(m,p+new Vector3(s*1.55f,1.72f,-1.97f),-1,trim,glass);
            Window(m,p+new Vector3(s*1.32f,1.72f,1.97f),1,trim,glass);
        }
        for(int j=0;j<3;j++) m.Box(p+new Vector3(0,.08f+j*.095f,-2.9f+j*.25f),new Vector3(1.85f,.16f,.48f),Tint(wood,1+j*.1f));
    }
    void DetailedBeacon(LandMesh m,Vector3 p,System.Random r)
    {
        Color cream=new Color(.92f,.81f,.58f),red=new Color(.71f,.24f,.15f),metal=new Color(.16f,.28f,.30f);
        m.Form(p,new Vector3(2.7f,.55f,2.7f),12,new[]{1f,1f},new[]{0f,1f},new Color(.44f,.46f,.43f),r,.015f);
        for(int j=0;j<6;j++)
        {
            float a=1.04f-j*.05f,b=1.04f-(j+1)*.05f;
            m.Form(p+Vector3.up*(.45f+j*1.65f),new Vector3(2.18f,1.65f,2.18f),12,
                new[]{a,b},new[]{0f,1f},j%2==0?cream:red,r,.006f);
        }
        m.Form(p+Vector3.up*10.25f,new Vector3(2.15f,.23f,2.15f),12,new[]{1f,1f},new[]{0f,1f},metal,r,0);
        for(int j=0;j<12;j++)
        {
            Vector3 d=Radial(j*6.283f/12),n=Radial((j+1)*6.283f/12);
            Tube(m,p+d*1.91f+Vector3.up*10.45f,p+d*1.91f+Vector3.up*11.38f,.04f,.04f,metal,4);
            Tube(m,p+d*1.91f+Vector3.up*11.38f,p+n*1.91f+Vector3.up*11.38f,.035f,.035f,metal,4);
            Tube(m,p+d*1.16f+Vector3.up*10.5f,p+d*1.16f+Vector3.up*12.2f,.07f,.07f,metal,5);
        }
        m.Form(p+Vector3.up*10.55f,new Vector3(1.12f,1.5f,1.12f),12,new[]{1f,1f},new[]{0f,1f},new Color(.96f,.68f,.27f),r,0);
        m.Form(p+Vector3.up*12.15f,new Vector3(1.62f,1.55f,1.62f),12,new[]{1f,.76f,.06f},new[]{0f,.25f,1f},red,r,.015f);
        Tube(m,p+Vector3.up*13.6f,p+Vector3.up*14.15f,.10f,.035f,metal,6);
        m.Box(p+new Vector3(0,1.36f,-2.20f),new Vector3(1.0f,1.85f,.15f),metal);
    }
    void CreateShoreAndFurniture()
    {
        var m=new LandMesh(); var r=new System.Random(348);
        Color sand=new Color(.84f,.72f,.47f),wet=new Color(.58f,.52f,.35f);
        Vector3 Edge(int side,float t,float radius,float y)
        {
            float s=(t*2-1)*radius;
            switch(side) {
                case 0:return new Vector3(s,y,-radius);
                case 1:return new Vector3(radius,y,s);
                case 2:return new Vector3(-s,y,radius);
                default:return new Vector3(-radius,y,-s);
            }
        }
        for(int side=0;side<4;side++) for(int j=0;j<64;j++)
        {
            float a=j/64f,b=(j+1)/64f;
            Vector3 p=Edge(side,a,Half,.001f),q=Edge(side,b,Half,.001f);
            Vector3 s=Edge(side,a,Half+3,-1.05f),t=Edge(side,b,Half+3,-1.05f);
            m.Quad(p,q,t,s,sand);
            m.Quad(s,t,Edge(side,b,Half+7,-2.85f),Edge(side,a,Half+7,-2.85f),wet);
        }
        Color metal=new Color(.17f,.29f,.29f),gold=new Color(.95f,.68f,.26f);
        for(int z=8;z<N-8;z+=14)
        {
            float x=N/2+Mathf.Sin((z-N/2)*.055f)*8;
            Vector3 p=Cell(Mathf.RoundToInt(x)+3,z,.06f);
            m.Box(p+Vector3.up*.13f,new Vector3(.47f,.26f,.47f),metal);
            Tube(m,p+Vector3.up*.25f,p+Vector3.up*2.72f,.105f,.07f,metal,7);
            m.Box(p+Vector3.up*2.74f,new Vector3(.56f,.12f,.56f),metal);
            m.Box(p+Vector3.up*3.04f,new Vector3(.40f,.51f,.40f),gold);
            for(int x1=-1;x1<=1;x1+=2) for(int z1=-1;z1<=1;z1+=2)
                Tube(m,p+new Vector3(x1*.23f,2.78f,z1*.23f),p+new Vector3(x1*.23f,3.3f,z1*.23f),.035f,.035f,metal,4);
            m.Form(p+Vector3.up*3.30f,new Vector3(.42f,.29f,.42f),4,new[]{1f,.1f},new[]{0f,1f},metal,r,0);
        }
        foreach(var mark in landmarks)
        {
            Vector3 p=Cell(mark.x+7,mark.y+6);
            Color stone=new Color(.43f,.48f,.46f);
            for(int i=0;i<5;i++)
            {
                float s=Rand(r,.55f,1.7f);
                m.Blob(p+new Vector3(Rand(r,-2,2),s*.25f,Rand(r,-2,2)),new Vector3(s,s*.85f,s*.82f),Tint(stone,Rand(r,.85f,1.14f)),r,7);
            }
        }
        m.Finish("Beach, lamps and rock outcrops",surface);
    }
    void CreateHorizon()
    {
        var r=new System.Random(5129); var mountains=new LandMesh();
        for(int i=0;i<34;i++)
        {
            float a=i*6.283f/34,dist=Rand(r,175,235),h=Rand(r,14,45);
            Vector3 p=Radial(a)*dist+Vector3.down*6;
            float w=Rand(r,17,35);
            mountains.Form(p,new Vector3(w,h,w),9,new[]{1f,.82f,.48f,.035f},new[]{0f,.27f,.68f,1f},new Color(.30f,.41f,.40f),r,.24f);
            if(h>30) mountains.Form(p+Vector3.up*h*.68f,new Vector3(w*.45f,h*.32f,w*.45f),9,
                new[]{.99f,.57f,.04f},new[]{0f,.48f,1f},new Color(.75f,.83f,.82f),r,.15f);
        }
        mountains.Finish("Distant mountain ranges",surface);
        var clouds=new LandMesh();
        for(int i=0;i<22;i++)
        {
            float a=i*6.283f/22,dist=Rand(r,95,160);
            Vector3 p=Radial(a)*dist+Vector3.up*Rand(r,24,42);
            Color white=new Color(.91f,.94f,.95f);
            clouds.Blob(p,new Vector3(11,2.0f,5),white,r);
            clouds.Blob(p+new Vector3(3,1.4f,0),new Vector3(5,2.7f,4),white,r);
            clouds.Blob(p+new Vector3(-4,.8f,1),new Vector3(5,2.1f,4),white,r);
        }
        clouds.Finish("Cloud banks",surface);
    }
    void CreateToolDetails()
    {
        var m=new LandMesh(); Color metal=new Color(.25f,.34f,.36f),silver=new Color(.70f,.78f,.79f);
        Color rubber=new Color(.11f,.19f,.19f),accent=new Color(.94f,.57f,.15f);
        for(int j=0;j<5;j++)
        {
            float y=-.19f+j*.062f;
            Tube(m,new Vector3(0,y,-.04f),new Vector3(0,y+.016f,-.04f),.079f,.079f,rubber,8);
        }
        m.Box(new Vector3(.02f,.075f,.10f),new Vector3(.20f,.075f,.13f),metal);
        m.Box(new Vector3(.02f,.103f,.21f),new Vector3(.27f,.022f,.13f),silver);
        m.Box(new Vector3(.02f,.107f,.06f),new Vector3(.12f,.025f,.055f),accent);
        for(int j=-1;j<=1;j+=2)
            Tube(m,new Vector3(j*.075f+.02f,.115f,.16f),new Vector3(j*.075f+.02f,.126f,.16f),.022f,.022f,metal,6);
        m.Finish("Scraper fittings",surface,false,hand);
    }
    void CreateStationDetails()
    {
        var m=new LandMesh(); Color metal=new Color(.16f,.28f,.29f),silver=new Color(.51f,.64f,.64f);
        Color gold=new Color(.94f,.65f,.23f),teal=new Color(.08f,.48f,.45f);
        Vector3 p=station.position;
        for(int s=-1;s<=1;s+=2)
        {
            m.Box(p+new Vector3(s*1.32f,.92f,0),new Vector3(.18f,1.48f,1.72f),metal);
            Tube(m,p+new Vector3(s*1.53f,.30f,.52f),p+new Vector3(s*1.53f,1.56f,.52f),.13f,.13f,silver,8);
            m.Box(p+new Vector3(s*1.53f,1.59f,.52f),new Vector3(.32f,.12f,.32f),gold);
        }
        for(int j=0;j<5;j++)
            m.Box(p+new Vector3(-.72f+j*.36f,1.42f,-.88f),new Vector3(.24f,.055f,.045f),j==4?gold:teal);
        for(int j=0;j<6;j++)
            m.Box(p+new Vector3(-1.6f+j*.64f,.255f,-1.42f),new Vector3(.32f,.025f,.13f),gold);
        m.Box(p+new Vector3(0,1.84f,0),new Vector3(1.66f,.10f,1.18f),metal);
        for(int j=0;j<6;j++) m.Box(p+new Vector3(-.64f+j*.255f,1.90f,0),new Vector3(.11f,.04f,.90f),silver);
        m.Finish("Recycling station fittings",surface);
    }
}

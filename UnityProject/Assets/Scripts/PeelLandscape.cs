using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class PeelGame
{
    // Static scenery is batched by region so the larger island stays inexpensive to draw.
    sealed class LandMesh
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            TriSmooth(a,b,c,n,n,n,color);
        }
        public void TriSmooth(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc,Color color)
        {
            int i=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(na); normals.Add(nb); normals.Add(nc);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }
        public void QuadSmooth(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd,Color col)
        { TriSmooth(a,b,c,na,nb,nc,col); TriSmooth(a,c,d,na,nc,nd,col); }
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
        public void Finish(string name,Material mat,bool collision=false,Transform parent=null)
        {
            if(vertices.Count==0) return;
            var go=new GameObject(name);
            if(parent) go.transform.SetParent(parent,false);
            var mesh=new Mesh { indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetNormals(normals); mesh.SetTriangles(indices,0);
            var tangents=new List<Vector4>(normals.Count);
            foreach(Vector3 n in normals)
            {
                Vector3 t=Vector3.Cross(n,Mathf.Abs(n.z)<.95f?Vector3.forward:Vector3.right).normalized;
                tangents.Add(new Vector4(t.x,t.y,t.z,1));
            }
            mesh.SetTangents(tangents); mesh.RecalculateBounds();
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
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ScraperImporter
{
    [Serializable] class Archive { public Part[] parts; }
    [Serializable] class Part
    {
        public int color,emission;
        public float metallic,roughness,strength;
        public bool textured;
        public float[] positions,normals,uv;
        public int[] triangles;
    }
    const string Source="Assets/Editor/ScraperMKII.json";
    const string Folder="Assets/Models/Tools";
    const string PrefabFolder="Assets/Resources/Tools";
    const string Prefab=PrefabFolder+"/ScraperMKII.prefab";
    const string ArchivePath=Folder+"/ScraperMKII.asset";
    const string TexturePath=Folder+"/BrushedSteel.png";

    static Color Hex(int value) => new Color(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,1);
    static Vector3[] Vectors(float[] a)
    {
        var result=new Vector3[a.Length/3];
        for(int i=0;i<result.Length;i++) result[i]=new Vector3(a[i*3],a[i*3+1],a[i*3+2]);
        return result;
    }
    static Vector2[] UVs(float[] a)
    {
        var result=new Vector2[a.Length/2];
        for(int i=0;i<result.Length;i++) result[i]=new Vector2(a[i*2],a[i*2+1]);
        return result;
    }
    static Texture2D SteelTexture()
    {
        if(!File.Exists(TexturePath))
        {
            const int size=512;
            int[] stops={0x798295,0xf4f6ff,0x909bad,0xffffff,0xa5adbd};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float t=Mathf.Clamp01((x*512f+y*210f)/(512f*512f+210f*210f))*4;
                int k=Mathf.Min(3,Mathf.FloorToInt(t));
                pixels[(size-1-y)*size+x]=Color.Lerp(Hex(stops[k]),Hex(stops[k+1]),t-k);
            }
            var random=new System.Random(214);
            for(int i=0;i<2000;i++)
            {
                int x=random.Next(size),y=random.Next(size),length=random.Next(1,151);
                Color ink=i%2==1?Color.white:Hex(0x101928);
                float alpha=i%2==1?34/255f:24/255f;
                for(int j=0;j<length && y+j<size;j++)
                {
                    int p=(size-1-y-j)*size+x;
                    pixels[p]=Color.Lerp(pixels[p],ink,alpha);
                }
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(TexturePath,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TexturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.wrapMode=TextureWrapMode.Repeat; importer.sRGBTexture=true;
            importer.filterMode=FilterMode.Trilinear; importer.anisoLevel=4;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
    }
    [MenuItem("Peel the World/Import scraper MK-II")]
    public static void Generate()
    {
        if(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab)) return;
        var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
        if(!source) throw new Exception("Scraper MK-II source missing");
        var archive=JsonUtility.FromJson<Archive>(source.text);
        Directory.CreateDirectory(Folder); Directory.CreateDirectory(PrefabFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var steel=SteelTexture();
        var shader=Shader.Find("Standard");
        if(!shader) throw new Exception("Standard shader missing");
        var root=new GameObject("Scraper MK-II");
        bool first=true;
        foreach(var part in archive.parts)
        {
            var mesh=new Mesh { name="MK-II geometry",indexFormat=IndexFormat.UInt32 };
            mesh.vertices=Vectors(part.positions); mesh.normals=Vectors(part.normals);
            mesh.uv=UVs(part.uv); mesh.triangles=part.triangles; mesh.RecalculateBounds();
            if(first) { AssetDatabase.CreateAsset(mesh,ArchivePath); first=false; }
            else AssetDatabase.AddObjectToAsset(mesh,ArchivePath);
            var mat=new Material(shader) { name="MK-II paint "+part.color.ToString("X6"),color=Hex(part.color) };
            mat.SetFloat("_Metallic",part.metallic*.55f);
            mat.SetFloat("_Glossiness",1-part.roughness);
            if(part.textured && steel) mat.mainTexture=steel;
            if(part.emission!=0 && part.strength>0)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",Hex(part.emission)*part.strength);
            }
            AssetDatabase.AddObjectToAsset(mat,ArchivePath);
            var piece=new GameObject(mat.name); piece.transform.SetParent(root.transform,false);
            piece.AddComponent<MeshFilter>().sharedMesh=mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }
}

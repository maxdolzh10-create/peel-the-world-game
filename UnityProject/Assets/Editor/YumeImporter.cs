using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class YumeImporter
{
    [Serializable] class Archive { public Model[] models; }
    [Serializable] class Model { public string name; public bool hasDrum; public float[] pivot; public Part[] parts; }
    [Serializable] class Part
    {
        public bool moving;
        public int color,emission;
        public float strength;
        public float[] positions,normals;
        public int[] triangles;
    }
    const string Source="Assets/Editor/YumeModels.json";
    const string MeshFolder="Assets/Models/Yume";
    const string PrefabFolder="Assets/Resources/Yume";

    static Color FromHex(int hex)
    {
        return new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f,1);
    }
    static Vector3[] Vectors(float[] a)
    {
        var result=new Vector3[a.Length/3];
        for(int i=0;i<result.Length;i++) result[i]=new Vector3(a[i*3],a[i*3+1],a[i*3+2]);
        return result;
    }
    [MenuItem("Peel the World/Import Yume models")]
    public static void Generate()
    {
        var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
        if(!source) throw new Exception("Yume model data missing");
        var archive=JsonUtility.FromJson<Archive>(source.text);
        Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(PrefabFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Shader shader=Shader.Find("Standard");
        if(!shader) throw new Exception("Standard shader missing");
        foreach(var model in archive.models)
        {
            string prefab=PrefabFolder+"/"+model.name+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(prefab)) continue;
            string archivePath=MeshFolder+"/"+model.name+".asset";
            var root=new GameObject(model.name);
            Transform drum=null;
            if(model.hasDrum)
            {
                drum=new GameObject("Drum_X").transform;
                drum.SetParent(root.transform,false);
                drum.localPosition=new Vector3(model.pivot[0],model.pivot[1],model.pivot[2]);
            }
            bool first=true;
            foreach(var part in model.parts)
            {
                var mesh=new Mesh { name=model.name+" geometry",indexFormat=IndexFormat.UInt32 };
                mesh.vertices=Vectors(part.positions); mesh.normals=Vectors(part.normals);
                mesh.triangles=part.triangles; mesh.RecalculateBounds();
                if(first) { AssetDatabase.CreateAsset(mesh,archivePath); first=false; }
                else AssetDatabase.AddObjectToAsset(mesh,archivePath);
                var material=new Material(shader) { name="Paint "+part.color.ToString("X6"),color=FromHex(part.color) };
                material.SetFloat("_Glossiness",.20f);
                if(part.emission!=0 && part.strength>0)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor",FromHex(part.emission)*part.strength);
                }
                AssetDatabase.AddObjectToAsset(material,archivePath);
                var piece=new GameObject(material.name);
                piece.transform.SetParent(part.moving && drum ? drum : root.transform,false);
                piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            PrefabUtility.SaveAsPrefabAsset(root,prefab);
            UnityEngine.Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }
}

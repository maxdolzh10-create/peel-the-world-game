using System.IO;
using UnityEditor;
using UnityEngine;

public static class VisualAssets
{
    const string DetailPath="Assets/Resources/surface_detail.png";
    static float Hash(int x,int y,int period)
    {
        x=(x%period+period)%period; y=(y%period+period)%period;
        uint h=unchecked((uint)(x*374761393+y*668265263));
        h=unchecked((h^(h>>13))*1274126177u);
        return (h^(h>>16))/4294967295f;
    }
    static float Noise(float x,float y,int period)
    {
        int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
        float u=x-ix,v=y-iy; u=u*u*(3-2*u); v=v*v*(3-2*v);
        return Mathf.Lerp(Mathf.Lerp(Hash(ix,iy,period),Hash(ix+1,iy,period),u),
            Mathf.Lerp(Hash(ix,iy+1,period),Hash(ix+1,iy+1,period),u),v);
    }
    [MenuItem("Peel the World/Generate surface detail")]
    public static void Generate()
    {
        if(File.Exists(DetailPath)) return;
        const int size=512;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
        {
            float u=(float)x/size,v=(float)y/size;
            float broad=Noise(u*4,v*4,4)*.43f+Noise(u*8,v*8,8)*.29f
                +Noise(u*16,v*16,16)*.18f+Noise(u*32,v*32,32)*.10f;
            float fine=Noise(u*32,v*32,32)*.32f+Noise(u*64,v*64,64)*.28f
                +Noise(u*128,v*128,128)*.24f+Noise(u*256,v*256,256)*.16f;
            float speck=Hash(x,y,size);
            pixels[y*size+x]=new Color32((byte)(broad*255),(byte)(fine*255),(byte)(speck*255),255);
        }
        texture.SetPixels32(pixels); texture.Apply();
        File.WriteAllBytes(DetailPath,texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(DetailPath,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(DetailPath);
        importer.sRGBTexture=false; importer.wrapMode=TextureWrapMode.Repeat;
        importer.filterMode=FilterMode.Trilinear; importer.mipmapEnabled=true;
        importer.anisoLevel=4; importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}

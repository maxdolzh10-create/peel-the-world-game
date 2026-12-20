using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VisualPreview
{
    public static void Render()
    {
        string[] args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,"-previewPath");
        if(index<0 || index+1>=args.Length) throw new Exception("Preview path missing");
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new Exception("A graphics device is required");
        ScraperImporter.Generate();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Preview world");
        var game=root.AddComponent<PeelGame>();
        game.surfaceShader=Shader.Find("Peel/Surface");
        game.standardShader=Shader.Find("Standard");
        game.skyShader=Shader.Find("Skybox/Procedural");
        game.oceanShader=Shader.Find("Peel/Ocean");
        typeof(PeelGame).GetMethod("CreateWorld",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
        var camera=new GameObject("Preview camera").AddComponent<Camera>();
        camera.transform.position=new Vector3(0,1.85f,-23);
        camera.transform.rotation=Quaternion.Euler(8,-38,0);
        camera.fieldOfView=70; camera.nearClipPlane=.07f; camera.farClipPlane=600;
        camera.clearFlags=CameraClearFlags.Skybox;
        var hand=new GameObject("Scraper preview").transform;
        hand.SetParent(camera.transform,false); hand.localPosition=new Vector3(.43f,-.35f,.7f);
        if(!PeelGame.AttachScraper(hand)) throw new Exception("Scraper prefab missing");
        var target=new RenderTexture(1280,720,24);
        camera.targetTexture=target;
        camera.Render();
        var previous=RenderTexture.active; RenderTexture.active=target;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
        File.WriteAllBytes(args[index+1],image.EncodeToPNG());
        RenderTexture.active=previous;
        UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(target);
    }
}

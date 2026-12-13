using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TeamGame.Maps;

public static class CreatePixelMaps
{
    [MenuItem("Tools/Team Game/Create Three Pixel Maps")]
    public static void Create()
    {
        const string folder = "Assets/Maps/Scenes";
        if (!AssetDatabase.IsValidFolder("Assets/Maps")) AssetDatabase.CreateFolder("Assets", "Maps");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Maps", "Scenes");
        string[] names = { "Naruto_LeafVillage", "OnePiece_PirateIsland", "Bleach_SoulCity" };
        for(int i=0;i<names.Length;i++)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag="MainCamera"; camera.orthographic=true; camera.orthographicSize=5.625f;
            camera.transform.position=new Vector3(0,0,-10); camera.backgroundColor=Color.black;
            camera.gameObject.AddComponent<AudioListener>();
            var map=new GameObject(names[i]).AddComponent<PixelMap>();
            map.theme=(MapTheme)i;
            string imagePath="Assets/Maps/"+names[i]+".png";
            AssetDatabase.ImportAsset(imagePath, ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(imagePath) as TextureImporter;
            if(importer == null) throw new System.InvalidOperationException("Map image missing: " + imagePath);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=83.6f;
            importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            map.backgroundSprite=AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
            if(map.backgroundSprite == null) throw new System.InvalidOperationException("Sprite import failed: " + imagePath);
            map.InitializeRoute();
            var music=map.gameObject.AddComponent<AudioSource>();
            string audioPath="Assets/Maps/Audio/"+new [] { "LeafVillage", "PirateIsland", "SoulCity" }[i]+".wav";
            AssetDatabase.ImportAsset(audioPath, ImportAssetOptions.ForceSynchronousImport);
            music.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
            if (music.clip == null) throw new System.InvalidOperationException("Music import failed: " + audioPath);
            music.loop=true; music.playOnAwake=true; music.volume=0.8f;
            EditorSceneManager.SaveScene(scene,folder+"/"+names[i]+".unity");
        }
        AssetDatabase.Refresh();
        Debug.Log("Created three maps in " + folder + ". Open a scene and press Play to preview.");
    }
}

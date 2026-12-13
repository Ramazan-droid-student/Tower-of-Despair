using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using TeamGame.Maps;

public static class PrototypeBuilder
{
    static readonly string[] Scenes={"Assets/Scenes/Prototype.unity","Assets/Scenes/PirateIsland.unity","Assets/Scenes/SoulCity.unity"};
    [MenuItem("Tower of Desire/Rebuild prototype scene")]
    public static void Create()
    {
        foreach(string texturePath in AssetDatabase.GetAllAssetPaths().Where(x=>x.StartsWith("Assets/Resources/") && x.EndsWith(".png")))
        {
            var importer=AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if(importer==null)continue;
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=36;
            importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;
            importer.maxTextureSize=2048;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=texturePath.Contains("Bosses/") ? new Vector2(.5f,2f/96f) : new Vector2(.5f,.5f);
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
        Directory.CreateDirectory("Assets/Prefabs");Directory.CreateDirectory("Assets/Data");
        var names=new[]{"Madara","Doflamingo","Aizen"};
        var display=new[]{"Мадара","Дофламинго","Айзен"};
        var universes=new[]{"NARUTO","ONE PIECE","BLEACH"};
        Color[] colors={new Color(.93f,.39f,.4f),new Color(1,.54f,.79f),new Color(.62f,.7f,1)};
        var definitions=new BossDefinition[3];
        for(int i=0;i<3;i++)
        {
            string assetPath="Assets/Data/"+names[i]+".asset";
            var data=AssetDatabase.LoadAssetAtPath<BossDefinition>(assetPath);
            if(!data){data=ScriptableObject.CreateInstance<BossDefinition>();AssetDatabase.CreateAsset(data,assetPath);}
            data.displayName=display[i];data.universe=universes[i];data.accent=colors[i];
            data.nativeFacingLeft=i==1;
            data.speed=new[]{.95f,1.15f,.8f}[i];data.maxHealth=new[]{1800f,1400f,2200f}[i];
            data.walkFrames=Directory.GetFiles("Assets/Resources/Bosses/"+names[i],"walk_*.png").OrderBy(x=>x).Select(x=>AssetDatabase.LoadAssetAtPath<Sprite>(x.Replace('\\','/'))).ToArray();
            EditorUtility.SetDirty(data);definitions[i]=data;
        }
        var template=new GameObject("Boss");var walker=template.AddComponent<BossWalker>();
        var visual=new GameObject("Animated sprite").AddComponent<SpriteRenderer>();visual.transform.SetParent(template.transform);
        visual.sprite=definitions[0].walkFrames[0];visual.transform.localScale=Vector3.one*.6f;
        walker.visual=visual;walker.definition=definitions[0];
        var shadow=new GameObject("Shadow").AddComponent<SpriteRenderer>();shadow.transform.SetParent(template.transform);
        shadow.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Shadow.png");shadow.transform.localScale=Vector3.one*.55f;shadow.sortingOrder=10;
        var prefab=PrefabUtility.SaveAsPrefabAsset(template,"Assets/Prefabs/Boss.prefab").GetComponent<BossWalker>();Object.DestroyImmediate(template);
        PlayerSettings.companyName="Tower of Desire";PlayerSettings.productName="Tower of Desire";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        string[] sources={"Naruto_LeafVillage","OnePiece_PirateIsland","Bleach_SoulCity"};
        string[] titles={"ДЕРЕВНЯ ЛИСТА","ПИРАТСКИЙ ОСТРОВ","ГОРОД ДУШ"};
        AssetDatabase.SaveAssets();
        for(int i=0;i<sources.Length;i++)
        {
            var scene=EditorSceneManager.OpenScene("Assets/Maps/Scenes/"+sources[i]+".unity",OpenSceneMode.Single);
            var map=Object.FindAnyObjectByType<PixelMap>();map.InitializeRoute();
            var renderer=map.gameObject.GetComponent<SpriteRenderer>();
            if(!renderer)renderer=map.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite=map.backgroundSprite;renderer.sortingOrder=-100;
            var cam=Object.FindAnyObjectByType<Camera>();
            cam.orthographic=true;cam.orthographicSize=5.625f;
            cam.transform.position=new Vector3(0,0,-10);
            if(!cam.GetComponent<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
            var path=new GameObject("Boss Route - sourced from PixelMap.Route").AddComponent<RoutePath>();
            path.mapSource=map;
            path.waypoints=new Transform[map.Route.Count];
            for(int n=0;n<map.Route.Count;n++)
            {
                var p=new GameObject("Waypoint "+n).transform;p.SetParent(path.transform);
                p.position=map.Route[n];path.waypoints[n]=p;
            }
            var game=new GameObject("Prototype controller").AddComponent<PrototypeGame>();
            game.route=path;
            game.bosses=names.Select(n=>AssetDatabase.LoadAssetAtPath<BossDefinition>("Assets/Data/"+n+".asset")).ToArray();
            game.bossPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Boss.prefab").GetComponent<BossWalker>();
            game.mapTitle=titles[i];
            Validate();
            EditorSceneManager.SaveScene(scene,Scenes[i]);
        }
        EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Scenes[0],OpenSceneMode.Single);
        Debug.Log("TOWER_OF_DESIRE_SCENE_READY");
    }
    public static void Validate()
    {
        var route=Object.FindAnyObjectByType<RoutePath>().Points;
        foreach(var data in Object.FindAnyObjectByType<PrototypeGame>().bosses)
        {
            if(data.walkFrames.Length<4 || data.walkFrames.Any(x=>!x))throw new System.Exception("Missing animation: "+data.name);
            if(data.walkFrames.Any(x=>Mathf.Abs(x.pivot.y-2)>0.1f))throw new System.Exception("Sprite feet pivot is wrong: "+data.name);
            var obj=new GameObject("Movement validation");var walker=obj.AddComponent<BossWalker>();walker.visual=obj.AddComponent<SpriteRenderer>();
            walker.Initialize(data,route,null);walker.Tick(.5f);
            if(walker.DistanceTravelled<=0)throw new System.Exception("Boss did not move");
            var frozen=walker.transform.position;walker.Tick(0);
            if(walker.transform.position!=frozen)throw new System.Exception("Pause moved boss");
            walker.Tick(1000);
            if(!walker.Finished || Vector3.Distance(walker.transform.position,route[route.Length-1])>.001f)throw new System.Exception("Route completion failed");
            Object.DestroyImmediate(obj);
            Debug.Log("PASS movement / pause / exact endpoint: "+data.displayName+" frames="+data.walkFrames.Length);
        }
    }
    public static void Build()
    {
        Create();Directory.CreateDirectory("../Tower of Desire Play");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,locationPathName="../Tower of Desire Play/Tower of Desire.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+report.summary.result);
        Debug.Log("TOWER_OF_DESIRE_BUILD_SUCCEEDED");
    }
}


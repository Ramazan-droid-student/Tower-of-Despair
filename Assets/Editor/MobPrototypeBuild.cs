using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MobPrototypeBuild
{
    [MenuItem("Tower of Desire/Build current maps (preserve routes)")]
    public static void Build()
    {
        CampaignEditorWindow.EnsureAsset().Validate();
        ValidateFreshImport();
        foreach(string path in Directory.GetFiles("Assets/Resources/Mobs","*.png",SearchOption.AllDirectories))
        {
            var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
            MobTextureImporter.Configure(importer);
            importer.SaveAndReimport();
        }
        foreach(TeamGame.Maps.MapTheme theme in Enum.GetValues(typeof(TeamGame.Maps.MapTheme)))
        {
        var mobs=MobRoster.Load(theme);
        foreach(var data in mobs)
        {
            var obj=new GameObject("Mob validation");var walker=obj.AddComponent<BossWalker>();walker.visual=obj.AddComponent<SpriteRenderer>();
            var route=new[]{Vector3.zero,new Vector3(2,0,0),new Vector3(2,2,0)};
            walker.Initialize(data,route,null);walker.Tick(.1f);
            if(!Mathf.Approximately(walker.visual.transform.localScale.x,.42f))throw new Exception("Expected 30 percent smaller mob");
            if(walker.DistanceTravelled<=0 || !walker.visual.flipX)throw new Exception("Mob direction/movement failed");
            walker.Tick(100);if(!walker.Finished || walker.transform.position!=route[2])throw new Exception("Mob route failed");
            if(data.walkFrames.Any(x=>Mathf.Abs(x.pivot.y-2)>.01f))throw new Exception("Mob feet pivot failed");
            if(BossAbilityCatalog.For(data)!=null)throw new Exception("Ordinary mob received a boss ability");
            UnityEngine.Object.DestroyImmediate(obj);
            Debug.Log("MOB_VALIDATED: "+theme+" / "+data.displayName+" frames="+data.walkFrames.Length);
        }
        }
        Directory.CreateDirectory("../Tower of Desire Play");
        var scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();
        if(scenes.Length!=3)throw new Exception("Expected current three map scenes");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName="../Tower of Desire Play/Tower of Desire.exe",target=BuildTarget.StandaloneWindows64});
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
        Debug.Log("MOB_BUILD_SUCCEEDED: existing scenes and routes preserved");
    }
    static void ValidateFreshImport()
    {
        const string path="Assets/Resources/Mobs/__ImportProbe.png";
        try
        {
            File.Copy("Assets/Resources/Mobs/OnePiece/Scout/move_00.png",path,true);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            // Reproduce settings left by Unity's default texture import.
            importer.npotScale=TextureImporterNPOTScale.ToNearest;
            importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=true;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture.width!=112 || texture.height!=96 || importer.npotScale!=TextureImporterNPOTScale.None || importer.filterMode!=FilterMode.Point || importer.mipmapEnabled)throw new Exception("Fresh mob import resized or blurred the PNG");
            Debug.Log("MOB_IMPORT_PASS: default and legacy settings corrected automatically; 112 x 96 retained");
        }
        finally {AssetDatabase.DeleteAsset(path);}
    }
}

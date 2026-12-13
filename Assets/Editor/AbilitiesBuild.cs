using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TeamGame.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AbilitiesBuild
{
    public static void Build()
    {
        foreach(string path in Directory.GetFiles("Assets/Resources/BossAudio","*",SearchOption.AllDirectories).Where(p=>new[]{".wav",".mp3",".ogg"}.Contains(Path.GetExtension(p).ToLowerInvariant())))
        {
            var importer=(AudioImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            var settings=importer.defaultSampleSettings;
            bool isTheme=Path.GetFileNameWithoutExtension(path)=="Theme";
            settings.loadType=isTheme?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=isTheme?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
            settings.quality=.8f;
            importer.defaultSampleSettings=settings;importer.forceToMono=!isTheme;importer.SaveAndReimport();
        }
        foreach(string id in new[]{"Madara","Doflamingo","Aizen"})
        {
            var clip=Resources.Load<AudioClip>("BossAudio/"+id+"/Theme");
            if(!clip || clip.length<10)throw new Exception("Missing boss theme: "+id);
            Debug.Log("BOSS_THEME_ASSET_PASS: "+id+" "+clip.length+" seconds");
        }
        foreach(string id in new[]{"Madara","Aizen"})
        {
            var clip=Resources.Load<AudioClip>("BossAudio/"+id+"/Voice");
            if(!clip || clip.length<2 || clip.length>7)throw new Exception("Missing or invalid Japanese voice: "+id);
            Debug.Log("BOSS_VOICE_ASSET_PASS: "+id+" "+clip.length+" seconds");
        }
        var images=Directory.GetFiles("Assets/Resources/Abilities","*.png",SearchOption.AllDirectories).Concat(Directory.GetFiles("Assets/Resources/UI","*.png",SearchOption.AllDirectories));
        foreach(string path in images)
        {
            var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;
            importer.SaveAndReimport();
        }
        foreach(string id in new[]{"Madara","Doflamingo","Aizen"})
        {
            var profile=BossAbilityCatalog.Load(id);
            if(profile.castFrames.Length<3 || (profile.kind!=BossAbilityKind.Illusion && profile.effectFrames.Length<3))throw new Exception("Missing action frames: "+id);
            if(profile.castFrames.Any(x=>x.texture.width!=224 || x.texture.height!=128))throw new Exception("Ability canvas resized: "+id);
            Debug.Log("ABILITY_ASSETS_PASS: "+id+" action="+profile.castFrames.Length+" effect="+profile.effectFrames.Length);
        }
        var fingerprints=new HashSet<string>();
        var routeWindow=ScriptableObject.CreateInstance<RouteEditorWindow>();
        try
        {
        foreach(var sceneInfo in EditorBuildSettings.scenes.Where(x=>x.enabled))
        {
            var scene=EditorSceneManager.OpenScene(sceneInfo.path,OpenSceneMode.Single);
            if(routeWindow.BoundScenePath!=sceneInfo.path)throw new Exception("Route editor kept previous map after switch: "+scene.name);
            var game=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<PrototypeGame>(true)).Single();
            var map=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<PixelMap>(true)).Single();
            var actual=game.route.Points;
            if(game.route.mapSource!=map || !actual.Select(x=>(Vector2)x).SequenceEqual(map.Route))throw new Exception("Wrong scene route: "+scene.name);
            string fingerprint=string.Join(";",actual.Select(p=>p.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+","+p.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            if(!fingerprints.Add(fingerprint))throw new Exception("Maps share the same route: "+scene.name);
            Debug.Log("MAP_ROUTE_PASS: "+scene.name+" owns "+actual.Length+" distinct route points");
        }
        }
        finally {UnityEngine.Object.DestroyImmediate(routeWindow);}
        Debug.Log("ROUTE_EDITOR_SWITCH_PASS: editor binds to each newly opened scene");
        MobPrototypeBuild.Build();
        Debug.Log("ABILITIES_BUILD_SUCCEEDED");
    }
}

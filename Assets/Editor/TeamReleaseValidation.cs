using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TeamGame.Maps;

public static class TeamReleaseValidation
{
    public static void Validate()
    {
        var config=AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Resources/Levels/Campaign.asset");
        if(!config)throw new Exception("Campaign asset or script reference missing on clean import");config.Validate();
        foreach(var sceneInfo in EditorBuildSettings.scenes.Where(s=>s.enabled))
        {
            var scene=EditorSceneManager.OpenScene(sceneInfo.path,OpenSceneMode.Single);
            var game=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PrototypeGame>(true)).Single();
            var map=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PixelMap>(true)).Single();
            if(!game.route || !game.bossPrefab || !game.bossPrefab.visual || !map.backgroundSprite || game.route.Points.Length<2 || game.route.mapSource!=map)throw new Exception("Missing scene references: "+scene.name);
            if(!game.bosses.Any(b=>b && b.universe==MobRoster.UniverseName(map.theme)))throw new Exception("Missing boss template: "+scene.name);
            foreach(var mob in MobRoster.Load(map.theme))
            {
                if(mob.walkFrames.Any(f=>f.texture.width!=112 || f.texture.height!=96 || f.texture.filterMode!=FilterMode.Point))throw new Exception("Invalid clean mob import");
                UnityEngine.Object.DestroyImmediate(mob);
            }
            Debug.Log("TEAM_SCENE_IMPORT_PASS: "+scene.name+" route / background / prefab / boss / mob textures");
        }
        foreach(string id in new[]{"Madara","Doflamingo","Aizen"})
        {
            var ability=BossAbilityCatalog.Load(id);var portrait=Resources.Load<Texture2D>("UI/BossPortraits/"+id);
            var background=Resources.Load<Texture2D>("UI/BossDialogueBackgrounds/"+id);
            if(!background || background.filterMode!=FilterMode.Point)throw new Exception("Missing styled dialogue background: "+id);
            if(ability.castFrames.Any(f=>f.texture.width!=224 || f.texture.height!=128) || !portrait || portrait.width!=32 || portrait.height!=40)throw new Exception("Invalid action or portrait import: "+id);
            foreach(string slot in new[]{"Voice","Theme"})if(!Resources.Load<AudioClip>("BossAudio/"+id+"/"+slot))throw new Exception("Missing audio: "+id+"/"+slot);
        }
        Debug.Log("TEAM_CLEAN_IMPORT_PASS: campaign references / three scenes / nine mob types / actions / portraits / audio");
    }
}

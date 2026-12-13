using System;
using System.Collections.Generic;
using System.Linq;
using TeamGame.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RouteToolValidation
{
    public static void Build()
    {
        string temporary="Assets/Scenes/__RouteToolValidation.unity";
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes.First(x=>x.enabled).path,OpenSceneMode.Single);
        var original=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var map=new GameObject("Test route").AddComponent<PixelMap>();
            map.route=new List<Vector2>{new Vector2(-8,-2),new Vector2(0,1),new Vector2(8,2)};
            RouteEditOperations.Move(map,1,new Vector2(1,2));Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            if(map.route[1]!=new Vector2(0,1))throw new Exception("Route undo failed");
            Undo.PerformRedo();
            if(map.route[1]!=new Vector2(1,2))throw new Exception("Route redo failed");
            int inserted=RouteEditOperations.Insert(map,new Vector2(4,2));
            if(inserted!=2 || map.route.Count!=4)throw new Exception("Nearest segment insertion failed");
            RouteEditOperations.Remove(map,0);RouteEditOperations.Remove(map,0);
            if(RouteEditOperations.Remove(map,0) || map.route.Count!=2)throw new Exception("Route must keep two endpoints");
            var bounds=RouteEditOperations.WorldBounds(map);var canvas=new Rect(25,80,900,500);
            foreach(var p in new[]{new Vector2(-10.2f,0),new Vector2(3,-2),new Vector2(9,4)})
                if(Vector2.Distance(RouteEditOperations.ToWorld(RouteEditOperations.ToCanvas(p,bounds,canvas),bounds,canvas),p)>.0001f)throw new Exception("Map coordinate conversion failed");
            if(RouteEditOperations.NearestSegment(new[]{Vector2.zero,Vector2.zero,Vector2.right},new Vector2(.5f,0))!=1)throw new Exception("Duplicate route point handling failed");
            Vector2[] expected=map.route.ToArray();
            Undo.ClearUndo(map);
            EditorSceneManager.SaveScene(scene,temporary);
            EditorSceneManager.CloseScene(scene,true);
            scene=EditorSceneManager.OpenScene(temporary,OpenSceneMode.Additive);
            var loaded=scene.GetRootGameObjects().SelectMany(x=>x.GetComponents<PixelMap>()).Single();
            if(!loaded.route.SequenceEqual(expected))throw new Exception("Saved route reload failed");
            Debug.Log("ROUTE_TOOL_PASS: move / insert nearest segment / delete / endpoint protection / Undo / Redo / coordinates / save and reload");
        }
        finally
        {
            if(scene.IsValid() && scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
            if(original.IsValid() && original.isLoaded)SceneManager.SetActiveScene(original);
            AssetDatabase.DeleteAsset(temporary);
        }
        MobPrototypeBuild.Build();
    }
}

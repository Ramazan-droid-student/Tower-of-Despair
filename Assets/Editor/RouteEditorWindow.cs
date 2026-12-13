using System;
using System.Collections.Generic;
using TeamGame.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RouteEditOperations
{
    public static void Changed(PixelMap map)
    {
        EditorUtility.SetDirty(map);
        if(map.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        SceneView.RepaintAll();
    }
    public static void Move(PixelMap map,int index,Vector2 point)
    {
        if(index<0 || index>=map.route.Count)return;
        Undo.RecordObject(map,"Переместить точку маршрута");map.route[index]=point;Changed(map);
    }
    public static int Insert(PixelMap map,Vector2 point)
    {
        int after=NearestSegment(map.route,point);
        Undo.RecordObject(map,"Добавить точку маршрута");map.route.Insert(after+1,point);Changed(map);return after+1;
    }
    public static bool Remove(PixelMap map,int index)
    {
        if(map.route.Count<=2 || index<0 || index>=map.route.Count)return false;
        Undo.RecordObject(map,"Удалить точку маршрута");map.route.RemoveAt(index);Changed(map);return true;
    }
    public static int NearestSegment(IReadOnlyList<Vector2> points,Vector2 p)
    {
        int found=-1;float best=float.PositiveInfinity;
        for(int i=0;i+1<points.Count;i++)
        {
            Vector2 ab=points[i+1]-points[i];
            float t=ab.sqrMagnitude<.000001f?0:Mathf.Clamp01(Vector2.Dot(p-points[i],ab)/ab.sqrMagnitude);
            float distance=(p-points[i]-t*ab).sqrMagnitude;
            if(distance<best){found=i;best=distance;}
        }
        return found;
    }
    public static Rect WorldBounds(PixelMap map)
    {
        if(!map.backgroundSprite)return new Rect(-10,-5.625f,20,11.25f);
        var b=map.backgroundSprite.bounds;
        Vector3 size=Vector3.Scale(b.size,map.transform.lossyScale);
        Vector3 center=map.transform.TransformPoint(b.center);
        return new Rect(center.x-size.x/2,center.y-size.y/2,size.x,size.y);
    }
    public static Vector2 ToCanvas(Vector2 world,Rect bounds,Rect canvas)
        =>new Vector2(canvas.x+(world.x-bounds.x)/bounds.width*canvas.width,canvas.y+(bounds.yMax-world.y)/bounds.height*canvas.height);
    public static Vector2 ToWorld(Vector2 pixel,Rect bounds,Rect canvas)
        =>new Vector2(bounds.x+(pixel.x-canvas.x)/canvas.width*bounds.width,bounds.yMax-(pixel.y-canvas.y)/canvas.height*bounds.height);
}

public class RouteEditorWindow : EditorWindow
{
    public string BoundScenePath=>map?map.gameObject.scene.path:"";
    [SerializeField] PixelMap map;
    [SerializeField] int selected=-1;
    [SerializeField] int mode;
    bool sceneHandles=true,dragging,canvasFocused;
    int undoGroup;
    readonly string[] modes={"Переместить","Добавить","Удалить"};
    [MenuItem("Tower of Desire/Редактор маршрута")]
    public static void Open()
    {
        var window=GetWindow<RouteEditorWindow>("Маршрут Tower of Desire");window.minSize=new Vector2(680,530);window.FindMap();window.Show();
    }
    public static void OpenFor(PixelMap target)
    {
        Open();var window=GetWindow<RouteEditorWindow>();if(target)window.map=target;window.Repaint();
    }
    [InitializeOnLoadMethod]
    static void ShowOnInstall()
    {
        if(Application.isBatchMode)return;
        EditorApplication.delayCall+=()=>
        {
            const string key="TowerOfDesire.RouteEditorInstalled.v1";
            if(SessionState.GetBool(key,false))return;
            SessionState.SetBool(key,true);Open();
        };
    }
    void OnEnable()
    {
        SceneView.duringSceneGui+=DrawScene;Undo.undoRedoPerformed+=Repaint;
        EditorSceneManager.activeSceneChangedInEditMode+=SceneChanged;
        EditorSceneManager.sceneOpened+=SceneOpened;
        SceneManager.activeSceneChanged+=SceneChanged;
        SceneManager.sceneLoaded+=SceneLoaded;
        EditorApplication.delayCall+=Rebind;
    }
    void OnDisable()
    {
        SceneView.duringSceneGui-=DrawScene;Undo.undoRedoPerformed-=Repaint;
        EditorSceneManager.activeSceneChangedInEditMode-=SceneChanged;
        EditorSceneManager.sceneOpened-=SceneOpened;
        SceneManager.activeSceneChanged-=SceneChanged;
        SceneManager.sceneLoaded-=SceneLoaded;
        EditorApplication.delayCall-=Rebind;
    }
    void SceneChanged(Scene previous,Scene current){Rebind();}
    void SceneOpened(Scene scene,OpenSceneMode mode){Rebind();}
    void SceneLoaded(Scene scene,LoadSceneMode mode){Rebind();}
    void Rebind(){if(!this)return;FindMap();dragging=false;canvasFocused=false;Repaint();}
    void FindMap()
    {
        var active=SceneManager.GetActiveScene();
        foreach(var candidate in UnityEngine.Object.FindObjectsByType<PixelMap>(FindObjectsSortMode.None))
            if(candidate.gameObject.scene==active){map=candidate;selected=-1;return;}
        map=null;
    }
    void OnGUI()
    {
        GUILayout.Label("Маршрут врагов",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Перетаскивай точки прямо на картинке. Зелёная — вход, красная — выход. Изменения вступят в силу при следующем запуске волны.",MessageType.Info);
        string[] paths={"Assets/Scenes/Prototype.unity","Assets/Scenes/PirateIsland.unity","Assets/Scenes/SoulCity.unity"};
        string[] titles={"Наруто — деревня Листа","One Piece — пиратский остров","Блич — город Душ"};
        int current=Array.IndexOf(paths,SceneManager.GetActiveScene().path);
        int choice=EditorGUILayout.Popup("Игровая карта",current,titles);
        if(choice>=0 && choice!=current)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                SceneManager.LoadScene(System.IO.Path.GetFileNameWithoutExtension(paths[choice]),LoadSceneMode.Single);
            else
            {
                var active=SceneManager.GetActiveScene();
                if(active.isDirty && !EditorSceneManager.SaveScene(active))return;
                EditorSceneManager.OpenScene(paths[choice],OpenSceneMode.Single);
            }
            Rebind();GUIUtility.ExitGUI();
        }
        GUILayout.Label("Перед сменой карты сохраняется текущая сцена. У каждой карты свои точки.",EditorStyles.miniLabel);
        EditorGUILayout.BeginHorizontal();
        map=(PixelMap)EditorGUILayout.ObjectField("Карта",map,typeof(PixelMap),true);
        if(GUILayout.Button("Текущая сцена",GUILayout.Width(120)))FindMap();
        EditorGUILayout.EndHorizontal();
        if(!map)
        {
            EditorGUILayout.HelpBox("Открой игровую сцену Prototype, PirateIsland или SoulCity, затем нажми «Текущая сцена».",MessageType.Warning);return;
        }
        GUILayout.Label("Сцена: "+map.gameObject.scene.name+"   |   Маршрут: "+map.route.Count+" точек",EditorStyles.miniLabel);
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("Останови Play, чтобы правки маршрута сохранились.",MessageType.Warning);
            if(GUILayout.Button("Остановить Play"))EditorApplication.isPlaying=false;
            return;
        }
        mode=GUILayout.Toolbar(mode,modes,GUILayout.Height(28));
        EditorGUILayout.BeginHorizontal();
        sceneHandles=GUILayout.Toggle(sceneHandles,"Точки в окне Scene");
        GUILayout.FlexibleSpace();
        if(GUILayout.Button("Отменить")){Undo.PerformUndo();Repaint();}
        if(GUILayout.Button("Повторить")){Undo.PerformRedo();Repaint();}
        if(GUILayout.Button("Сохранить сцену",GUILayout.Width(145)))EditorSceneManager.SaveScene(map.gameObject.scene);
        EditorGUILayout.EndHorizontal();
        GUILayout.Label("Shift + клик — добавить между ближайшими точками  •  Ctrl + Shift + клик — удалить",EditorStyles.miniLabel);
        Rect bounds=RouteEditOperations.WorldBounds(map);
        float width=Mathf.Max(100,position.width-32);
        float height=Mathf.Min(width*bounds.height/bounds.width,Mathf.Max(150,position.height-320));
        Rect outer=GUILayoutUtility.GetRect(width,height+24);
        float canvasWidth=height*bounds.width/bounds.height;
        Rect canvas=new Rect(outer.x+(outer.width-canvasWidth)/2,outer.y+12,canvasWidth,height);
        EditorGUI.DrawRect(outer,new Color(.055f,.09f,.11f));
        if(map.backgroundSprite)GUI.DrawTexture(canvas,map.backgroundSprite.texture,ScaleMode.StretchToFill);
        DrawCanvas(canvas,bounds);
        selected=Mathf.Clamp(selected,-1,map.route.Count-1);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Точек: "+map.route.Count,GUILayout.Width(85));
        if(selected>=0)
        {
            EditorGUI.BeginChangeCheck();Vector2 value=EditorGUILayout.Vector2Field("Точка "+(selected+1),map.route[selected]);
            if(EditorGUI.EndChangeCheck())RouteEditOperations.Move(map,selected,value);
            if(GUILayout.Button("Вставить после",GUILayout.Width(120)))
            {
                Vector2 p=selected+1<map.route.Count?(map.route[selected]+map.route[selected+1])*.5f:map.route[selected]+Vector2.right*.5f;
                Undo.RecordObject(map,"Вставить точку после выбранной");map.route.Insert(selected+1,p);selected++;RouteEditOperations.Changed(map);
            }
            using(new EditorGUI.DisabledScope(map.route.Count<=2))
                if(GUILayout.Button("Удалить",GUILayout.Width(75)))RouteEditOperations.Remove(map,selected);
        }
        else GUILayout.Label("Выбери точку на карте.",EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
        GUILayout.Label("Сохранение: Ctrl+S в Unity или кнопка выше. Ctrl+Z отменяет правку. Старые объекты Waypoint не нужны.",EditorStyles.wordWrappedMiniLabel);
    }
    void DrawCanvas(Rect canvas,Rect bounds)
    {
        Vector3[] points=new Vector3[map.route.Count];
        for(int i=0;i<points.Length;i++)points[i]=RouteEditOperations.ToCanvas(map.route[i],bounds,canvas);
        for(int i=1;i<points.Length;i++)
        {
            Vector2 a=points[i-1],b=points[i];
            var matrix=GUI.matrix;var color=GUI.color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            GUI.color=new Color(.2f,1,.9f);
            GUI.DrawTexture(new Rect(a.x,a.y-1.5f,Vector2.Distance(a,b),3),Texture2D.whiteTexture);
            GUI.matrix=matrix;GUI.color=color;
        }
        for(int i=0;i<points.Length;i++)
        {
            var p=(Vector2)points[i];Color color=i==0?new Color(.25f,1,.3f):i==points.Length-1?new Color(1,.3f,.3f):Color.cyan;
            EditorGUI.DrawRect(new Rect(p.x-7,p.y-7,14,14),i==selected?Color.white:Color.black);
            EditorGUI.DrawRect(new Rect(p.x-5,p.y-5,10,10),color);
            GUI.Label(new Rect(p.x+9,p.y-15,80,24),(i+1)+(i==0?" ВХОД":i==points.Length-1?" ВЫХОД":""),EditorStyles.whiteBoldLabel);
        }
        Event e=Event.current;int control=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.MouseDown && !canvas.Contains(e.mousePosition))canvasFocused=false;
        if(e.type==EventType.MouseDown && e.button==0 && new Rect(canvas.x-16,canvas.y-12,canvas.width+32,canvas.height+24).Contains(e.mousePosition))
        {
            canvasFocused=true;GUIUtility.keyboardControl=0;
            int nearest=NearestPoint(e.mousePosition,p=>RouteEditOperations.ToCanvas(p,bounds,canvas),14);
            int action=e.shift?(e.control||e.command?2:1):mode;
            if(action==1)selected=RouteEditOperations.Insert(map,RouteEditOperations.ToWorld(e.mousePosition,bounds,canvas));
            else if(action==2){if(nearest>=0)RouteEditOperations.Remove(map,nearest);}
            else if(nearest>=0)
            {
                selected=nearest;dragging=true;GUIUtility.hotControl=control;
                Undo.IncrementCurrentGroup();undoGroup=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Перетащить точку маршрута");
            }
            e.Use();Repaint();
        }
        else if(dragging && e.type==EventType.MouseDrag)
        {
            RouteEditOperations.Move(map,selected,RouteEditOperations.ToWorld(e.mousePosition,bounds,canvas));e.Use();Repaint();
        }
        else if(dragging && (e.type==EventType.MouseUp || e.type==EventType.Ignore))
        {
            Undo.CollapseUndoOperations(undoGroup);dragging=false;GUIUtility.hotControl=0;
            if(e.type!=EventType.Ignore)e.Use();
        }
        else if(canvasFocused && selected>=0 && e.type==EventType.KeyDown && (e.keyCode==KeyCode.Delete || e.keyCode==KeyCode.Backspace))
        {RouteEditOperations.Remove(map,selected);e.Use();Repaint();}
    }
    int NearestPoint(Vector2 pixel,Func<Vector2,Vector2> project,float threshold)
    {
        int result=-1;float best=threshold*threshold;
        for(int i=0;i<map.route.Count;i++)
        {
            float d=(project(map.route[i])-pixel).sqrMagnitude;
            if(d<best){best=d;result=i;}
        }
        return result;
    }
    void DrawScene(SceneView view)
    {
        if(!map || !sceneHandles || EditorApplication.isPlayingOrWillChangePlaymode)return;
        Handles.color=Color.cyan;
        for(int i=0;i<map.route.Count;i++)
        {
            Vector3 p=map.route[i];
            if(i>0)Handles.DrawAAPolyLine(3,(Vector3)map.route[i-1],p);
            Handles.color=i==0?Color.green:i==map.route.Count-1?Color.red:Color.cyan;
            float size=HandleUtility.GetHandleSize(p)*.065f;
            EditorGUI.BeginChangeCheck();
            Vector3 next=Handles.FreeMoveHandle(p,size,Vector3.zero,Handles.SphereHandleCap);
            if(EditorGUI.EndChangeCheck())RouteEditOperations.Move(map,i,new Vector2(next.x,next.y));
            Handles.Label(p+Vector3.up*.18f,(i+1).ToString());
        }
        Event e=Event.current;
        if(e.shift && !e.alt)
        {
            if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            if(e.type==EventType.MouseDown && e.button==0)
            {
                if(e.control||e.command)
                {int near=NearestPoint(e.mousePosition,p=>HandleUtility.WorldToGUIPoint(p),20);if(near>=0)RouteEditOperations.Remove(map,near);}
                else
                {
                    var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
                    if(new Plane(Vector3.forward,Vector3.zero).Raycast(ray,out float distance))selected=RouteEditOperations.Insert(map,ray.GetPoint(distance));
                }
                e.Use();Repaint();
            }
        }
    }
}

[CustomEditor(typeof(PixelMap))]
public class PixelMapRouteInspector : Editor
{
    public override void OnInspectorGUI()
    {
        if(GUILayout.Button("Открыть удобный редактор маршрута",GUILayout.Height(32)))RouteEditorWindow.OpenFor((PixelMap)target);
        DrawDefaultInspector();
    }
}
[CustomEditor(typeof(RoutePath))]
public class RoutePathInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var path=(RoutePath)target;
        if(path.mapSource)
        {
            EditorGUILayout.HelpBox("Движение использует маршрут карты. Открой редактор, чтобы перетаскивать рабочие точки.",MessageType.Info);
            if(GUILayout.Button("Редактировать маршрут",GUILayout.Height(30)))RouteEditorWindow.OpenFor(path.mapSource);
            using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Карта",path.mapSource,typeof(PixelMap),true);
        }
        else DrawDefaultInspector();
    }
}

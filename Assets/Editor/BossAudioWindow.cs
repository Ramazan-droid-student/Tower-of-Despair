using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class BossAudioWindow : EditorWindow
{
    [MenuItem("Tower of Desire/Звук боссов")]
    static void Open() { GetWindow<BossAudioWindow>("Звук боссов"); }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Выбери готовую запись реплики или темы. Звук применяется после импорта; для EXE затем собери игру заново.",MessageType.Info);
        foreach(string id in new[]{"Madara","Doflamingo","Aizen"})
        {
            EditorGUILayout.Space();EditorGUILayout.LabelField(id,EditorStyles.boldLabel);
            DrawSlot(id,"Voice","Японская реплика");DrawSlot(id,"Theme","Музыкальная тема");
        }
    }
    void DrawSlot(string id,string slot,string label)
    {
        string folder="Assets/Resources/BossAudio/"+id;
        var clip=Resources.Load<AudioClip>("BossAudio/"+id+"/"+slot);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(145));
        EditorGUILayout.ObjectField(clip,typeof(AudioClip),false);
        if(GUILayout.Button("Выбрать…",GUILayout.Width(85)))
        {
            string source=EditorUtility.OpenFilePanelWithFilters(label,"",new[]{"Аудио","wav,mp3,ogg"});
            if(!string.IsNullOrEmpty(source))
            {
                Directory.CreateDirectory(folder);
                string target=folder+"/"+slot+Path.GetExtension(source).ToLowerInvariant();
                foreach(string old in Directory.GetFiles(folder,slot+".*"))
                    if(!old.EndsWith(".meta") && old.Replace('\\','/')!=target)AssetDatabase.DeleteAsset(old.Replace('\\','/'));
                if(Path.GetFullPath(source)!=Path.GetFullPath(target))File.Copy(source,target,true);
                AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceUpdate);
                Repaint();
            }
        }
        EditorGUILayout.EndHorizontal();
        if(!clip)EditorGUILayout.LabelField("Запись пока не добавлена",EditorStyles.miniLabel);
    }
}

using UnityEngine;
using UnityEditor;
public static class MoonBuild
{
    public static void Build(){
        const string path="Assets/Resources/UI/MoonIcon.png";
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!icon)throw new System.Exception("Missing app icon");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
        AssetDatabase.SaveAssets();
        Debug.Log("MOON_ICON_SET");
        MobPrototypeBuild.Build();
    }
}

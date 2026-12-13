#if UNITY_ANDROID
using UnityEditor.Android;
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Xml.Linq;

public sealed class AndroidTestAds : IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>1000;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string src=Path.Combine(path,"src/main"),java=Path.Combine(src,"java/com/towerofdesire/ads");
        Directory.CreateDirectory(java);
        File.Copy(Path.Combine(Application.dataPath,"Editor/RewardBridge.java.txt"),Path.Combine(java,"RewardBridge.java"),true);
        var gradle=Path.Combine(path,"build.gradle");
        if(!File.ReadAllText(gradle).Contains("play-services-ads:"))
            File.AppendAllText(gradle,"\ndependencies { implementation 'com.google.android.gms:play-services-ads:25.5.0' }\n");
        var props=Path.GetFullPath(Path.Combine(path,"../gradle.properties"));
        if(!File.Exists(props) || !File.ReadAllText(props).Contains("android.useAndroidX=true"))
            File.AppendAllText(props,"\nandroid.useAndroidX=true\n");
        var manifest=Path.Combine(src,"AndroidManifest.xml");
        XNamespace ns="http://schemas.android.com/apk/res/android";
        var xml=XDocument.Load(manifest);
        var app=xml.Root.Element("application");
        const string name="com.google.android.gms.ads.APPLICATION_ID";
        foreach(var item in app.Elements("meta-data"))
            if((string)item.Attribute(ns+"name")==name)item.SetAttributeValue(ns+"value","ca-app-pub-3940256099942544~3347511713");
        if(!System.Linq.Enumerable.Any(app.Elements("meta-data"),item=>(string)item.Attribute(ns+"name")==name))
            app.Add(new XElement("meta-data",new XAttribute(ns+"name",name),new XAttribute(ns+"value","ca-app-pub-3940256099942544~3347511713")));
        xml.Save(manifest);
    }
    public static void BuildTest(){
        var scenes=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(EditorBuildSettings.scenes,x=>x.enabled),x=>x.path));
        EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(scenes,"../TowerOfDesire-test.apk",BuildTarget.Android,BuildOptions.None);
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("APK failed");
        Debug.Log("ANDROID_ADS_APK_PASS");
    }
}
#endif

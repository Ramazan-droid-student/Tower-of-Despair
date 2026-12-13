using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Enforce the same pixel import settings in the open editor and in player builds.
[InitializeOnLoad]
public sealed class MobTextureImporter : AssetPostprocessor
{
    const string Folder="Assets/Resources/Mobs/";
    static readonly string[] PixelFolders={Folder,"Assets/Resources/Abilities/","Assets/Resources/UI/"};
    static MobTextureImporter()
    {
        EditorApplication.delayCall+=RepairExisting;
        EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=RepairExisting;};
    }
    void OnPreprocessTexture()
    {
        if(PixelFolders.Any(folder=>assetPath.StartsWith(folder)) && assetPath.EndsWith(".png"))Configure((TextureImporter)assetImporter);
    }
    public static void Configure(TextureImporter importer)
    {
        importer.textureType=TextureImporterType.Default;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        if(importer.assetPath.StartsWith("Assets/Resources/UI/BossDialogueBackgrounds/") || importer.assetPath.StartsWith("Assets/Resources/UI/BossHealthFrames/"))importer.maxTextureSize=4096;
        importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;
    }
    static void RepairExisting()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        int count=0;
        foreach(string path in PixelFolders.Where(Directory.Exists).SelectMany(folder=>Directory.GetFiles(folder,"*.png",SearchOption.AllDirectories)))
        {
            var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
            if(!importer)continue;
            if(importer.textureType==TextureImporterType.Default && importer.npotScale==TextureImporterNPOTScale.None && importer.filterMode==FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed && importer.alphaIsTransparency && importer.wrapMode==TextureWrapMode.Clamp)continue;
            Configure(importer);importer.SaveAndReimport();count++;
        }
        if(count>0)Debug.Log("PIXEL_IMPORT_REPAIRED: "+count+" mob, ability and portrait textures retain their original pixel dimensions");
    }
}

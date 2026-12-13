using UnityEditor;
using UnityEngine;

internal sealed class UnitSheetImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Units/") &&
            !assetPath.StartsWith("Assets/Resources/LeafVillageFx/") &&
            !assetPath.StartsWith("Assets/Resources/LeafVillageArms/") &&
            !assetPath.StartsWith("Assets/Resources/SoulSocietyFx/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
    }
}

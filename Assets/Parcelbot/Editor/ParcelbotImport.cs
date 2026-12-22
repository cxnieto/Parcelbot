using UnityEditor;
using UnityEngine;

public class ParcelbotImport : AssetPostprocessor
{
    const string Root = "Assets/Parcelbot/Resources/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "Models/")) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = importer.importCameras = importer.importLights = false;
        importer.animationType = ModelImporterAnimationType.None;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (TextureImporter)assetImporter;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        if (!assetPath.StartsWith(Root + "UI/")) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        importer.spriteBorder = file switch
        {
            "label" or "kraft" or "dark" or "button" or "button_on" or "button_off" => Vector4.one * 6f,
            "tape_red" or "tape_teal" => Vector4.one * 4f,
            _ => Vector4.zero,
        };
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}

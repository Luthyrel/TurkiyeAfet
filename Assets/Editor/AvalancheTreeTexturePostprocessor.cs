using UnityEditor;

internal sealed class AvalancheTreeTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        const string textureFolder = "Assets/Resources/Agac/Textures/";
        if (!assetPath.StartsWith(textureFolder))
            return;

        if (assetPath.Contains("_normal"))
        {
            ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
            return;
        }

        if (assetPath.EndsWith("snowy_spruce_needles_color_1024.png"))
        {
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
        }
    }
}

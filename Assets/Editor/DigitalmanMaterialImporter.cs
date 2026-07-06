using System.IO;
using UnityEditor;
using UnityEngine;

public static class DigitalmanMaterialImporter
{
    private const string MaterialFolder = "Assets/Avatar/Materials";
    private static readonly string[] GeneratedMaterialPaths =
    {
        "Assets/Avatar/Materials/Shirt_Fabric020_Mobile.mat",
        "Assets/Avatar/Materials/Pants_DenimFabric05_Mobile.mat",
        "Assets/Avatar/Materials/Shoes_Leather035D_Mobile.mat"
    };

    static DigitalmanMaterialImporter()
    {
        EditorApplication.delayCall += CreateMaterialsOnceAfterImport;
    }

    [MenuItem("Digitalman/Avatar Materials/Create Downloaded Avatar Materials")]
    public static void CreateDownloadedAvatarMaterials()
    {
        EnsureFolder(MaterialFolder);

        ConfigureTextureImports();

        CreateMaterial(
            "Shirt_Fabric020_Mobile",
            "Assets/Avatar/Textures/Shirt_Fabric020/Fabric020_1K-PNG_Color.png",
            "Assets/Avatar/Textures/Shirt_Fabric020/Fabric020_1K-PNG_NormalGL.png",
            null,
            new Color(0.82f, 0.88f, 1f, 1f),
            0.28f);

        CreateMaterial(
            "Pants_DenimFabric05_Mobile",
            "Assets/Avatar/Textures/Pants_DenimFabric05/denim_fabric_05_diff_1k.jpg",
            "Assets/Avatar/Textures/Pants_DenimFabric05/denim_fabric_05_nor_gl_1k.exr",
            null,
            new Color(0.55f, 0.58f, 0.62f, 1f),
            0.22f);

        CreateMaterial(
            "Shoes_Leather035D_Mobile",
            "Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_Color.png",
            "Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_NormalGL.png",
            "Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_AmbientOcclusion.png",
            new Color(0.9f, 0.86f, 0.78f, 1f),
            0.38f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("DigitalmanMaterialImporter: Created downloaded avatar materials.");
    }

    private static void CreateMaterialsOnceAfterImport()
    {
        foreach (string path in GeneratedMaterialPaths)
        {
            if (!File.Exists(path))
            {
                CreateDownloadedAvatarMaterials();
                return;
            }
        }
    }

    private static void ConfigureTextureImports()
    {
        ConfigureTexture("Assets/Avatar/Textures/Shirt_Fabric020/Fabric020_1K-PNG_Color.png", false, true);
        ConfigureTexture("Assets/Avatar/Textures/Shirt_Fabric020/Fabric020_1K-PNG_NormalGL.png", true, false);
        ConfigureTexture("Assets/Avatar/Textures/Shirt_Fabric020/Fabric020_1K-PNG_Roughness.png", false, false);

        ConfigureTexture("Assets/Avatar/Textures/Pants_DenimFabric05/denim_fabric_05_diff_1k.jpg", false, true);
        ConfigureTexture("Assets/Avatar/Textures/Pants_DenimFabric05/denim_fabric_05_nor_gl_1k.exr", true, false);
        ConfigureTexture("Assets/Avatar/Textures/Pants_DenimFabric05/denim_fabric_05_rough_1k.exr", false, false);

        ConfigureTexture("Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_Color.png", false, true);
        ConfigureTexture("Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_NormalGL.png", true, false);
        ConfigureTexture("Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_Roughness.png", false, false);
        ConfigureTexture("Assets/Avatar/Textures/Shoes_Leather035D/Leather035D_1K-PNG_AmbientOcclusion.png", false, false);
    }

    private static void ConfigureTexture(string path, bool isNormalMap, bool useSrgb)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"DigitalmanMaterialImporter: Texture not found or not imported yet: {path}");
            return;
        }

        importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = useSrgb;
        importer.mipmapEnabled = true;
        importer.isReadable = false;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Compressed;

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    private static void CreateMaterial(
        string materialName,
        string colorPath,
        string normalPath,
        string occlusionPath,
        Color fallbackColor,
        float smoothness)
    {
        string materialPath = $"{MaterialFolder}/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(FindLitShader());
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else
        {
            material.shader = FindLitShader();
        }

        Texture2D colorMap = AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);
        Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        Texture2D occlusionMap = string.IsNullOrEmpty(occlusionPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<Texture2D>(occlusionPath);

        SetTextureIfExists(material, "_MainTex", colorMap);
        SetTextureIfExists(material, "_BaseMap", colorMap);
        SetColorIfExists(material, "_Color", fallbackColor);
        SetColorIfExists(material, "_BaseColor", fallbackColor);

        SetTextureIfExists(material, "_BumpMap", normalMap);
        if (normalMap != null)
        {
            material.EnableKeyword("_NORMALMAP");
        }

        SetTextureIfExists(material, "_OcclusionMap", occlusionMap);
        if (occlusionMap != null)
        {
            material.EnableKeyword("_OCCLUSIONMAP");
        }

        SetFloatIfExists(material, "_Metallic", 0f);
        SetFloatIfExists(material, "_Smoothness", smoothness);
        SetFloatIfExists(material, "_Glossiness", smoothness);

        EditorUtility.SetDirty(material);
    }

    private static Shader FindLitShader()
    {
        return Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Standard")
            ?? Shader.Find("Diffuse");
    }

    private static void SetTextureIfExists(Material material, string propertyName, Texture texture)
    {
        if (texture != null && material.HasProperty(propertyName))
        {
            material.SetTexture(propertyName, texture);
        }
    }

    private static void SetColorIfExists(Material material, string propertyName, Color color)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetColor(propertyName, color);
        }
    }

    private static void SetFloatIfExists(Material material, string propertyName, float value)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetFloat(propertyName, value);
        }
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string folderName = Path.GetFileName(folderPath);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }
}

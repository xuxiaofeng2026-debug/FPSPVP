using UnityEditor;
using UnityEngine;

namespace BR.EditorTools
{
    /// <summary>模型与贴图导入设置：开启读/写（供运行时静态合批）、限制贴图尺寸以控制包体</summary>
    public class BRModelPostprocessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/")) return;
            ModelImporter mi = (ModelImporter)assetImporter;
            mi.isReadable = true;                 // StaticBatchingUtility.Combine 需要
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.animationType = ModelImporterAnimationType.None;
            mi.optimizeGameObjects = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/")) return;
            TextureImporter ti = (TextureImporter)assetImporter;
            bool atlas = assetPath.Contains("colormap");
            ti.maxTextureSize = 512;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = atlas ? FilterMode.Point : FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
        }
    }
}

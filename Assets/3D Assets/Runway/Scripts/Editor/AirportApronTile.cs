using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Tools > Cloud Watch > Airport > 6 Fix Apron Grid Lines. The apron (and the holding area) read one cell of a 3x3
    /// texture atlas, and their UVs run right up to the cell's edge. From far away the smaller mip levels mix in the
    /// neighbouring cells (red stripes, grass, light concrete), which shows as a red and white grid across the apron.
    /// This cuts that cell out into its own tile textures, so nothing can bleed in, and gives those two meshes a copy
    /// of the ground material that reads them. Same resolution, same look up close. 7 puts the original material back.
    /// </summary>
    public static class AirportApronTile
    {
        const string AlbedoSource = "Assets/Runway/Textures/tailable_2_AlbedoTransparency.png";
        const string NormalSource = "Assets/Runway/Textures/tailable_2_Normal.png";
        const string TileFolder = "Assets/Runway/Textures/Apron";
        const string OriginalMaterial = "Assets/Runway/Scenery/CW_Ground_atlas 3.mat";
        const string TileMaterial = "Assets/Runway/Scenery/CW_Ground_atlas 3 Apron.mat";
        static readonly string[] Meshes = { "Bay Area", "Holding Position Area" };

        // The apron cell is the left column, middle row of the 3x3 atlas (2048 px as imported, 682.7 px per cell).
        // The tile is cut from inside that cell, a multiple of 4 wide (compression blocks), in 2048-px units.
        const int AtlasSize = 2048, TileSize = 680, TileX = 1, TileY = 684;

        [MenuItem("Tools/Cloud Watch/Airport/6 Fix Apron Grid Lines", false, 55)]
        public static void FixMenu() => Debug.Log("[Airport] " + Fix());

        [MenuItem("Tools/Cloud Watch/Airport/7 Undo Apron Grid Fix", false, 56)]
        public static void UndoMenu() => Debug.Log("[Airport] " + Restore());

        public static string Fix()
        {
            var root = GameObject.Find("Optimized Airport");
            if (root == null) return "no 'Optimized Airport' in the open scene";
            var original = AssetDatabase.LoadAssetAtPath<Material>(OriginalMaterial);
            if (original == null) return "material not found: " + OriginalMaterial;

            Directory.CreateDirectory(TileFolder);
            string albedo = Crop(AlbedoSource, TileFolder + "/Apron_Tile_Albedo.png", false);
            string normal = Crop(NormalSource, TileFolder + "/Apron_Tile_Normal.png", true);
            if (albedo == null || normal == null) return "could not cut the tiles out of the atlas";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(TileMaterial);
            if (mat == null) { mat = new Material(original); AssetDatabase.CreateAsset(mat, TileMaterial); }
            mat.CopyPropertiesFromMaterial(original);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            // atlas UV -> tile UV: (uv * 2048 - tile corner) / tile size
            float s = (float)AtlasSize / TileSize;
            foreach (var p in new[] { "_BaseMap", "_BumpMap" })
            {
                mat.SetTextureScale(p, new Vector2(s, s));
                mat.SetTextureOffset(p, new Vector2(-(float)TileX / TileSize, -(float)TileY / TileSize));
            }
            EditorUtility.SetDirty(mat);

            int n = Swap(root, original, mat);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"apron tile textures made; {n} meshes now use '{mat.name}'";
        }

        public static string Restore()
        {
            var root = GameObject.Find("Optimized Airport");
            var original = AssetDatabase.LoadAssetAtPath<Material>(OriginalMaterial);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TileMaterial);
            if (root == null || original == null || mat == null) return "nothing to undo";
            int n = Swap(root, mat, original);
            EditorSceneManager.MarkSceneDirty(root.scene);
            return n + " meshes back on the original material";
        }

        static int Swap(GameObject root, Material from, Material to)
        {
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (System.Array.IndexOf(Meshes, r.name) < 0) continue;
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == from) { mats[i] = to; hit = true; }
                if (!hit) continue;
                Undo.RecordObject(r, "Apron tile material");
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                n++;
            }
            return n;
        }

        /// <summary>Copies the apron cell out of the atlas, pixel for pixel, and imports it with the airport's texture settings.</summary>
        static string Crop(string sourcePath, string destPath, bool normalMap)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!src.LoadImage(File.ReadAllBytes(sourcePath), false) || src.width != src.height || src.width % AtlasSize != 0)
            {
                Object.DestroyImmediate(src);
                return null;
            }
            // The file may be larger than the 2048 px it is imported at (4096 here): average each k x k block, which is
            // what the importer does, so the tile has the resolution the game already had.
            int k = src.width / AtlasSize, w = src.width;
            var pixels = src.GetPixels32();  // rows start at the bottom
            var tile = new Color32[TileSize * TileSize];
            for (int y = 0; y < TileSize; y++)
                for (int x = 0; x < TileSize; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int dy = 0; dy < k; dy++)
                        for (int dx = 0; dx < k; dx++)
                        {
                            var c = pixels[((TileY + y) * k + dy) * w + (TileX + x) * k + dx];
                            r += c.r; g += c.g; b += c.b; a += c.a;
                        }
                    int n = k * k;
                    tile[y * TileSize + x] = new Color32((byte)((r + n / 2) / n), (byte)((g + n / 2) / n), (byte)((b + n / 2) / n), (byte)((a + n / 2) / n));
                }
            Object.DestroyImmediate(src);

            var t = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false, true);
            t.SetPixels32(tile);
            File.WriteAllBytes(destPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(destPath, ImportAssetOptions.ForceUpdate);

            var ti = (TextureImporter)AssetImporter.GetAtPath(destPath);
            ti.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normalMap;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.isReadable = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 1024;

            var web = ti.GetDefaultPlatformTextureSettings();
            web.name = "WebGL"; web.overridden = true; web.maxTextureSize = 1024;
            web.format = normalMap ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched;
            web.compressionQuality = 100;
            ti.SetPlatformTextureSettings(web);

            var android = ti.GetDefaultPlatformTextureSettings();
            android.name = "Android"; android.overridden = true; android.maxTextureSize = 1024;
            android.format = normalMap ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);

            ti.SaveAndReimport();
            return destPath;
        }
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The game restyles the level select map with code when the scene starts (LevelMapArt +
// DoomspireTypography), so the Scene view showed the old art. This tool runs that styling once
// in the editor and saves the result into LevelSelect.unity, so Scene view = Game view.
// Generated pictures go to Assets/UI/LevelSelect/Generated, fonts to Resources/Doomspire/Fonts.
// Run from: Tools > Doomspire > Bake Level Select Look.
public static class LevelSelectArtBaker
{
    const string ScenePath = "Assets/Scenes/LevelSelect.unity";
    const string ArtFolder = "Assets/UI/LevelSelect/Generated";
    const string FontFolder = "Assets/Resources/Doomspire/Fonts";

    static string[] fontFiles = { "Barlow-SemiBold", "BarlowCondensed-Black", "LilitaOne-Regular", "Barlow-Black" };

    [MenuItem("Tools/Doomspire/Bake Level Select Look")]
    static void Bake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[LevelSelectArtBaker] Exit Play Mode first.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        LevelSelectManager map = Object.FindFirstObjectByType<LevelSelectManager>();
        if (map == null)
        {
            Debug.LogError("[LevelSelectArtBaker] No LevelSelectManager in " + ScenePath);
            return;
        }
        if (map.artBaked)
        {
            Debug.Log("[LevelSelectArtBaker] Already baked. Rebuild the scene first to bake again.");
            return;
        }

        MakeFolder(ArtFolder);
        MakeFolder(FontFolder);
        SaveFontAssets();

        // Same styling the game does at runtime.
        LevelMapArt.Apply(map);
        DoomspireTypography.ApplyFontsToScene(scene);

        // Show every tower open (the game picks open / locked from the save when it runs).
        foreach (LevelNode node in map.levels)
        {
            if (node != null && node.towerImage != null && node.openSprite != null)
                node.towerImage.sprite = node.openSprite;
        }

        SaveGeneratedPictures(scene);

        map.artBaked = true;
        EditorUtility.SetDirty(map);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[LevelSelectArtBaker] Level select look baked into " + ScenePath);
    }

    // Font assets (.asset) for the game's .ttf fonts, so labels in the scene can keep them.
    static void SaveFontAssets()
    {
        foreach (string file in fontFiles)
        {
            string path = FontFolder + "/" + file + " SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) continue;

            Font source = Resources.Load<Font>("Doomspire/" + file);
            if (source == null) continue;

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source);
            if (font == null) continue;
            font.name = file + " SDF";
            // Characters missing from this font are taken from TextMeshPro's default font.
            if (TMP_Settings.defaultFontAsset != null)
            {
                if (font.fallbackFontAssetTable == null)
                    font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                font.fallbackFontAssetTable.Add(TMP_Settings.defaultFontAsset);
            }

            AssetDatabase.CreateAsset(font, path);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (Texture2D atlas in font.atlasTextures)
            {
                atlas.name = font.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, font);
            }
            EditorUtility.SetDirty(font);
        }
        AssetDatabase.SaveAssets();
    }

    // Sprites and textures made by code only live in memory; save each one as an asset file.
    static void SaveGeneratedPictures(Scene scene)
    {
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != null && SaveSprite(image.sprite, image.name)) count++;
            }
            foreach (RawImage raw in root.GetComponentsInChildren<RawImage>(true))
            {
                Texture2D texture = raw.texture as Texture2D;
                if (texture != null && SaveTexture(texture, raw.name)) count++;
            }
            foreach (LevelNode node in root.GetComponentsInChildren<LevelNode>(true))
            {
                if (node.openSprite != null && SaveSprite(node.openSprite, "TowerOpen")) count++;
                if (node.lockedSprite != null && SaveSprite(node.lockedSprite, "TowerLocked")) count++;
            }
        }
        Debug.Log("[LevelSelectArtBaker] Saved " + count + " generated pictures to " + ArtFolder);
    }

    // Returns true when the sprite was new (not saved yet).
    static bool SaveSprite(Sprite sprite, string fallbackName)
    {
        if (AssetDatabase.Contains(sprite)) return false;
        SaveTexture(sprite.texture, fallbackName + "_Texture");
        AssetDatabase.CreateAsset(sprite, FreePath(fallbackName));
        return true;
    }

    static bool SaveTexture(Texture2D texture, string fallbackName)
    {
        if (AssetDatabase.Contains(texture)) return false;
        AssetDatabase.CreateAsset(texture, FreePath(fallbackName));
        return true;
    }

    static string FreePath(string name)
    {
        string clean = name.Replace("/", "_").Replace(" ", "");
        return AssetDatabase.GenerateUniqueAssetPath(ArtFolder + "/" + clean + ".asset");
    }

    static void MakeFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        MakeFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}

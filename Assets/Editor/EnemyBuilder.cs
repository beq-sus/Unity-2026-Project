using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds the Doomspire forest enemies from the sprites in Assets/Sprites/Enemies:
//   slot 0  Enemy_MushroomSprout  - basic grunt (+ SporeCloud effect prefab)
//   slot 1  Enemy_ThornWolf       - fast runner, spawned in packs
//   slot 2  Enemy_MossbackGolem   - tank, disguised as a rock
//   boss    Enemy_RotrootAncient  - boss after the last wave (with its weak spot)
// and puts them into the Game scene's EnemySpawner.
// Runs once by itself after the scripts compile (when a prefab is missing).
// Run it again any time (e.g. after changing stats below): Tools > Doomspire > Build Enemies.
[InitializeOnLoad]
public static class EnemyBuilder
{
    const string SpriteDir = "Assets/Sprites/Enemies";
    const string EnemyDir = "Assets/Prefabs/Enemies";
    const string SporePrefabPath = "Assets/Prefabs/Effects/SporeCloud.prefab";
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string BossPrefabPath = "Assets/Prefabs/Enemies/Enemy_RotrootAncient.prefab";
    const float PixelsPerUnit = 256f;
    const float BossPixelsPerUnit = 512f; // boss frames are 512 px, so they are 1 unit too

    static string[] prefabPaths =
    {
        "Assets/Prefabs/Enemies/Enemy_MushroomSprout.prefab",
        "Assets/Prefabs/Enemies/Enemy_ThornWolf.prefab",
        "Assets/Prefabs/Enemies/Enemy_MossbackGolem.prefab",
    };

    // Runs when the editor loads the scripts. Waits until the editor is ready, then checks the prefabs.
    static EnemyBuilder()
    {
        EditorApplication.delayCall += BuildIfMissing;
    }

    static void BuildIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        bool missing = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath) == null;
        foreach (string path in prefabPaths)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                missing = true;
            }
        }

        if (missing)
        {
            Build();
        }
    }

    [MenuItem("Tools/Doomspire/Build Enemies")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[EnemyBuilder] Exit Play Mode first.");
            return;
        }

        EnsureFolder("Assets/Prefabs/Effects");
        EnsureFolder(EnemyDir);

        GameObject[] prefabs = new GameObject[3];
        prefabs[0] = BuildMushroomSprout();
        prefabs[1] = BuildThornWolf();
        prefabs[2] = BuildMossbackGolem();

        foreach (GameObject prefab in prefabs)
        {
            if (prefab == null)
            {
                Debug.LogError("[EnemyBuilder] Sprites missing in " + SpriteDir + "; nothing assigned.");
                return;
            }
        }

        GameObject boss = BuildRotrootAncient();
        if (boss == null)
        {
            Debug.LogError("[EnemyBuilder] Rotroot Ancient sprites missing in " + SpriteDir + ".");
        }

        AssignToGameScene(prefabs, boss);
        Debug.Log("[EnemyBuilder] Built Mushroom Sprout, Thorn Wolf, Mossback Golem and Rotroot Ancient.");
    }

    // ---------------------------------------------------------------- enemies

    static GameObject BuildMushroomSprout()
    {
        Sprite[] frames = { LoadSprite("MushroomSprout_0"), LoadSprite("MushroomSprout_1") };
        Sprite puff = LoadSprite("SporePuff");
        if (frames[0] == null || frames[1] == null || puff == null)
        {
            return null;
        }

        GameObject root = NewEnemy("Enemy_MushroomSprout",
            speed: 1.5f, damage: 5f, attackInterval: 1f,
            hp: 20, reward: 10, colliderRadius: 0.36f, attackSpread: 0.25f);

        AddVisual(root, frames, scale: 0.85f, fps: 5f, bob: 0.05f, tilt: 8f, flip: false);

        MushroomSprout sprout = root.AddComponent<MushroomSprout>();
        sprout.sporeCloudPrefab = BuildSporeCloud(puff);
        sprout.sporesFromWave = 2;

        return Save(root, prefabPaths[0]);
    }

    static GameObject BuildThornWolf()
    {
        Sprite[] frames = { LoadSprite("ThornWolf_0"), LoadSprite("ThornWolf_1") };
        if (frames[0] == null || frames[1] == null)
        {
            return null;
        }

        // Very fast, one click to kill, nibbles the tower.
        GameObject root = NewEnemy("Enemy_ThornWolf",
            speed: 3.2f, damage: 3f, attackInterval: 0.8f,
            hp: 10, reward: 6, colliderRadius: 0.42f, attackSpread: 0.45f);

        AddVisual(root, frames, scale: 1.2f, fps: 10f, bob: 0.06f, tilt: 4f, flip: true);

        ThornWolf wolf = root.AddComponent<ThornWolf>();
        wolf.speedBonusPerDeath = 0.3f;
        wolf.maxSpeedMultiplier = 2.2f;

        return Save(root, prefabPaths[1]);
    }

    static GameObject BuildMossbackGolem()
    {
        Sprite[] frames = { LoadSprite("MossbackGolem_0"), LoadSprite("MossbackGolem_1") };
        Sprite[] bare = { LoadSprite("MossbackGolem_Bare_0"), LoadSprite("MossbackGolem_Bare_1") };
        Sprite rock = LoadSprite("MossbackGolem_Rock");
        Sprite moss = LoadSprite("MossChunk");
        if (frames[0] == null || frames[1] == null || bare[0] == null || bare[1] == null || rock == null || moss == null)
        {
            return null;
        }

        // Very slow, lots of HP (12 clicks with moss), hits hard.
        GameObject root = NewEnemy("Enemy_MossbackGolem",
            speed: 0.5f, damage: 20f, attackInterval: 1.5f,
            hp: 120, reward: 60, colliderRadius: 0.72f, attackSpread: 0.15f);
        root.GetComponent<EnemyMovement>().sideOffset = 0.45f;
        // Already a tank: gets only 60% of the per-wave HP / damage / reward growth.
        root.GetComponent<EnemyHealth>().waveScaling = 0.6f;
        root.GetComponent<CircleCollider2D>().offset = new Vector2(0f, 0.05f);

        AddVisual(root, frames, scale: 1.8f, fps: 3f, bob: 0.03f, tilt: 3f, flip: true);

        MossbackGolem golem = root.AddComponent<MossbackGolem>();
        golem.startDisguised = true;
        golem.rockSprite = rock;
        golem.dormantTime = new Vector2(2f, 3.5f);
        golem.bareFrames = bare;
        golem.mossChunkSprite = moss;
        golem.mossLossHealthFraction = 0.5f;
        golem.bareSpeedMultiplier = 1.8f;
        golem.bareDamageTakenMultiplier = 1.5f;

        return Save(root, prefabPaths[2]);
    }

    static GameObject BuildRotrootAncient()
    {
        Sprite[] frames = { LoadSprite("RotrootAncient_0", BossPixelsPerUnit), LoadSprite("RotrootAncient_1", BossPixelsPerUnit) };
        Sprite[] rage = { LoadSprite("RotrootAncient_Rage_0", BossPixelsPerUnit), LoadSprite("RotrootAncient_Rage_1", BossPixelsPerUnit) };
        Sprite armour = LoadSprite("RotrootAncient_Armor", BossPixelsPerUnit);
        Sprite bark = LoadSprite("BarkChunk");
        Sprite knot = LoadSprite("RotrootWeakSpot");
        Sprite roots = LoadSprite("RootBurst");
        if (frames[0] == null || frames[1] == null || rage[0] == null || rage[1] == null ||
            armour == null || bark == null || knot == null || roots == null)
        {
            return null;
        }

        // Very slow, hits hard. HP is set per level by EnemySpawner (LevelConfig.bossHealth).
        GameObject root = NewEnemy("Enemy_RotrootAncient",
            speed: 0.35f, damage: 20f, attackInterval: 2f,
            hp: 1000, reward: 300, colliderRadius: 1.4f, attackSpread: 0.1f);
        root.GetComponent<EnemyMovement>().sideOffset = 1.4f;
        root.GetComponent<CircleCollider2D>().offset = new Vector2(0f, 1.25f);

        EnemyHealth health = root.GetComponent<EnemyHealth>();
        health.showHealthBar = false; // it has the big bar at the bottom of the screen
        health.waveScaling = 0f;

        EnemyVisual visual = AddVisual(root, frames, scale: 4f, fps: 2.5f, bob: 0.04f, tilt: 2f, flip: true);
        // Feet near the root's position (the sprite is centred).
        visual.visual.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        visual.squashAmount = 0.08f;

        RotrootBoss boss = root.AddComponent<RotrootBoss>();
        boss.rootBurstSprite = roots;
        boss.armourSprite = armour;
        boss.rageFrames = rage;
        boss.barkChunkSprite = bark;

        // Weak spot: glowing knot that hops around the body.
        GameObject spot = new GameObject("WeakSpot");
        spot.transform.SetParent(root.transform, false);
        SpriteRenderer spotRenderer = spot.AddComponent<SpriteRenderer>();
        spotRenderer.sprite = knot;
        spotRenderer.sortingOrder = 3;
        CircleCollider2D spotCollider = spot.AddComponent<CircleCollider2D>();
        spotCollider.radius = 0.45f;
        BossWeakSpot weakSpot = spot.AddComponent<BossWeakSpot>();
        weakSpot.target = health;

        return Save(root, BossPrefabPath);
    }

    static SporeCloud BuildSporeCloud(Sprite puff)
    {
        GameObject root = new GameObject("SporeCloud");
        SporeCloud cloud = root.AddComponent<SporeCloud>();
        cloud.radius = 1.3f;
        cloud.duration = 2.5f;
        cloud.attackMultiplier = 0.5f;
        cloud.towerDamage = 2f;
        cloud.damageInterval = 0.5f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = puff;
        renderer.sortingOrder = 2; // over enemies, so it reads as a cloud they stand in
        renderer.color = new Color(1f, 1f, 1f, 0.8f);
        cloud.visual = renderer;

        GameObject prefab = Save(root, SporePrefabPath);
        return prefab.GetComponent<SporeCloud>();
    }

    // ---------------------------------------------------------------- shared parts

    // An enemy object with movement, attack, health and a click collider.
    static GameObject NewEnemy(string name, float speed, float damage, float attackInterval,
        int hp, int reward, float colliderRadius, float attackSpread)
    {
        GameObject root = new GameObject(name);

        EnemyMovement move = root.AddComponent<EnemyMovement>();
        move.speed = speed;
        move.attackSpread = attackSpread;

        EnemyAttack attack = root.AddComponent<EnemyAttack>();
        attack.damage = damage;
        attack.attackInterval = attackInterval;

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        health.maxHealth = hp;
        health.clickDamage = 10;
        health.rewardCoins = reward;

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.radius = colliderRadius;

        return root;
    }

    // A "Visual" child with the sprite, plus the EnemyVisual animator on the root.
    static EnemyVisual AddVisual(GameObject root, Sprite[] frames, float scale,
        float fps, float bob, float tilt, bool flip)
    {
        GameObject child = new GameObject("Visual");
        child.transform.SetParent(root.transform, false);
        child.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        renderer.sortingOrder = 1; // same as the other enemies

        EnemyVisual visual = root.AddComponent<EnemyVisual>();
        visual.visual = renderer;
        visual.walkFrames = frames;
        visual.framesPerSecond = fps;
        visual.bobHeight = bob;
        visual.tiltDegrees = tilt;
        visual.flipToFaceTower = flip;
        return visual;
    }

    // Saves the object as a prefab file and deletes the scene copy.
    static GameObject Save(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---------------------------------------------------------------- scene

    static void AssignToGameScene(GameObject[] prefabs, GameObject boss)
    {
        // Open the Game scene in the background if it isn't open.
        Scene scene = SceneManager.GetSceneByPath(GameScenePath);
        bool openedHere = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        bool wasDirty = scene.isDirty;
        EnemySpawner spawner = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            spawner = go.GetComponentInChildren<EnemySpawner>(true);
            if (spawner != null)
            {
                break;
            }
        }

        if (spawner == null)
        {
            Debug.LogWarning("[EnemyBuilder] No EnemySpawner in " + GameScenePath + "; add the prefabs by hand.");
        }
        else
        {
            // Change the fields through SerializedObject, so Unity saves them with the scene.
            SerializedObject so = new SerializedObject(spawner);
            SerializedProperty list = so.FindProperty("enemyPrefabs");
            list.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            }
            if (boss != null)
            {
                so.FindProperty("bossPrefab").objectReferenceValue = boss;
            }
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);

            // Don't save someone's unsaved work in the Game scene behind their back.
            if (!wasDirty)
            {
                EditorSceneManager.SaveScene(scene);
            }
            else
            {
                Debug.Log("[EnemyBuilder] Game scene had unsaved changes - enemies assigned, save the scene to keep them.");
            }
        }

        if (openedHere)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    // ---------------------------------------------------------------- helpers

    static Sprite LoadSprite(string name)
    {
        return LoadSprite(name, PixelsPerUnit);
    }

    // Loads a sprite and fixes its import settings (sprite, no mipmaps, transparent) when needed.
    static Sprite LoadSprite(string name, float pixelsPerUnit)
    {
        string path = SpriteDir + "/" + name + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(path);
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }
        }

        bool wrongSettings = importer.textureType != TextureImporterType.Sprite
                             || importer.spriteImportMode != SpriteImportMode.Single
                             || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
                             || importer.mipmapEnabled
                             || !importer.alphaIsTransparency;
        if (wrongSettings)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Creates a folder (and its parent folders) if it doesn't exist yet.
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}

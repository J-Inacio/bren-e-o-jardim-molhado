using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MovimentoSetup
{
    const string SpritePath = "Assets/_Project/Sprites/quadrado.png";
    const string MaterialPath = "Assets/_Project/Data/SemAtrito.physicsMaterial2D";
    const string ScenePath = "Assets/_Project/Scenes/Movimento_Teste.unity";
    const string ChaseScenePath = "Assets/_Project/Scenes/Perseguicao_Teste.unity";

    [MenuItem("Bren/Etapa 1/Configurar matriz de colisão")]
    public static void ConfigureCollisionMatrix()
    {
        int ground = LayerMask.NameToLayer("Ground");
        int player = LayerMask.NameToLayer("Player");
        int hazard = LayerMask.NameToLayer("Hazard");
        int collectible = LayerMask.NameToLayer("Collectible");
        int villain = LayerMask.NameToLayer("Villain");
        if (ground < 0 || player < 0 || hazard < 0 || collectible < 0 || villain < 0)
        {
            Debug.LogError("Faltam camadas (Ground, Player, Hazard, Collectible, Villain).");
            return;
        }

        // Collectibles only matter to the player.
        Physics2D.IgnoreLayerCollision(collectible, ground, true);
        Physics2D.IgnoreLayerCollision(collectible, hazard, false);
        Physics2D.IgnoreLayerCollision(collectible, villain, false);
        Physics2D.IgnoreLayerCollision(collectible, collectible, true);
        // The villain passes through everything; only contact with the player matters.
        Physics2D.IgnoreLayerCollision(villain, ground, true);
        Physics2D.IgnoreLayerCollision(villain, hazard, true);
        Physics2D.IgnoreLayerCollision(villain, villain, true);
        Physics2D.IgnoreLayerCollision(player, ground, false);
        Physics2D.IgnoreLayerCollision(player, hazard, false);
        Physics2D.IgnoreLayerCollision(player, collectible, false);
        Physics2D.IgnoreLayerCollision(player, villain, false);
        AssetDatabase.SaveAssets();
        Debug.Log("Matriz de colisão 2D configurada.");
    }

    [MenuItem("Bren/Etapa 1/Criar cena de teste de movimento")]
    public static void CreateTestScene() { BuildScene(ScenePath, 0); }

    [MenuItem("Bren/Etapa 2/Criar cena de teste de perseguição")]
    public static void CreateChaseScene() { BuildScene(ChaseScenePath, 1); }

    internal const string SystemsScenePath = "Assets/_Project/Scenes/Sistemas_Teste.unity";

    [MenuItem("Bren/Etapa 3/Criar cena de teste de sistemas")]
    public static void CreateSystemsScene() { BuildScene(SystemsScenePath, 2); }

    static void BuildScene(string scenePath, int level)
    {
        if (File.Exists(scenePath))
        {
            Debug.LogError($"{scenePath} já existe. Apague-a (com o .meta) para recriar.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigureCollisionMatrix();
        Sprite square = EnsureSquareSprite();
        PhysicsMaterial2D noFriction = EnsureMaterial();

        if (!AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", scenePath))
        {
            Debug.LogError("Não consegui copiar a SampleScene.");
            return;
        }
        Scene scene = EditorSceneManager.OpenScene(scenePath);

        int groundLayer = LayerMask.NameToLayer("Ground");
        var arena = new GameObject("Arena").transform;

        MakeBlock(arena, "Chao", square, noFriction, groundLayer, new Vector2(0f, -5.75f), new Vector2(20f, 0.5f));
        MakeBlock(arena, "BlocoEsquerdo", square, noFriction, groundLayer, new Vector2(-6f, -4.75f), new Vector2(8f, 1.5f));
        MakeBlock(arena, "BlocoDireito", square, noFriction, groundLayer, new Vector2(6f, -4.75f), new Vector2(8f, 1.5f));
        MakeBlock(arena, "Degrau3Blocos", square, noFriction, groundLayer, new Vector2(8.5f, -2.5f), new Vector2(3f, 3f));
        MakeBlock(arena, "PlataformaAlta", square, noFriction, groundLayer, new Vector2(-7.5f, -0.25f), new Vector2(5f, 0.5f));
        MakeBlock(arena, "ParedeEsq", square, noFriction, groundLayer, new Vector2(-10.5f, 0f), new Vector2(1f, 12f));
        MakeBlock(arena, "ParedeDir", square, noFriction, groundLayer, new Vector2(10.5f, 0f), new Vector2(1f, 12f));

        var ladder = new GameObject("Escada");
        ladder.transform.SetParent(arena);
        ladder.tag = "Ladder";
        ladder.transform.position = new Vector3(-4.2f, -2f, 0f);
        ladder.transform.localScale = new Vector3(0.8f, 4f, 1f);
        var ladderSr = ladder.AddComponent<SpriteRenderer>();
        ladderSr.sprite = square;
        ladderSr.color = new Color(0.55f, 0.35f, 0.15f, 0.6f);
        ladderSr.sortingOrder = -1;
        ladder.AddComponent<BoxCollider2D>().isTrigger = true;

        PlayerController player = CreatePlayer(square, noFriction, groundLayer);
        if (level >= 1)
        {
            var (stalker, trigger) = AddChase(square, player, level == 1);
            if (level == 2) SistemasSetup.Populate(square, player, stalker, trigger);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cena criada: " + scenePath);
    }

    static (ShadowStalker, ChaseTrigger) AddChase(Sprite square, PlayerController player, bool withRespawn)
    {
        var villain = new GameObject("Vilao (quadrado)");
        villain.layer = LayerMask.NameToLayer("Villain");
        villain.transform.position = new Vector3(-6f, -3.55f, 0f);
        var vsr = villain.AddComponent<SpriteRenderer>();
        vsr.sprite = square;
        vsr.color = new Color(0.1f, 0.05f, 0.15f);
        vsr.sortingOrder = 4;
        villain.transform.localScale = new Vector3(0.6f, 0.9f, 1f);
        var stalker = villain.AddComponent<ShadowStalker>();
        var sso = new SerializedObject(stalker);
        sso.FindProperty("player").objectReferenceValue = player;
        sso.FindProperty("sprite").objectReferenceValue = vsr;
        sso.ApplyModifiedPropertiesWithoutUndo();

        var triggerGo = new GameObject("GatilhoPerseguicao");
        triggerGo.transform.position = new Vector3(-5f, -2.5f, 0f);
        var box = triggerGo.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 3f);
        var trigger = triggerGo.AddComponent<ChaseTrigger>();
        var tso = new SerializedObject(trigger);
        tso.FindProperty("stalker").objectReferenceValue = stalker;
        tso.ApplyModifiedPropertiesWithoutUndo();

        var spawn = new GameObject("PontoInicial");
        spawn.transform.position = new Vector3(-8f, -3.55f, 0f);

        if (!withRespawn) return (stalker, trigger);

        var respawn = new GameObject("RetornoProvisorio").AddComponent<CatchRespawn>();
        var rso = new SerializedObject(respawn);
        rso.FindProperty("stalker").objectReferenceValue = stalker;
        rso.FindProperty("player").objectReferenceValue = player.GetComponent<Rigidbody2D>();
        rso.FindProperty("trigger").objectReferenceValue = trigger;
        rso.FindProperty("respawnPoint").objectReferenceValue = spawn.transform;
        rso.ApplyModifiedPropertiesWithoutUndo();
        return (stalker, trigger);
    }

    internal static PlayerController CreatePlayer(Sprite square, PhysicsMaterial2D mat, int groundLayer)
    {
        var go = new GameObject("Bren (quadrado)");
        go.layer = LayerMask.NameToLayer("Player");
        go.transform.position = new Vector3(-6f, -3.4f, 0f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 4.5f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, 0.9f);
        col.sharedMaterial = mat;

        var visual = new GameObject("Sprite");
        visual.transform.SetParent(go.transform, false);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = new Color(1f, 0.85f, 0.1f);
        sr.sortingOrder = 5;
        visual.transform.localScale = new Vector3(0.6f, 0.9f, 1f);

        var feet = new GameObject("Pes");
        feet.transform.SetParent(go.transform, false);
        feet.transform.localPosition = new Vector3(0f, -0.45f, 0f);

        var pc = go.AddComponent<PlayerController>();
        var so = new SerializedObject(pc);
        so.FindProperty("feet").objectReferenceValue = feet.transform;
        so.FindProperty("sprite").objectReferenceValue = sr;
        so.FindProperty("groundMask").intValue = 1 << groundLayer;
        so.ApplyModifiedPropertiesWithoutUndo();
        GuardaChuvaSetup.AddAttack(pc);
        return pc;
    }

    static void MakeBlock(Transform parent, string name, Sprite sprite, PhysicsMaterial2D mat, int layer, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.45f, 0.45f, 0.5f);
        var col = go.AddComponent<BoxCollider2D>();
        col.sharedMaterial = mat;
    }

    internal static Sprite EnsureSquareSprite()
    {
        if (!File.Exists(SpritePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var px = new Color32[16 * 16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SpritePath);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = 16f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }

    internal static PhysicsMaterial2D EnsureMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
        if (mat != null) return mat;
        mat = new PhysicsMaterial2D("SemAtrito") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
    }
}

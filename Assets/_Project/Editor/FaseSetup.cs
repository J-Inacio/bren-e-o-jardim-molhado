using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class FaseSetup
{
    const string SceneFolder = "Assets/_Project/Scenes";
    // Measured with a real player: 2:59 with every firefly.
    const float ReferenceSeconds = 186f;
    static int fireflyTotal;

    internal const float SpinnerSeconds = 6f, SpringsSeconds = 8f, GaloshesSeconds = 9f;

    // Items are rare, so escaping without any must be possible. At 1.08 the itemless bot was caught early in level
    // 3; at 1.05 only near the house.
    internal const float StalkerRate2 = 1.06f, StalkerRate3 = 1.05f;
    const string LevelFolder = "Assets/_Project/Data/Levels";
    static readonly string[] GeneratedScenes = { "Menu", "Fase1", "Fase2", "Fase3", "Fim" };

    class Ctx
    {
        public Sprite sq;
        public PhysicsMaterial2D mat;
        public Transform root;
        public int ground, hazard, collectible;
        public PlayerController player;
        public ShadowStalker stalker;
        public readonly List<ChaseTrigger> triggers = new List<ChaseTrigger>();
        public PowerUpData firefly, cookie, spinner, springs, marbles, galoshes;
        public float minX = 0f, maxX = 0f;
        public int itemId, fireflyId;
        public readonly List<(float x0, float x1, float top, Transform block)> grounds = new List<(float, float, float, Transform)>();
    }

    [MenuItem("Bren/Etapa 4/Criar menu, 3 fases e tela final")]
    public static void CreateAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MovimentoSetup.ConfigureCollisionMatrix();
        FeedbackSetup.ReimportAudio();
        foreach (string s in GeneratedScenes) AssetDatabase.DeleteAsset($"{SceneFolder}/{s}.unity");
        Directory.CreateDirectory(LevelFolder);

        LevelConfig c1 = EnsureConfig("Fase1", "Quintal alagado", "Fase2", 1.08f);
        LevelConfig c2 = EnsureConfig("Fase2", "Pântano dos sussurros", "Fase3", StalkerRate2);
        LevelConfig c3 = EnsureConfig("Fase3", "A casa no fim da rua", GameManager.EndScene, StalkerRate3);

        BuildMenu();
        fireflyTotal = 0;
        BuildLevel("Fase1", c1, Level1);
        BuildLevel("Fase2", c2, Level2);
        BuildLevel("Fase3", c3, Level3);
        BuildEnd();

        var scenes = new List<EditorBuildSettingsScene>();
        foreach (string s in GeneratedScenes) scenes.Add(new EditorBuildSettingsScene($"{SceneFolder}/{s}.unity", true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Etapa 4: menu, 3 fases e tela final criados; lista de cenas do build atualizada.");
    }

    static LevelConfig EnsureConfig(string file, string display, string next, float rate)
    {
        string path = $"{LevelFolder}/{file}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
        if (existing != null && existing.DisplayName != display)
        {
            var named = new SerializedObject(existing);
            named.FindProperty("displayName").stringValue = display;
            named.ApplyModifiedPropertiesWithoutUndo();
        }
        if (existing != null) return existing;
        var cfg = ScriptableObject.CreateInstance<LevelConfig>();
        var so = new SerializedObject(cfg);
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("nextScene").stringValue = next;
        so.FindProperty("stalkerRate").floatValue = rate;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(cfg, path);
        return cfg;
    }

    static readonly Color Branco = Color.white;

    static Sprite Tile(int i) => ArtSetup.One("cenario_tiles", i);

    static SpriteRenderer Tiled(Transform parent, string name, Sprite s, Vector2 localPos, Vector2 size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = order;
        return sr;
    }

    static Sprite Pt(string name) => ArtSetup.Named(ArtSetup.PantanoTiles, "pantano_" + name);

    static void Row(Transform parent, string name, string left, string mid, string right, float y, float w, float h, int order)
    {
        if (w < 2f)
        {
            Tiled(parent, name, Pt(mid), new Vector2(0f, y), new Vector2(w, h), order);
            return;
        }
        Tiled(parent, name + "Esq", Pt(left), new Vector2(-w * 0.5f + 0.5f, y), new Vector2(1f, h), order);
        if (w > 2f) Tiled(parent, name, Pt(mid), new Vector2(0f, y), new Vector2(w - 2f, h), order);
        Tiled(parent, name + "Dir", Pt(right), new Vector2(w * 0.5f - 0.5f, y), new Vector2(1f, h), order);
    }

    static readonly string[] DecoChao = { "grama_alta", "grama_baixa", "cogumelos", "pedra", "flores", "grama_baixa", "raiz", "taboa", "grama_alta", "lanterna" };

    // Depends only on the position, so rebuilding the level gives the same result.
    static void Decorate(Transform parent, float w, float localTop)
    {
        var deco = new GameObject("Decoracao");
        deco.transform.SetParent(parent, false);
        Vector3 world = parent.position;
        for (float x = -w * 0.5f + 1.5f; x < w * 0.5f - 1f; x += 2.5f)
        {
            int h = (Mathf.RoundToInt((world.x + x) * 7f) * 73856093 ^ Mathf.RoundToInt(world.y * 4f) * 19349663) & 0x7fffffff;
            if (h % 3 == 0) continue;
            var go = new GameObject("Deco");
            go.transform.SetParent(deco.transform, false);
            go.transform.localPosition = new Vector3(x + (h % 5) * 0.1f, localTop - 3f / 16f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArtSetup.Named(ArtSetup.PantanoDeco, "deco_" + DecoChao[(h / 3) % DecoChao.Length]);
            sr.sortingOrder = -1;
        }
    }

    const float DeepY = -20f;       // Below the screen even in small windows, which show more blocks.
    const float EdgeMargin = 20f;   // Extra ground so a camera shake does not show the void.

    static void Ground(Ctx c, float x0, float x1, float top, bool decorate = true)
    {
        float w = x1 - x0;
        GameObject go = MakeBlock(c, "Chao", (x0 + x1) * 0.5f, top - 3f, w, 6f, 3);
        if (ArtSetup.Available && ArtSetup.PantanoAvailable)
        {
            Row(go.transform, "Terra", "lado_esq", "meio", "lado_dir", -0.5f, w, 5f, 0);
            Row(go.transform, "Grama", "topo_esq", "topo", "topo_dir", 2.5f, w, 1f, 1);
            float deep = Mathf.Ceil(top - 6f - DeepY);
            // One block under the ground so the background does not leak through gaps.
            Tiled(go.transform, "TerraFunda", Pt("meio"), new Vector2(0f, -2f - (deep + 1f) * 0.5f), new Vector2(w, deep + 1f), -2);
            Tiled(go.transform, "Emenda", Pt("meio"), new Vector2(0f, 2f), new Vector2(w, 1f), -2);
            if (decorate && w >= 4f) Decorate(go.transform, w, 3f);
            c.grounds.Add((x0, x1, top, go.transform));
        }
        else if (ArtSetup.Available)
        {
            Tiled(go.transform, "Terra", Tile(1), new Vector2(0f, -0.5f), new Vector2(w, 5f), 0);
            Tiled(go.transform, "Grama", Tile(0), new Vector2(0f, 2.5f), new Vector2(w, 1f), 1);
        }
        c.minX = Mathf.Min(c.minX, x0);
        c.maxX = Mathf.Max(c.maxX, x1);
    }

    // Touching blocks use the middle tile; otherwise the outline shows as a line in the ground.
    static void JoinGrounds(Ctx c)
    {
        JoinColliders(c);
        foreach (var g in c.grounds)
        foreach (var n in c.grounds)
        {
            if (Mathf.Abs(n.x1 - g.x0) < 0.01f) JoinSide(g.block, "Esq", g.top, n.top);
            if (Mathf.Abs(n.x0 - g.x1) < 0.01f) JoinSide(g.block, "Dir", g.top, n.top);
        }
    }

    // Touching blocks share one collider: her box used to catch on the seam between two.
    static void JoinColliders(Ctx c)
    {
        var sorted = new List<(float x0, float x1, float top, Transform block)>(c.grounds);
        sorted.Sort((a, b) => a.x0.CompareTo(b.x0));
        var used = new bool[sorted.Count];
        for (int i = 0; i < sorted.Count; i++)
        {
            if (used[i]) continue;
            var first = sorted[i];
            float end = first.x1;
            for (int j = i + 1; j < sorted.Count; j++)
            {
                var next = sorted[j];
                if (used[j] || Mathf.Abs(next.x0 - end) > 0.01f || Mathf.Abs(next.top - first.top) > 0.01f) continue;
                end = next.x1;
                used[j] = true;
                Object.DestroyImmediate(next.block.GetComponent<BoxCollider2D>());
            }
            if (end <= first.x1) continue;
            var box = first.block.GetComponent<BoxCollider2D>();
            box.size = new Vector2(end - first.x0, box.size.y);
            box.offset = new Vector2((first.x0 + end) * 0.5f - first.block.position.x, 0f);
        }
    }

    static void JoinSide(Transform block, string side, float top, float neighborTop)
    {
        Transform grass = block.Find("Grama" + side), dirt = block.Find("Terra" + side);
        if (grass != null && neighborTop >= top) grass.GetComponent<SpriteRenderer>().sprite = Pt("topo");
        if (dirt == null) return;
        float split = Mathf.Min(neighborTop, top - 1f) - (top - 3f);
        float x = dirt.localPosition.x;
        var wall = dirt.GetComponent<SpriteRenderer>();
        if (split >= 2f) { wall.sprite = Pt("meio"); return; }
        Tiled(block, "Terra" + side + "Junta", Pt("meio"), new Vector2(x, (split - 3f) * 0.5f), new Vector2(1f, split + 3f), 0);
        dirt.localPosition = new Vector3(x, (split + 2f) * 0.5f, 0f);
        wall.size = new Vector2(1f, 2f - split);
    }

    static void Plat(Ctx c, float x0, float x1, float top)
    {
        float w = x1 - x0;
        GameObject go = MakeBlock(c, "Plataforma", (x0 + x1) * 0.5f, top - 0.25f, w, 0.5f, 2);
        if (ArtSetup.Available && ArtSetup.PantanoAvailable) Row(go.transform, "Tronco", "tronco_esq", "tronco", "tronco_dir", -0.0625f, w, 1f, 1);
        else if (ArtSetup.Available) Tiled(go.transform, "Visual", Tile(2), new Vector2(0f, -0.25f), new Vector2(w, 1f), 1);
    }

    static GameObject MakeBlock(Ctx c, string name, float cx, float cy, float w, float h, int tile = -1)
    {
        var go = new GameObject(name);
        go.layer = c.ground;
        go.transform.SetParent(c.root);
        go.transform.position = new Vector3(cx, cy, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(w, h);
        box.sharedMaterial = c.mat;
        if (!ArtSetup.Available)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = c.sq;
            sr.color = new Color(0.45f, 0.45f, 0.5f);
            go.transform.localScale = new Vector3(w, h, 1f);
            box.size = Vector2.one;
        }
        else if (tile < 0)
        {
            Tiled(go.transform, "Visual", Tile(3), Vector2.zero, new Vector2(w, h), 0);
        }
        return go;
    }

    static void Ladder(Ctx c, float x, float yBottom, float yTop)
    {
        var go = new GameObject("Escada");
        go.transform.SetParent(c.root);
        go.tag = "Ladder";
        float h = yTop - yBottom;
        go.transform.position = new Vector3(x, (yBottom + yTop) * 0.5f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        if (ArtSetup.Available)
        {
            box.size = new Vector2(0.8f, h);
            Tiled(go.transform, "Visual", Tile(4), Vector2.zero, new Vector2(1f, h), -1);
        }
        else
        {
            go.transform.localScale = new Vector3(0.8f, h, 1f);
            box.size = Vector2.one;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = c.sq;
            sr.color = new Color(0.55f, 0.35f, 0.15f, 0.6f);
            sr.sortingOrder = -1;
        }
    }

    // Only the core hurts: any wider or taller and it cannot be jumped without gliding.
    const float SpikeWidth = 3f, SpikeEdge = 0.5f, SpikeHurt = 2.4f, SpikeHurtHeight = 0.6f;

    static void Spikes(Ctx c, float x0, float top)
    {
        GameObject go = SistemasSetup.MakeHazard("Espinhos", c.sq, c.hazard, new Vector2(x0 + SpikeWidth * 0.5f, top + SpikeHurtHeight * 0.5f),
            new Vector2(SpikeHurt, SpikeHurtHeight), new Color(0.8f, 0.2f, 0.3f), false);
        ClearDecorations(c, x0 - SpikeEdge - 1f, x0 + SpikeWidth + SpikeEdge + 1f, top);
        Sprite s = ArtSetup.One("espinho_rosas");
        if (s == null) return;
        float half = s.bounds.extents.y;
        go.transform.localScale = Vector3.one;
        go.transform.position = new Vector3(x0 + SpikeWidth * 0.5f, top + half);
        go.GetComponent<BoxCollider2D>().size = new Vector2(SpikeHurt, SpikeHurtHeight);
        go.GetComponent<BoxCollider2D>().offset = new Vector2(0f, SpikeHurtHeight * 0.5f - half);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = Branco;
        sr.sortingOrder = 2;
    }

    // Nothing behind a hazard, so it reads on its own.
    static void ClearDecorations(Ctx c, float x0, float x1, float top)
    {
        foreach (var g in c.grounds)
        {
            if (!Mathf.Approximately(g.top, top)) continue;
            Transform deco = g.block.Find("Decoracao");
            if (deco == null) continue;
            for (int i = deco.childCount - 1; i >= 0; i--)
            {
                float x = deco.GetChild(i).position.x;
                if (x > x0 && x < x1) Object.DestroyImmediate(deco.GetChild(i).gameObject);
            }
        }
    }

    internal static readonly (string scene, float x, float top)[] FrogSpots =
    {
        ("Fase1", 37f, 0f), ("Fase1", 97f, 1.5f), ("Fase2", 87.5f, 0f), ("Fase3", 80f, 0f),
    };

    static void Frogs(Ctx c, string scene)
    {
        foreach (var s in FrogSpots)
            if (s.scene == scene) DressFrog(SistemasSetup.MakeFrog(c.sq, c.hazard, new Vector2(s.x, s.top)));
    }

    static void DressFrog(GameObject frog)
    {
        Sprite[] poses = ArtSetup.Frames("sapo");
        if (poses.Length == 0) return;
        Transform vis = frog.transform.Find("Visual");
        vis.localScale = Vector3.one;
        vis.localPosition = Vector3.zero;
        var sr = vis.GetComponent<SpriteRenderer>();
        sr.sprite = poses[0];
        sr.color = Branco;
        var box = frog.GetComponent<BoxCollider2D>();
        box.size = new Vector2(0.8f, 0.7f);   // Only the body: the leaf brim should not hurt.
        box.offset = new Vector2(0f, 0.35f);
        var so = new SerializedObject(frog.GetComponent<FrogHopper>());
        SerializedProperty list = so.FindProperty("poses");
        list.arraySize = poses.Length;
        for (int i = 0; i < poses.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = poses[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        SetMelt(frog, "sapo_derrete", false, 0f);
        SetHurt(frog, "sapo_apanha");
    }

    static void SetHurt(GameObject enemy, string sheet)
    {
        Sprite[] frames = ArtSetup.Frames(sheet);
        var so = new SerializedObject(enemy.GetComponent<EnemyHealth>());
        SerializedProperty list = so.FindProperty("hurtFrames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetMelt(GameObject enemy, string sheet, bool inAir, float bottomOffset)
    {
        Sprite[] frames = ArtSetup.Frames(sheet);
        var so = new SerializedObject(enemy.GetComponent<EnemyHealth>());
        SerializedProperty list = so.FindProperty("meltFrames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("meltsInAir").boolValue = inAir;
        so.FindProperty("bottomOffset").floatValue = bottomOffset;
        so.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
        so.FindProperty("waterMask").intValue = LayerMask.GetMask("Hazard");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildSplashes()
    {
        Sprite[] frames = ArtSetup.Frames("respingo"), drops = ArtSetup.Frames("gota");
        if (frames.Length == 0 || drops.Length < 2) return;
        var pool = new GameObject("Respingos").AddComponent<SplashPool>();
        var so = new SerializedObject(pool);
        SerializedProperty list = so.FindProperty("splashFrames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("bigDrop").objectReferenceValue = drops[0];
        so.FindProperty("smallDrop").objectReferenceValue = drops[1];
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach (EnemyHealth e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var eso = new SerializedObject(e);
            eso.FindProperty("splashes").objectReferenceValue = pool;
            eso.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void Slug(Ctx c, float x, float top)
    {
        GameObject slug = SistemasSetup.MakeSlug(c.sq, c.hazard, new Vector2(x, top));
        Sprite[] frames = ArtSetup.Frames("lesma_pocas");
        if (frames.Length == 0) return;
        Object.DestroyImmediate(GameObject.Find("Poca"));
        Transform vis = slug.transform.Find("Visual");
        vis.localScale = Vector3.one;
        var sr = vis.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.color = Branco;
        AddFlipbook(vis.gameObject, frames, 4f);
        slug.GetComponent<BoxCollider2D>().size = new Vector2(1f, 0.6f);
        slug.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.3f);
        SetMelt(slug, "lesma_derrete", false, 0f);
        SetHurt(slug, "lesma_apanha");
    }

    static void Bat(Ctx c, float x, float y)
    {
        GameObject bat = SistemasSetup.MakeBat(c.sq, c.hazard, c.player.transform, new Vector2(x, y));
        Sprite[] frames = ArtSetup.Frames("morcego_guardachuva");
        if (frames.Length == 0) return;
        bat.transform.localScale = Vector3.one;
        var sr = bat.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.color = Branco;
        bat.GetComponent<BoxCollider2D>().size = new Vector2(0.7f, 0.7f);   // Only the core: wing tips should not hurt.
        const int fly = 4;
        AddFlipbook(bat, new[] { frames[0], frames[1], frames[2], frames[3] }, 8f);
        var so = new SerializedObject(bat.GetComponent<UmbrellaBat>());
        so.FindProperty("wings").objectReferenceValue = bat.GetComponent<SpriteFlipbook>();
        so.FindProperty("diveSprite").objectReferenceValue = frames[fly];
        so.ApplyModifiedPropertiesWithoutUndo();
        SetMelt(bat, "morcego_derrete", true, 0.3f);
    }

    static void AddFlipbook(GameObject go, Sprite[] frames, float fps, float offset = 0f)
    {
        var fb = go.AddComponent<SpriteFlipbook>();
        var so = new SerializedObject(fb);
        SerializedProperty arr = so.FindProperty("frames");
        arr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("fps").floatValue = fps;
        so.FindProperty("offset").floatValue = offset;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static string ItemSheet(PowerUpKind k)
    {
        switch (k)
        {
            case PowerUpKind.Cookie: return "biscoito";
            case PowerUpKind.Spinner: return "piao_corda";
            case PowerUpKind.Springs: return "botas_mola";
            case PowerUpKind.Marbles: return "bolinhas_gude";
            case PowerUpKind.Galoshes: return "galocha";
            default: return "vagalume";
        }
    }

    static void Item(Ctx c, PowerUpData d, float x, float y)
    {
        GameObject go = SistemasSetup.MakeItem($"Item_{d.Kind}_{c.itemId}", d, c.collectible, c.sq, new Vector2(x, y),
            d.Kind == PowerUpKind.Firefly ? new Color(1f, 0.95f, 0.5f) : d.Kind == PowerUpKind.Galoshes ? new Color(0.25f, 0.8f, 0.35f) : new Color(1f, 0.8f, 0.2f));
        c.itemId++;
        bool firefly = d.Kind == PowerUpKind.Firefly;
        int kind = firefly ? c.fireflyId++ : 0;
        int first = kind % 3 * FireflyFrames;
        Sprite s = ArtSetup.One(ItemSheet(d.Kind), firefly ? first : 0);
        if (s == null) return;
        go.transform.localScale = Vector3.one;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = Branco;
        go.GetComponent<CircleCollider2D>().radius = 0.4f;
        if (!firefly)
        {
            Sprite[] f = ArtSetup.Frames(ItemSheet(d.Kind));
            if (f.Length == 4) AddFlipbook(go, new[] { f[0], f[1], f[2], f[3], f[0], f[0], f[0], f[0] }, 6.5f, c.itemId * 2.6f % 8f);
            return;
        }
        // Unlit, so the night does not dim their glow.
        var glow = AssetDatabase.LoadAssetAtPath<Material>(UnlitSprite);
        if (glow == null) Debug.LogError($"Vaga-lume: falta o material {UnlitSprite}.");
        else sr.sharedMaterial = glow;
        var frames = new Sprite[FireflyFrames];
        System.Array.Copy(ArtSetup.Frames("vagalume"), first, frames, 0, FireflyFrames);
        AddFlipbook(go, frames, 5f, kind * 1.7f % FireflyFrames);
    }

    const string UnlitSprite = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    const int FireflyFrames = 4;

    // Always alone: each one stands for a different child.
    static void Firefly(Ctx c, float x, float y) { Item(c, c.firefly, x, y); }

    static void Checkpoint(Ctx c, float x, float top)
    {
        var cp = new GameObject("Checkpoint");
        cp.transform.SetParent(c.root);
        cp.transform.position = new Vector3(x, top + 1.5f, 0f);
        var box = cp.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.6f, 3f);
        var point = new GameObject("PontoDoCheckpoint").transform;
        point.SetParent(cp.transform, false);
        point.position = new Vector3(x, top + 0.45f, 0f);
        var comp = cp.AddComponent<Checkpoint>();
        var so = new SerializedObject(comp);
        so.FindProperty("respawnPoint").objectReferenceValue = point;
        so.ApplyModifiedPropertiesWithoutUndo();
        Sprite pole = ArtSetup.One("poste_checkpoint", 0);
        if (pole != null)
        {
            SpriteRenderer sr = SistemasSetup.MakeVisual(cp.transform, pole, Branco, Vector3.one, 1);
            so = new SerializedObject(comp);
            so.FindProperty("post").objectReferenceValue = sr;
            so.FindProperty("litSprite").objectReferenceValue = ArtSetup.One("poste_checkpoint", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            sr.transform.localPosition = new Vector3(0f, -1.5f, 0f);
        }
        else
        {
            SistemasSetup.MakeVisual(cp.transform, c.sq, new Color(0.3f, 0.8f, 0.8f, 0.35f), new Vector3(0.1f, 3f, 1f), 0);
        }
    }

    static void Chase(Ctx c, float x, float top)
    {
        var drain = new GameObject("Bueiro");
        drain.transform.SetParent(c.root);
        var dsr = drain.AddComponent<SpriteRenderer>();
        dsr.sortingOrder = 3;
        Sprite[] art = ArtSetup.Frames("bueiro");
        if (art.Length >= 2)
        {
            drain.transform.position = new Vector3(x, top, 0f);
            dsr.sprite = art[0];
            var cover = new SerializedObject(drain.AddComponent<DrainCover>());
            cover.FindProperty("closed").objectReferenceValue = art[0];
            cover.FindProperty("open").objectReferenceValue = art[1];
            cover.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            drain.transform.position = new Vector3(x, top - 0.05f, 0f);
            drain.transform.localScale = new Vector3(1.4f, 0.3f, 1f);
            dsr.sprite = c.sq;
            dsr.color = new Color(0.12f, 0.1f, 0.16f);
        }

        var go = new GameObject("GatilhoPerseguicao");
        go.transform.SetParent(c.root);
        go.transform.position = new Vector3(x, top + 4f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 10f);
        var trig = go.AddComponent<ChaseTrigger>();
        var so = new SerializedObject(trig);
        so.FindProperty("stalker").objectReferenceValue = c.stalker;
        so.FindProperty("spawnPoint").objectReferenceValue = drain.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        c.triggers.Add(trig);
    }

    static float exitToEdge = 2f;
    const float HouseToEdge = 7.5f;
    const float LampToDoor = 4f;

    static void Wall(Ctx c, string name, float cx, float cy, float h)
    {
        Transform vis = MakeBlock(c, name, cx, cy, 1f, h).transform.Find("Visual");
        if (vis != null) Object.DestroyImmediate(vis.gameObject);
    }

    static LevelExit exitComp;
    static HouseEnding ending;
    static void Exit(Ctx c, LevelConfig cfg, float x, float top, bool home = false)
    {
        home = home && ArtSetup.Backdrop("casa_bren") != null;
        exitToEdge = home ? LampToDoor + HouseToEdge : 2f;
        ending = null;
        var go = new GameObject("SaidaDaFase");
        go.transform.SetParent(c.root);
        go.transform.position = new Vector3(x, top + 1.5f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        Sprite sign = ArtSetup.One("placa_saida");
        if (home)
        {
            box.size = new Vector2(1f, 9f);   // Tall enough that spring boots cannot clear it.
            box.offset = new Vector2(0f, 3f);
            AddHouse(c, go.transform, x + LampToDoor, top);
            ending = AddEnding(c, x + LampToDoor, top);
        }
        else if (sign != null)
        {
            box.size = new Vector2(1f, 3f);
            ClearDecorations(c, x - 1.5f, x + 1.5f, top);
            var art = new GameObject("Placa");
            art.transform.SetParent(go.transform, false);
            art.transform.position = new Vector3(x, top - 1f / 16f, 0f);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = sign;
            sr.sortingOrder = -1;
        }
        else
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -1;
            sr.sprite = c.sq;
            sr.color = new Color(0.9f, 0.9f, 0.5f, 0.45f);
            go.transform.localScale = new Vector3(1f, 3f, 1f);
            box.size = Vector2.one;
        }
        exitComp = go.AddComponent<LevelExit>();
        var so = new SerializedObject(exitComp);
        so.FindProperty("config").objectReferenceValue = cfg;
        so.FindProperty("stalker").objectReferenceValue = c.stalker;
        so.FindProperty("ending").objectReferenceValue = ending;
        so.ApplyModifiedPropertiesWithoutUndo();
        Wall(c, "ParedeFinal", x + exitToEdge + 0.5f, top + 4f, 12f);
    }

    const float HouseDoor = 68f, HouseSmoke = 104f, HouseHeight = 114f;

    // Windows and lamp ignore the level light so they look lit.
    static void AddHouse(Ctx c, Transform exit, float doorX, float top)
    {
        float left = doorX - HouseDoor / 16f;
        SpriteRenderer Part(string name, float x, float y, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(exit);
            go.transform.position = new Vector3(x, y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = order;
            return r;
        }
        Part("CasaDaBren", left, top, -3).sprite = ArtSetup.Backdrop("casa_bren");
        SpriteRenderer glow = Part("JanelasAcesas", left, top, -2);
        glow.sprite = ArtSetup.Backdrop("casa_bren_luz");
        glow.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSprite);
        if (glow.sprite == null || glow.sharedMaterial == null) Debug.LogError("Casa da Bren: falta casa_bren_luz ou o material sem luz.");

        Sprite[] smoke = ArtSetup.BackdropFrames("casa_fumaca");
        if (smoke.Length == 0) { Debug.LogError("Casa da Bren: falta casa_fumaca."); return; }
        SpriteRenderer puff = Part("Fumaca", left + HouseSmoke / 16f, top + HouseHeight / 16f, -4);
        puff.sprite = smoke[0];
        var so = new SerializedObject(puff.gameObject.AddComponent<SpriteFlipbook>());
        SetSprites(so.FindProperty("frames"), smoke);
        so.FindProperty("fps").floatValue = 3f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static HouseEnding AddEnding(Ctx c, float doorX, float top)
    {
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitSprite);
        Sprite[] details = ArtSetup.BackdropFrames("casa_detalhes");
        if (c.stalker == null || unlit == null || details.Length != 4) { Debug.LogError("Cena final: falta o vilão, o material sem luz ou casa_detalhes."); return null; }
        var root = new GameObject("CenaFinal");
        root.transform.SetParent(c.root);
        root.transform.position = new Vector3(doorX, top, 0f);
        SpriteRenderer Part(Transform parent, string name, float x, float y, int order, bool lit = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = order;
            if (!lit) r.sharedMaterial = unlit;
            return r;
        }
        var end = root.AddComponent<HouseEnding>();
        var so = new SerializedObject(end);
        so.FindProperty("player").objectReferenceValue = c.player;
        so.FindProperty("playerSprite").objectReferenceValue = new SerializedObject(c.player).FindProperty("sprite").objectReferenceValue;
        so.FindProperty("stalker").objectReferenceValue = c.stalker;
        so.FindProperty("door").objectReferenceValue = Part(root.transform, "Porta", 1f / 16f, 0f, 5);
        so.FindProperty("bubble").objectReferenceValue = Part(root.transform, "Bolha", 3f / 16f, -3f / 16f, 6);
        so.FindProperty("villain").objectReferenceValue = Part(root.transform, "VilaoDaCena", 0f, 0f, 7, true);
        SetSprites(so.FindProperty("doorFrames"), ArtSetup.BackdropFrames("casa_porta"));
        SetSprites(so.FindProperty("growFrames"), ArtSetup.BackdropFrames("casa_bolha_cresce"));
        SetSprites(so.FindProperty("idleFrames"), ArtSetup.BackdropFrames("casa_bolha"));
        SetSprites(so.FindProperty("hitFrames"), ArtSetup.BackdropFrames("casa_bolha_bate"));
        SetSprites(so.FindProperty("releaseFrames"), ArtSetup.BackdropFrames("casa_bolha_solta"));
        SetSprites(so.FindProperty("glowFrames"), ArtSetup.BackdropFrames("casa_bolha_brilha"));
        SetSprites(so.FindProperty("villainFrames"), ArtSetup.BackdropFrames("casa_vilao"));
        SetSprites(so.FindProperty("runFrames"), ArtSetup.Frames("vilao_correr"));

        (float x, float y, bool big)[] rising = { (-76f, 0f, true), (-68f, 41f, false), (-80f, 63f, false), (79f, 12f, true), (72f, 50f, false), (82f, 74f, false), (58f, 88f, true), (-55f, 92f, false) };
        Vector2[] glowing = { new Vector2(-148f, 46f), new Vector2(-112f, 72f), new Vector2(-126f, 18f), new Vector2(-74f, 20f), new Vector2(82f, 24f), new Vector2(104f, 54f), new Vector2(42f, 102f), new Vector2(-38f, 120f) };
        var spark = new GameObject("Detalhes");
        spark.transform.SetParent(root.transform, false);
        spark.transform.localPosition = new Vector3(3f / 16f, 0f, 0f);
        var sp = new SerializedObject(spark.AddComponent<BubbleSparkles>());
        SerializedProperty bubbles = sp.FindProperty("bubbles"), starts = sp.FindProperty("bubbleStarts"), flies = sp.FindProperty("fireflies"), places = sp.FindProperty("fireflyPlaces");
        bubbles.arraySize = starts.arraySize = rising.Length;
        for (int i = 0; i < rising.Length; i++)
        {
            SpriteRenderer r = Part(spark.transform, "Bolinha" + i, rising[i].x / 16f, rising[i].y / 16f, 6);
            r.sprite = details[rising[i].big ? 0 : 1];
            bubbles.GetArrayElementAtIndex(i).objectReferenceValue = r;
            starts.GetArrayElementAtIndex(i).vector2Value = new Vector2(rising[i].x, rising[i].y);
        }
        flies.arraySize = places.arraySize = glowing.Length;
        for (int i = 0; i < glowing.Length; i++)
        {
            SpriteRenderer r = Part(spark.transform, "Brilho" + i, glowing[i].x / 16f, glowing[i].y / 16f, 6);
            r.sprite = details[2];
            flies.GetArrayElementAtIndex(i).objectReferenceValue = r;
            places.GetArrayElementAtIndex(i).vector2Value = glowing[i];
        }
        sp.FindProperty("fireflyDim").objectReferenceValue = details[2];
        sp.FindProperty("fireflyBright").objectReferenceValue = details[3];
        sp.ApplyModifiedPropertiesWithoutUndo();
        so.FindProperty("sparkles").objectReferenceValue = sp.targetObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        return end;
    }

    static readonly Color AguaCor = new Color(0.3f, 0.55f, 0.9f, 0.85f);
    static readonly Color LamaCor = new Color(0.42f, 0.28f, 0.14f, 0.92f);

    static void Puddle(Ctx c, float x0, float x1, float top, bool mud = false, string name = "PocaDeAgua")
    {
        if (mud) { Mud(c, x0, x1, top); return; }
        Ground(c, x0, x1, top - 1.2f, false);
        GameObject go = SistemasSetup.MakeHazard(name, c.sq, c.hazard,
            new Vector2((x0 + x1) * 0.5f, top - 0.75f), new Vector2(x1 - x0, 0.9f), AguaCor, true);
        go.transform.SetParent(c.root);
        go.GetComponent<SpriteRenderer>().sortingOrder = 2;
        var so = new SerializedObject(go.GetComponent<Hazard>());
        so.FindProperty("puddle").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        PuddleArt(go, "poca_agua", x1 - x0, 6f);
    }

    const float PadWidth = 3f, PadGap = 2.5f;   // A jump covers 3.8: leaves room for a swaying lily pad.
    const float PadRest = 0.1f;                 // High enough that swaying never touches the water.

    static float Lake(Ctx c, float x0, float top, int pads)
    {
        float x1 = x0 + PadGap + pads * (PadWidth + PadGap);
        Puddle(c, x0, x1, top, false, "Lago");
        for (int i = 0; i < pads; i++) Lily(c, x0 + PadGap + i * (PadWidth + PadGap) + PadWidth * 0.5f, top, i % 2 == 0);
        return x1;
    }

    static void Lily(Ctx c, float x, float top, bool flower)
    {
        Sprite[] frames = ArtSetup.Frames("vitoria_regia"), waves = ArtSetup.Frames("vitoria_ondas");
        if (frames.Length < 4 || waves.Length == 0) { Debug.LogError("Fase: falta a arte da vitória-régia."); return; }
        var go = new GameObject("VitoriaRegia");
        go.layer = c.ground;
        go.transform.SetParent(c.root);
        go.transform.position = new Vector3(x, top + PadRest, 0f);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;   // Same as Bren: otherwise it would jitter under her.
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(PadWidth - 0.2f, 0.3f);
        box.offset = new Vector2(0f, -0.15f);
        box.sharedMaterial = c.mat;
        box.usedByEffector = true;
        var oneWay = go.AddComponent<PlatformEffector2D>();   // Does not catch her from the side or below.
        oneWay.useOneWay = true;
        oneWay.surfaceArc = 160f;
        oneWay.useSideFriction = false;

        var art = new GameObject("Folha");
        art.transform.SetParent(go.transform, false);
        art.transform.localPosition = new Vector3(0f, -0.125f, 0f);
        var sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 3;
        if (flower && ArtSetup.One("vitoria_regia_flor") != null)
        {
            var lotus = new GameObject("Lotus");
            lotus.transform.SetParent(art.transform, false);
            lotus.transform.localPosition = new Vector3(1f, 0.5f, 0f);
            var lr = lotus.AddComponent<SpriteRenderer>();
            lr.sprite = ArtSetup.One("vitoria_regia_flor");
            lr.sortingOrder = 3;
        }
        var wave = new GameObject("Onda");
        wave.transform.SetParent(c.root);
        wave.transform.position = new Vector3(x, top - 0.25f, 0f);
        var wr = wave.AddComponent<SpriteRenderer>();
        wr.sprite = waves[0];
        wr.sortingOrder = 4;
        wr.enabled = false;

        var so = new SerializedObject(go.AddComponent<LilyPad>());
        so.FindProperty("playerMask").intValue = LayerMask.GetMask("Player");
        so.FindProperty("visual").objectReferenceValue = sr;
        so.FindProperty("ripple").objectReferenceValue = wr;
        SetSprites(so.FindProperty("frames"), frames);
        SetSprites(so.FindProperty("rippleFrames"), waves);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetSprites(SerializedProperty list, Sprite[] sprites)
    {
        list.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    static void Mud(Ctx c, float x0, float x1, float top)
    {
        float w = x1 - x0;
        Ground(c, x0, x1, top, false);
        var go = new GameObject("PocaDeLama");
        go.layer = c.hazard;
        go.transform.SetParent(c.root);
        go.transform.position = new Vector3((x0 + x1) * 0.5f, top + 0.25f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w, 0.5f);   // Only catches feet inside it: jumping over does not slow her.
        go.AddComponent<MudZone>();

        Sprite[] frames = ArtSetup.Frames("poca_lama");
        if (frames.Length == 0)
        {
            SpriteRenderer flat = Tiled(go.transform, "Visual", c.sq, new Vector2(0f, -0.45f), new Vector2(w, 0.4f), 2);
            flat.color = LamaCor;
            return;
        }
        Animate(Tiled(go.transform, "Visual", frames[0], new Vector2(-w * 0.5f, -0.5f), new Vector2(w, 1f), 2), frames, 5f);
        Sprite[] ends = ArtSetup.Frames("poca_lama_pontas");
        if (ends.Length < 2) return;
        Tiled(go.transform, "PontaEsq", ends[0], new Vector2(-w * 0.5f - 0.25f, -0.5f), new Vector2(0.5f, 1f), 2);
        Tiled(go.transform, "PontaDir", ends[1], new Vector2(w * 0.5f + 0.25f, -0.5f), new Vector2(0.5f, 1f), 2);
    }

    static void PuddleArt(GameObject go, string sheet, float width, float fps)
    {
        Sprite[] frames = ArtSetup.Frames(sheet);
        if (frames.Length == 0) return;
        Object.DestroyImmediate(go.GetComponent<SpriteRenderer>());
        go.transform.localScale = Vector3.one;
        go.GetComponent<BoxCollider2D>().size = new Vector2(width, 0.9f);
        SpriteRenderer sr = Tiled(go.transform, "Visual", frames[0], new Vector2(0f, 0.05f), new Vector2(width, 1f), 2);
        Animate(sr, frames, fps);
    }

    static void Animate(SpriteRenderer sr, Sprite[] frames, float fps)
    {
        var so = new SerializedObject(sr.gameObject.AddComponent<SpriteFlipbook>());
        SerializedProperty list = so.FindProperty("frames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("fps").floatValue = fps;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Neighbours never share a height: two level blocks side by side catch the corner of her box.
    static readonly float[] ChaseHeights = { 0f, 1.5f, 3f, 1.5f, 0f, 2f, 0.5f, 1f };
    const float ChaseItemHeight = 2.8f;

    // No item is required: water is at most 3.5 blocks wide, and items sit high for whoever jumps.
    static float ChaseCourse(Ctx c, float x, int segments, float water, bool checkpoints, out float endTop)
    {
        float h = 0f;
        for (int i = 0; i < segments; i++)
        {
            h = ChaseHeights[(i + 1) % ChaseHeights.Length];
            float w = 13f + (i % 3) * 3f;
            if (i == segments - 1) w += 3f;
            bool wide = i % 6 == 5 && i < segments - 1;              // Never on the drain piece: she would be caught as he comes out.
            float p = wide ? 4f : i % 2 == 1 ? 3f : water;
            float a = Mathf.Max(6f, Mathf.Floor((w - p) * 0.5f));   // Room to land after the step.
            float s = x + a + p;
            bool spikes = !wide && i % 2 == 1 && i < segments - 2;
            if (spikes) w = Mathf.Max(w, a + p + 9f);
            Ground(c, x, x + a, h);
            Puddle(c, x + a, s, h, wide || i % 2 == 1);
            Ground(c, s, x + w, h);

            // No checkpoint on the first piece: past the trigger, the villain would appear where she respawns instead of the
            // drain.
            if (i % 4 == 0 && i > 0 && checkpoints)
            {
                Checkpoint(c, x + 1.5f, h);
                Chase(c, x + 4f, h);
            }
            if (i % 3 == 0) Firefly(c, x + 3f, h + 0.6f);
            if (i == 5) Item(c, c.galoshes, x + a - 1.2f, h + ChaseItemHeight);
            if (spikes) Spikes(c, s + 3.5f, h);
            if (i % 6 == 2 && i < segments - 2) Bat(c, x + w * 0.5f, h + 3.5f);
            if (i % 6 == 1 && i < segments - 2) Item(c, c.marbles, x + 4.8f, h + ChaseItemHeight);
            x += w;
        }
        endTop = h;
        return x;
    }

    static float Level1(Ctx c, LevelConfig cfg)
    {
        Ground(c, -1f, 14f, 0f);
        Firefly(c, 6f, 0.6f);
        Puddle(c, 14f, 17f, 0f);
        Ground(c, 17f, 22f, 0f);
        Checkpoint(c, 18.5f, 0f);
        Ground(c, 22f, 33f, 1.5f);
        Slug(c, 28.5f, 1.5f);
        Plat(c, 35f, 39f, 3.5f);
        Firefly(c, 37f, 4.1f);
        Plat(c, 41f, 44f, 5.5f);
        Item(c, c.springs, 42.5f, 6.1f);
        Ground(c, 33f, 46f, 0f);
        Frogs(c, "Fase1");
        Puddle(c, 46f, 49f, 0f, true);
        Ground(c, 49f, 55f, 0f);
        Ground(c, 55f, 62f, 2f);
        Firefly(c, 58f, 2.6f);
        Ground(c, 62f, 71.5f, 3.5f);
        Spikes(c, 66f, 3.5f);
        Puddle(c, 71.5f, 75f, 3.5f);
        Ground(c, 75f, 81f, 3.5f);
        Plat(c, 77f, 79.5f, 5.5f);
        Item(c, c.galoshes, 78.3f, 6.1f);
        Puddle(c, 81f, 86f, 3.5f, true);
        Ground(c, 86f, 91f, 3.5f);
        Ground(c, 91f, 103f, 1.5f);
        Checkpoint(c, 92.5f, 1.5f);
        Plat(c, 93f, 96f, 5.5f);
        Plat(c, 98f, 101f, 7.5f);
        Item(c, c.cookie, 99.5f, 8.1f);
        Plat(c, 104f, 107f, 3.5f);
        Firefly(c, 105.5f, 4.1f);
        Ground(c, 103f, 112.5f, 0f);
        Slug(c, 108f, 0f);
        Puddle(c, 112.5f, 116f, 0f);
        Ground(c, 116f, 122f, 0f);
        Slug(c, 119f, 0f);
        Ground(c, 122f, 134f, 1f);
        Firefly(c, 125f, 1.6f);
        Exit(c, cfg, 131f, 1f);
        return 134f;
    }

    static float Level2(Ctx c, LevelConfig cfg)
    {
        Ground(c, -1f, 9f, 0f);
        Firefly(c, 5f, 0.6f);
        Plat(c, 4f, 6.5f, 2f);
        Plat(c, 0f, 1.5f, 4f);
        Item(c, c.springs, 0.8f, 4.6f);
        Puddle(c, 9f, 12.5f, 0f);
        Ground(c, 12.5f, 22f, 0f);
        Spikes(c, 16f, 0f);
        Ground(c, 22f, 26f, 1.5f);
        Ground(c, 26f, 39f, 0f);
        Plat(c, 27f, 31f, 3.5f);
        Firefly(c, 29f, 4.1f);
        Plat(c, 33f, 35f, 5.5f);
        Item(c, c.spinner, 34f, 6.1f);
        Bat(c, 33f, 4f);
        Ladder(c, 38.6f, 0f, 5f);
        Ground(c, 39f, 49f, 4f);
        Firefly(c, 43f, 4.6f);
        Bat(c, 45f, 7.5f);
        Puddle(c, 49f, 52f, 4f, true);
        Ground(c, 52f, 59f, 4f);
        Plat(c, 53f, 57f, 6.5f);
        Firefly(c, 55f, 7.1f);
        Plat(c, 59f, 61.5f, 8.5f);
        Item(c, c.cookie, 60.2f, 9.1f);
        Ground(c, 59f, 74.5f, 0f);
        Checkpoint(c, 63f, 0f);
        Slug(c, 68f, 0f);
        Lake(c, 74.5f, 0f, 1);                          // A single lily pad teaches the mechanic first.
        Ground(c, 82.5f, 90.5f, 0f);
        Frogs(c, "Fase2");
        Ground(c, 90.5f, 98.5f, 1.5f);
        Spikes(c, 94.5f, 1.5f);
        Ground(c, 98.5f, 104f, 0f);
        Checkpoint(c, 100.2f, 0f);                      // Falling in the big lake must not send her back to the start.
        Lake(c, 104f, 0f, 3);
        Firefly(c, 113.5f, 1.9f);
        Ground(c, 123f, 131f, 0f);
        Checkpoint(c, 125.2f, 0f);
        Chase(c, 127.2f, 0f);
        float end = ChaseCourse(c, 131f, 13, 3f, true, out float top);
        Exit(c, cfg, end - 3f, top);
        return end;
    }

    static float Level3(Ctx c, LevelConfig cfg)
    {
        Ground(c, -1f, 14f, 0f);
        Firefly(c, 5f, 0.6f);
        Plat(c, 7.5f, 10f, 2f);
        Plat(c, 12f, 14f, 4f);
        Item(c, c.spinner, 13f, 4.6f);
        Puddle(c, 14f, 17.5f, 0f);
        Ground(c, 17.5f, 20f, 0f);
        Ground(c, 20f, 24f, 1.5f);
        Ground(c, 24f, 50f, 0f);
        Spikes(c, 28.5f, 0f);                          // She hits her head here, so she must glide through or go over.
        Spikes(c, 36.5f, 0f);                          // Gaps between platforms stay clear because she can fall there.
        Plat(c, 25f, 32f, 3.5f);
        Plat(c, 35f, 42f, 3.5f);
        Plat(c, 45f, 48f, 3.5f);
        Firefly(c, 29f, 4.1f);
        Plat(c, 38f, 40f, 5.5f);
        Item(c, c.springs, 39f, 6.1f);
        Firefly(c, 46.5f, 4.1f);
        Puddle(c, 50f, 53f, 0f, true);
        Ground(c, 53f, 57f, 0f);
        Ladder(c, 56.6f, 0f, 6f);
        Ground(c, 57f, 67f, 5f);
        Plat(c, 62f, 64.5f, 7f);
        Item(c, c.galoshes, 63.3f, 7.6f);
        Puddle(c, 67f, 72f, 5f, true);
        Ground(c, 72f, 76f, 5f);
        Firefly(c, 73.5f, 5.6f);
        Plat(c, 78f, 80.5f, 7f);
        Item(c, c.cookie, 79.3f, 7.6f);
        Bat(c, 69f, 8.5f);
        Ground(c, 76f, 86f, 0f);
        Frogs(c, "Fase3");
        Slug(c, 84f, 0f);
        Puddle(c, 86f, 89.5f, 0f);
        Ground(c, 89.5f, 99f, 0f);
        Checkpoint(c, 92.5f, 0f);
        Chase(c, 94.2f, 0f);
        float end = ChaseCourse(c, 99f, 19, 3.5f, true, out float top);
        float home = end + 24f;                        // Flat ground as wide as the screen: the villain runs away on it in the ending.
        Ground(c, end, home, top);
        Exit(c, cfg, home - HouseToEdge - LampToDoor, top, true);
        ClearDecorations(c, home - HouseToEdge - 5.5f, home, top);
        return home;
    }

    // Extends past both ends so the level does not look like it floats.
    static void ExtendEdges(Ctx c, float start, float end)
    {
        float left = 0f, right = 0f;
        foreach (var g in c.grounds)
        {
            if (Mathf.Approximately(g.x0, start)) left = g.top;
            if (Mathf.Approximately(g.x1, end)) right = g.top;
        }
        Ground(c, start - EdgeMargin, start, left);
        Ground(c, end, end + EdgeMargin, right);
    }

    delegate float Layout(Ctx c, LevelConfig cfg);

    static void BuildLevel(string name, LevelConfig cfg, Layout layout)
    {
        string path = $"{SceneFolder}/{name}.unity";
        AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", path);
        var scene = EditorSceneManager.OpenScene(path);
        cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>($"{LevelFolder}/{name}.asset");   // Reloaded: the reference made before the scene change may have been discarded.

        var c = new Ctx
        {
            sq = MovimentoSetup.EnsureSquareSprite(),
            mat = MovimentoSetup.EnsureMaterial(),
            ground = LayerMask.NameToLayer("Ground"),
            hazard = LayerMask.NameToLayer("Hazard"),
            collectible = LayerMask.NameToLayer("Collectible"),
            root = new GameObject("Fase").transform
        };
        c.firefly = SistemasSetup.EnsureData("Vagalume", PowerUpKind.Firefly, 1f, 0f, c.sq);
        c.cookie = SistemasSetup.EnsureData("Biscoito", PowerUpKind.Cookie, 1f, 0f, c.sq);
        c.spinner = SistemasSetup.EnsureData("PiaoDeCorda", PowerUpKind.Spinner, 1.4f, SpinnerSeconds, c.sq);
        c.springs = SistemasSetup.EnsureData("BotasDeMola", PowerUpKind.Springs, 1.2f, SpringsSeconds, c.sq);
        c.marbles = SistemasSetup.EnsureData("BolinhasDeGude", PowerUpKind.Marbles, 0.7f, 2f, c.sq);
        c.galoshes = SistemasSetup.EnsureData("Galocha", PowerUpKind.Galoshes, 1f, GaloshesSeconds, c.sq);
        SetIcon(c.cookie, "biscoito"); SetIcon(c.spinner, "piao_corda"); SetIcon(c.springs, "botas_mola");
        SetIcon(c.marbles, "bolinhas_gude"); SetIcon(c.firefly, "vagalume"); SetIcon(c.galoshes, "galocha");

        FeedbackSetup.MakeGameManager();

        c.player = MovimentoSetup.CreatePlayer(c.sq, c.mat, c.ground);
        c.player.transform.position = new Vector3(2f, 0.45f, 0f);
        c.player.GetComponent<Rigidbody2D>().position = new Vector2(2f, 0.45f);
        c.player.transform.SetParent(null);
        if (ArtSetup.Available)
        {
            Transform vis = c.player.transform.Find("Sprite");
            vis.localScale = Vector3.one;
            vis.localPosition = new Vector3(0f, -0.45f, 0f);
            var psr = vis.GetComponent<SpriteRenderer>();
            psr.sprite = ArtSetup.One("bren_parado");
            psr.color = Color.white;
            var pso = new SerializedObject(c.player);
            pso.FindProperty("animator").objectReferenceValue = AddAnimator(vis.gameObject, "bren");
            pso.ApplyModifiedPropertiesWithoutUndo();
        }

        bool hasChase = name != "Fase1";
        if (hasChase)
        {
            var villain = new GameObject("Vilao");
            villain.layer = LayerMask.NameToLayer("Villain");
            villain.transform.position = new Vector3(0f, 0.45f, 0f);
            bool art = ArtSetup.Available;
            var visualGo = art ? new GameObject("Sprite") : villain;
            if (art)
            {
                visualGo.transform.SetParent(villain.transform, false);
                visualGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            }
            else villain.transform.localScale = new Vector3(0.6f, 0.9f, 1f);
            var vsr = visualGo.AddComponent<SpriteRenderer>();
            vsr.sprite = art ? ArtSetup.One("vilao_parado") : c.sq;
            vsr.color = art ? Color.white : new Color(0.1f, 0.05f, 0.15f);
            vsr.sortingOrder = 4;
            c.stalker = villain.AddComponent<ShadowStalker>();
            var sso = new SerializedObject(c.stalker);
            sso.FindProperty("player").objectReferenceValue = c.player;
            sso.FindProperty("sprite").objectReferenceValue = vsr;
            if (art) sso.FindProperty("animator").objectReferenceValue = AddAnimator(visualGo, "vilao");
            sso.ApplyModifiedPropertiesWithoutUndo();
            villain.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var vbox = villain.AddComponent<BoxCollider2D>();
            vbox.isTrigger = true;
            // The collider grows up from the feet because the sprite is taller than hers.
            if (art) { vbox.size = new Vector2(0.6f, 2.6f); vbox.offset = new Vector2(0f, -0.45f + 1.3f); }
        }

        float end = layout(c, cfg);
        float start = c.minX, edge = exitComp.transform.position.x + exitToEdge;
        ExtendEdges(c, start, end);
        JoinGrounds(c);
        BuildSplashes();

        Wall(c, "ParedeEsq", start - 0.5f, 0f, 30f);
        float width = end - start + 40f;
        GameObject fall = SistemasSetup.MakeHazard("ZonaDeQueda", c.sq, c.hazard, new Vector2((end + start) * 0.5f, -12f),
            new Vector2(width, 2f), new Color(0.8f, 0.2f, 0.3f, 0.2f), true);
        if (ArtSetup.Available) fall.GetComponent<SpriteRenderer>().enabled = false;

        ChaseTrigger[] triggers = c.triggers.ToArray();
        var (health, receiver) = SistemasSetup.WirePlayer(c.player, c.stalker, triggers, c.marbles);

        GameObject hud = SistemasSetup.BuildHud(c.sq, receiver, c.stalker);
        TutorialSetup.Build(hud.transform, c.player, name);   // Before pause and death screens, so they stay on top.
        BuildDeathScreen(hud.transform, health, BuildPause(hud.transform), BuildCatchScene(c));

        var lc = new GameObject("LevelController").AddComponent<LevelController>();
        var lso = new SerializedObject(lc);
        lso.FindProperty("config").objectReferenceValue = cfg;
        lso.FindProperty("health").objectReferenceValue = health;
        lso.FindProperty("stalker").objectReferenceValue = c.stalker;
        lso.ApplyModifiedPropertiesWithoutUndo();

        foreach (Collectible item in Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (item.Data != null && item.Data.Kind == PowerUpKind.Firefly) fireflyTotal++;

        AddCamera(c, start, edge);
        AddAtmosphere(c, name);
        FeedbackSetup.Build(c.player, health, receiver, c.stalker, exitComp, hud.transform);
        AddEventSystem();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Cena criada: {path} (comprimento {end - start:F0})");
    }


    static void SetIcon(PowerUpData data, string sheet)
    {
        Sprite s = ArtSetup.One(sheet);
        if (s == null || data.Icon == s) return;
        var so = new SerializedObject(data);
        so.FindProperty("icon").objectReferenceValue = s;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static Animator AddAnimator(GameObject go, string who)
    {
        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ArtSetup.Controller(who);
        return anim;
    }

    static void AddAtmosphere(Ctx c, string level)
    {
        if (!ArtSetup.Available) return;
        Camera main = Camera.main;

        if (!AddBackdrop(main, level)) Debug.LogError($"{level}: falta o fundo da fase.");
        else if (level == "Fase2") AddSpirits(c.player.transform);

        Light2D global = null;   // The base scene already has a global light, so it is reused.
        foreach (Light2D l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) global = l;
        if (global == null) global = new GameObject("LuzGlobal").AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.color = new Color(0.72f, 0.8f, 1f);
        global.intensity = 0.85f;

        var warm = new GameObject("LuzDaBren");
        warm.transform.SetParent(c.player.transform, false);
        warm.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        var pl = warm.AddComponent<Light2D>();
        pl.lightType = Light2D.LightType.Point;
        if (ending != null)
        {
            var end = new SerializedObject(ending);
            end.FindProperty("playerLight").objectReferenceValue = pl;
            end.ApplyModifiedPropertiesWithoutUndo();
        }
        pl.color = new Color(1f, 0.82f, 0.5f);
        pl.intensity = 0.7f;
        pl.pointLightInnerRadius = 0.5f;
        pl.pointLightOuterRadius = 5f;

        MakeRain(main, false, level == "Fase3" ? 30f : 110f);
    }

    static bool AddBackdrop(Camera main, string level)
    {
        string set = "fundo" + level.Substring(level.Length - 1) + "_";
        if (ArtSetup.Backdrop(set + "ceu") == null) return false;
        Color top = ArtSetup.BackdropTopColor(set + "copas");
        main.backgroundColor = new Color(top.r * 0.612f, top.g * 0.68f, top.b * 0.85f, 1f);
        var root = new GameObject("FundoDaFase").transform;
        if (level == "Fase3") { AddForestToHome(root, top); return true; }
        foreach ((string sheet, float factor, int order) in new[] { ("ceu", 0.05f, -30), ("longe", 0.2f, -25), ("medio", 0.4f, -20), ("copas", 0.5f, -12) })
            BackdropLayer(root, set + sheet, factor, order, true, 0f, BackdropHeight);
        if (ArtSetup.Backdrop(set + "balanco") != null) BackdropLayer(root, set + "balanco", 0.4f, -22, false, SwingX, BackdropHeight + SwingTop);
        return true;
    }

    // Everything in the field stays behind the woods because the woods fade out over it.
    static void AddForestToHome(Transform root, Color top)
    {
        SpriteRenderer Layer(string sheet, float factor, int order) => BackdropLayer(root, "fundo3_" + sheet, factor, order, true, 0f, BackdropHeight);
        SpriteRenderer Piece(string sheet, float x, float y, int repeat, int order) =>
            BackdropLayer(root, "fundo3_" + sheet, 0.4f, order, false, (x - 320f) / 16f + 40f * repeat, BackdropHeight + (180f - y) / 16f);

        SpriteRenderer swing = Piece("balanco", 534f, 114f, 3, -26);
        swing.gameObject.AddComponent<SwingSway>();
        var so = new SerializedObject(root.gameObject.AddComponent<BackdropBlend>());
        SetRenderers(so, "always", Layer("ceu", 0.05f, -30), Layer("copas", 0.5f, -12));
        SetRenderers(so, "field", Layer("campo_longe", 0.2f, -29), Layer("campo_medio", 0.4f, -28),
            Piece("ponte", 176f, 212f, 2, -27), Piece("arvore_balanco", 411f, 212f, 3, -27), swing);
        SetRenderers(so, "forest", Layer("longe", 0.2f, -25), Layer("medio", 0.4f, -20), Piece("poco", 308f, 212f, 0, -19));
        so.FindProperty("startTint").colorValue = new Color(0.76f, 0.82f, 0.88f);
        so.FindProperty("middleTint").colorValue = new Color(0.9f, 0.92f, 0.95f);
        so.FindProperty("skyTop").colorValue = new Color(top.r * 0.612f, top.g * 0.68f, top.b * 0.85f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetRenderers(SerializedObject so, string field, params SpriteRenderer[] list)
    {
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
    }

    const float BackdropHeight = 1.75f;
    const float SwingX = (296f - 320f) / 16f, SwingTop = (180f - 89f) / 16f;

    // Matches the painted trunks and keeps each spirit mostly hidden: do not move them away here.
    static readonly (int spirit, float x, float y, int side)[] SpiritSpots =
    {
        (0, 113f, 186f, -1), (1, 218f, 192f, 1), (4, 243f, 183f, -1), (3, 353f, 189f, -1),
        (2, 442f, 190f, 1), (0, 598f, 186f, -1), (5, 81f, 158f, 0), (5, 476f, 164f, 0),
    };
    // Never the same combination twice, so the repetition is not noticed.
    static readonly int[][] SpiritsPerRepeat = { new[] { 1, 3, 7 }, new[] { 0, 2, 4 }, new[] { 6, 1, 5 }, new[] { 3, 4, 7 } };

    static void AddSpirits(Transform player)
    {
        Transform root = GameObject.Find("FundoDaFase").transform;
        for (int k = 0; k < SpiritsPerRepeat.Length; k++)
            foreach (int i in SpiritsPerRepeat[k])
            {
                var spot = SpiritSpots[i];
                Sprite[] frames = ArtSetup.Spirit(spot.spirit);
                if (frames.Length < ArtSetup.SpiritFrames) { Debug.LogError("Fase 2: falta a folha dos espíritos."); return; }
                var go = new GameObject($"Espirito_{k}_{i}");
                go.transform.SetParent(root);
                float height = BackdropHeight + (180f - spot.y) / 16f;
                go.transform.position = new Vector3((spot.x - 320f) / 16f + 40f * k, height, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sortingOrder = spot.side == 0 ? -18 : -22;
                var layer = new SerializedObject(go.AddComponent<ParallaxLayer>());
                layer.FindProperty("factor").floatValue = 0.4f;
                layer.FindProperty("height").floatValue = height;
                layer.FindProperty("repeats").boolValue = false;
                layer.ApplyModifiedPropertiesWithoutUndo();
                var so = new SerializedObject(go.AddComponent<SpiritPeek>());
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("hideX").floatValue = spot.side * 0.9f;
                SetSprites(so.FindProperty("frames"), frames);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
    }

    static SpriteRenderer BackdropLayer(Transform root, string sheet, float factor, int order, bool repeats, float x, float height)
    {
        var go = new GameObject(sheet);
        go.transform.SetParent(root);
        go.transform.position = new Vector3(x, height, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArtSetup.Backdrop(sheet);
        sr.sortingOrder = order;
        if (repeats)
        {
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(120f, sr.sprite.bounds.size.y);
        }
        var so = new SerializedObject(go.AddComponent<ParallaxLayer>());
        so.FindProperty("factor").floatValue = factor;
        so.FindProperty("height").floatValue = height;
        so.FindProperty("repeats").boolValue = repeats;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (sr.sprite == null) Debug.LogError($"Fundo: falta a imagem {sheet}.");
        return sr;
    }

    static void MakeRain(Camera main, bool alreadyFalling = false, float drops = 110f)
    {
        var rain = new GameObject("Chuva");
        rain.transform.SetParent(main.transform, false);
        rain.transform.localPosition = new Vector3(0f, 9f, 10f);
        var ps = rain.AddComponent<ParticleSystem>();
        var psr = rain.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.velocityScale = 0.04f;
        psr.lengthScale = 3f;
        psr.sortingOrder = 20;
        ParticleSystem.MainModule m = ps.main;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.startLifetime = 1.4f;
        m.startSpeed = 0f;
        m.startSize = 0.06f;
        m.startColor = new Color(0.8f, 0.9f, 1f, 0.6f);
        m.maxParticles = 160;
        m.prewarm = alreadyFalling;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = drops;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(CameraSetup.RainWidth, 0.1f, 1f);
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(-1.5f);
        v.y = new ParticleSystem.MinMaxCurve(-13f);
        v.z = new ParticleSystem.MinMaxCurve(0f);
    }

    static void AddCamera(Ctx c, float minX, float maxX)
    {
        Camera main = Camera.main;
        if (main == null) { Debug.LogError("A cena base não tem Main Camera."); return; }
        if (main.GetComponent<CinemachineBrain>() == null) main.gameObject.AddComponent<CinemachineBrain>();

        var camGo = new GameObject("CinemachineCamera");
        camGo.transform.position = new Vector3(2f, 0.45f, -10f);
        var cm = camGo.AddComponent<CinemachineCamera>();
        cm.Follow = c.player.transform;
        LensSettings lens = cm.Lens;
        lens.OrthographicSize = CameraSetup.OrthoSize;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        cm.Lens = lens;
        var composer = camGo.AddComponent<CinemachinePositionComposer>();
        camGo.AddComponent<CinemachinePixelPerfect>();   // Only here, never on the Main Camera.
        var bounds = new SerializedObject(camGo.AddComponent<LevelBoundsCamera>());
        bounds.FindProperty("minX").floatValue = minX;
        bounds.FindProperty("maxX").floatValue = maxX;
        bounds.ApplyModifiedPropertiesWithoutUndo();

        if (c.stalker != null)
        {
            var cc = camGo.AddComponent<ChaseCamera>();
            var so = new SerializedObject(cc);
            so.FindProperty("stalker").objectReferenceValue = c.stalker;
            so.FindProperty("composer").objectReferenceValue = composer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void AddEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        var module = go.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    static readonly Rect Tela = InterfaceSetup.Screen;

    static PauseMenu BuildPause(Transform hudCanvas)
    {
        GameObject panel = InterfaceSetup.Dim(hudCanvas, "PainelDePausa", 0.6f);
        Transform p = panel.transform;
        InterfaceSetup.Picture(p, Tela, "Painel", InterfaceSetup.Art("ui_painel"), new Rect(140f, 42f, 200f, 188f), InterfaceSetup.Middle);
        InterfaceSetup.Label(p, Tela, "Titulo", "Pausado", 140f, 68f, 200f, TextAnchor.UpperCenter, InterfaceSetup.Yellow, InterfaceSetup.Middle);
        Button resume = InterfaceSetup.TextButton(p, "Continuar", "Continuar", new Rect(172f, 88f, 136f, 22f));
        Button menu = InterfaceSetup.TextButton(p, "VoltarAoMenu", "Voltar ao menu", new Rect(172f, 118f, 136f, 22f));
        InterfaceSetup.VolumeBar(p, new Rect(172f, 148f, 136f, 22f), 7f);
        InterfaceSetup.SoundIcons(panel, new Vector2(204f, 182f), new Vector2(250f, 182f), InterfaceSetup.Middle);

        var pm = hudCanvas.gameObject.AddComponent<PauseMenu>();
        var so = new SerializedObject(pm);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("resumeButton").objectReferenceValue = resume;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.ApplyModifiedPropertiesWithoutUndo();
        return pm;
    }

    const float CatchPlayerOffset = 1f;

    static CatchScene BuildCatchScene(Ctx c)
    {
        Sprite[] frames = ArtSetup.Frames("captura");
        if (c.stalker == null || frames.Length == 0) return null;
        var go = new GameObject("CenaDaCaptura");
        go.AddComponent<SpriteRenderer>().sortingOrder = 6;
        var so = new SerializedObject(go.AddComponent<CatchScene>());
        so.FindProperty("player").objectReferenceValue = c.player;
        so.FindProperty("playerSprite").objectReferenceValue = new SerializedObject(c.player).FindProperty("sprite").objectReferenceValue;
        so.FindProperty("stalker").objectReferenceValue = c.stalker;
        so.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
        so.FindProperty("playerOffset").floatValue = CatchPlayerOffset;
        SerializedProperty list = so.FindProperty("frames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return go.GetComponent<CatchScene>();
    }

    static void BuildDeathScreen(Transform hudCanvas, PlayerHealth health, PauseMenu pause, CatchScene catchScene)
    {
        GameObject panel = InterfaceSetup.Dim(hudCanvas, "PainelDeMorte", 0.88f);
        Transform p = panel.transform;
        Vector2 mid = InterfaceSetup.Middle;
        var group = panel.AddComponent<CanvasGroup>();
        Text title = InterfaceSetup.Label(p, Tela, "TituloDaMorte", "Não foi dessa vez", 140f, 74f, 200f, TextAnchor.UpperCenter, InterfaceSetup.Normal, mid);
        InterfaceSetup.Picture(p, Tela, "GotaEsquerda", InterfaceSetup.Art("ui_gota"), new Rect(168f, 73f, 7f, 9f), mid);
        InterfaceSetup.Picture(p, Tela, "GotaDireita", InterfaceSetup.Art("ui_gota"), new Rect(306f, 73f, 7f, 9f), mid);
        Text lives = InterfaceSetup.Label(p, Tela, "VidasRestantes", "", 140f, 98f, 200f, TextAnchor.UpperCenter, InterfaceSetup.Normal, mid);
        var lostArt = new Rect(208f, 96f, 64f, 16f);
        Transform lost = InterfaceSetup.Place(p, Tela, "BotasPerdidas", lostArt, mid);
        for (int i = 0; i < PlayerStats.MaxLives; i++)
            InterfaceSetup.Picture(lost, lostArt, "Bota" + (i + 1), InterfaceSetup.Art("ui_bota_perdida"), new Rect(208f + i * 24f, 96f, 16f, 16f), InterfaceSetup.TopLeft);
        Button retry = InterfaceSetup.TextButton(p, "VoltarAoCheckpoint", "Voltar ao checkpoint", new Rect(154f, 126f, 172f, 22f));
        Button menu = InterfaceSetup.TextButton(p, "MenuPrincipal", "Menu principal", new Rect(154f, 156f, 172f, 22f));

        var ds = hudCanvas.gameObject.AddComponent<DeathScreen>();
        var so = new SerializedObject(ds);
        so.FindProperty("health").objectReferenceValue = health;
        so.FindProperty("panel").objectReferenceValue = group;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("livesText").objectReferenceValue = lives;
        so.FindProperty("lostLives").objectReferenceValue = lost.gameObject;
        so.FindProperty("retryLabel").objectReferenceValue = retry.GetComponentInChildren<Text>();
        so.FindProperty("retryButton").objectReferenceValue = retry;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.FindProperty("catchScene").objectReferenceValue = catchScene;
        so.ApplyModifiedPropertiesWithoutUndo();

        var pso = new SerializedObject(pause);
        pso.FindProperty("deathScreen").objectReferenceValue = ds;
        pso.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildMenu()
    {
        string path = $"{SceneFolder}/Menu.unity";
        AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", path);
        var scene = EditorSceneManager.OpenScene(path);
        FeedbackSetup.MakeGameManager();

        InterfaceSetup.MenuScenery(true);
        MakeRain(Camera.main, true);
        GameObject canvas = InterfaceSetup.MakeCanvas("Menu");
        InterfaceSetup.Logo(canvas.transform);
        Button play = InterfaceSetup.TextButton(canvas.transform, "Jogar", "Jogar", new Rect(185f, 146f, 110f, 22f));
        Button quit = InterfaceSetup.TextButton(canvas.transform, "Sair", "Sair", new Rect(185f, 176f, 110f, 22f));
        InterfaceSetup.VolumeBar(canvas.transform, new Rect(185f, 206f, 110f, 22f), 5f);
        InterfaceSetup.SoundIcons(canvas, new Vector2(414f, 6f), new Vector2(446f, 6f), InterfaceSetup.TopRight);

        var mc = canvas.AddComponent<MenuController>();
        var so = new SerializedObject(mc);
        so.FindProperty("playButton").objectReferenceValue = play;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddEventSystem();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void BuildEnd()
    {
        string path = $"{SceneFolder}/Fim.unity";
        AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", path);
        var scene = EditorSceneManager.OpenScene(path);
        FeedbackSetup.MakeGameManager();

        InterfaceSetup.MenuScenery(false);
        MakeRain(Camera.main, true);
        GameObject canvas = InterfaceSetup.MakeCanvas("TelaFinal");
        Transform t = canvas.transform;
        Vector2 mid = InterfaceSetup.Middle;
        InterfaceSetup.Dim(t, "Escurecido", 0.6f);
        InterfaceSetup.Picture(t, Tela, "Painel", InterfaceSetup.Art("ui_painel"), new Rect(80f, 24f, 320f, 222f), mid);
        Text title = InterfaceSetup.Label(t, Tela, "Titulo", "Os vaga-lumes voltaram para casa", 90f, 52f, 300f, TextAnchor.UpperCenter, InterfaceSetup.Yellow, mid);
        Text note = InterfaceSetup.Label(t, Tela, "Observacao", "", 90f, 157f, 300f, TextAnchor.UpperCenter, InterfaceSetup.Normal, mid);
        Button again = InterfaceSetup.TextButton(t, "JogarDeNovo", "Jogar de novo", new Rect(164f, 176f, 152f, 22f));
        Button menu = InterfaceSetup.TextButton(t, "Menu", "Voltar ao menu", new Rect(164f, 204f, 152f, 22f));

        var ec = canvas.AddComponent<EndScreenController>();
        var so = new SerializedObject(ec);
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("note").objectReferenceValue = note;
        so.FindProperty("againButton").objectReferenceValue = again;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.FindProperty("starOn").objectReferenceValue = InterfaceSetup.Art("ui_estrela");
        so.FindProperty("starOff").objectReferenceValue = InterfaceSetup.Art("ui_estrela_apagada");
        so.FindProperty("goodGrade").colorValue = InterfaceSetup.Yellow;
        so.FindProperty("plainGrade").colorValue = InterfaceSetup.Normal;
        so.FindProperty("totalFireflies").intValue = fireflyTotal;
        so.FindProperty("referenceSeconds").floatValue = ReferenceSeconds;
        ResultRow(t, so, "Tempo", "Tempo", "time", 80f);
        ResultRow(t, so, "VagaLumes", "Vaga-lumes", "fireflies", 116f);
        so.ApplyModifiedPropertiesWithoutUndo();

        AddEventSystem();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ResultRow(Transform canvas, SerializedObject so, string name, string label, string field, float y)
    {
        Vector2 mid = InterfaceSetup.Middle;
        InterfaceSetup.Picture(canvas, Tela, name + "Placa", InterfaceSetup.Art("ui_placa"), new Rect(102f, y, 276f, 30f), mid);
        InterfaceSetup.Label(canvas, Tela, name + "Rotulo", label, 114f, y + 12f, 90f, TextAnchor.UpperLeft, InterfaceSetup.Normal, mid);
        so.FindProperty(field + "Text").objectReferenceValue =
            InterfaceSetup.Label(canvas, Tela, name + "Valor", "", 210f, y + 12f, 50f, TextAnchor.UpperLeft, InterfaceSetup.Normal, mid);
        SerializedProperty stars = so.FindProperty(field + "Stars");
        stars.arraySize = ResultGrades.MaxStars;
        for (int i = 0; i < ResultGrades.MaxStars; i++)
            stars.GetArrayElementAtIndex(i).objectReferenceValue =
                InterfaceSetup.Picture(canvas, Tela, name + "Estrela" + (i + 1), InterfaceSetup.Art("ui_estrela_apagada"), new Rect(262f + i * 20f, y + 7f, 16f, 16f), mid);
        InterfaceSetup.Picture(canvas, Tela, name + "Selo", InterfaceSetup.Art("ui_botao"), new Rect(338f, y + 3f, 26f, 24f), mid);
        so.FindProperty(field + "Grade").objectReferenceValue =
            InterfaceSetup.Label(canvas, Tela, name + "Nota", "", 338f, y + 12f, 26f, TextAnchor.UpperCenter, InterfaceSetup.Normal, mid);
    }
}

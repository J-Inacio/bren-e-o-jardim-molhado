using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SistemasSetup
{
    const string DataFolder = "Assets/_Project/Data/PowerUps";

    public static void Populate(Sprite square, PlayerController player, ShadowStalker stalker, ChaseTrigger trigger)
    {
        int hazardLayer = LayerMask.NameToLayer("Hazard");
        int collectibleLayer = LayerMask.NameToLayer("Collectible");

        var gmGo = new GameObject("GameManager");
        gmGo.AddComponent<GameManager>();

        PowerUpData firefly = EnsureData("Vagalume", PowerUpKind.Firefly, 1f, 0f, square);
        PowerUpData cookie = EnsureData("Biscoito", PowerUpKind.Cookie, 1f, 0f, square);
        PowerUpData spinner = EnsureData("PiaoDeCorda", PowerUpKind.Spinner, 1.4f, FaseSetup.SpinnerSeconds, square);
        PowerUpData springs = EnsureData("BotasDeMola", PowerUpKind.Springs, 1.2f, FaseSetup.SpringsSeconds, square);
        PowerUpData marbles = EnsureData("BolinhasDeGude", PowerUpKind.Marbles, 0.7f, 2f, square);

        player.GetComponent<Rigidbody2D>().position = new Vector2(-8f, -3.55f);
        player.transform.position = new Vector3(-8f, -3.55f, 0f);
        SpriteRenderer playerSprite = player.GetComponentInChildren<SpriteRenderer>();
        var health = player.gameObject.AddComponent<PlayerHealth>();
        var hso = new SerializedObject(health);
        hso.FindProperty("sprite").objectReferenceValue = playerSprite;
        hso.FindProperty("stalker").objectReferenceValue = stalker;
        SerializedProperty triggers = hso.FindProperty("chaseTriggers");
        triggers.arraySize = 1;
        triggers.GetArrayElementAtIndex(0).objectReferenceValue = trigger;
        hso.ApplyModifiedPropertiesWithoutUndo();

        var receiver = player.gameObject.AddComponent<PowerUpReceiver>();
        var rso = new SerializedObject(receiver);
        rso.FindProperty("health").objectReferenceValue = health;
        rso.FindProperty("marblesData").objectReferenceValue = marbles;
        rso.ApplyModifiedPropertiesWithoutUndo();

        // Needs a kinematic body so the marbles can detect him.
        stalker.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        stalker.gameObject.AddComponent<BoxCollider2D>().isTrigger = true;

        var cp = new GameObject("Checkpoint");
        cp.transform.position = new Vector3(2.6f, -2.5f, 0f);
        var cpBox = cp.AddComponent<BoxCollider2D>();
        cpBox.isTrigger = true;
        cpBox.size = new Vector2(0.6f, 3f);
        var cpPoint = new GameObject("PontoDoCheckpoint").transform;
        cpPoint.SetParent(cp.transform, false);
        cpPoint.position = new Vector3(2.6f, -3.55f, 0f);
        var cpComp = cp.AddComponent<Checkpoint>();
        var cso = new SerializedObject(cpComp);
        cso.FindProperty("respawnPoint").objectReferenceValue = cpPoint;
        cso.ApplyModifiedPropertiesWithoutUndo();
        MakeVisual(cp.transform, square, new Color(0.3f, 0.8f, 0.8f, 0.35f), new Vector3(0.1f, 3f, 1f), 0);

        MakeHazard("Espinhos", square, hazardLayer, new Vector2(4f, -3.75f), new Vector2(1f, 0.5f), new Color(0.8f, 0.2f, 0.3f), false);
        MakeHazard("ZonaDoBuraco", square, hazardLayer, new Vector2(0f, -5.2f), new Vector2(4f, 0.6f), new Color(0.8f, 0.2f, 0.3f, 0.25f), true);

        MakeItem("Item_Marbles", marbles, collectibleLayer, square, new Vector2(-7.4f, -3.4f), new Color(1f, 0.9f, 0.3f));
        MakeItem("Item_Firefly_A", firefly, collectibleLayer, square, new Vector2(-3.6f, -3.4f), new Color(1f, 0.95f, 0.5f));
        MakeItem("Item_Spinner", spinner, collectibleLayer, square, new Vector2(-2.8f, -3.4f), new Color(1f, 0.8f, 0.2f));
        MakeItem("Item_Firefly_B", firefly, collectibleLayer, square, new Vector2(3.1f, -3.4f), new Color(1f, 0.95f, 0.5f));
        MakeItem("Item_Cookie", cookie, collectibleLayer, square, new Vector2(5f, -3.4f), new Color(0.9f, 0.7f, 0.3f));
        MakeItem("Item_Springs", springs, collectibleLayer, square, new Vector2(6.8f, -3.4f), new Color(1f, 0.8f, 0.2f));

        MakeSlug(square, hazardLayer, new Vector2(6f, -4f));
        MakeBat(square, hazardLayer, player.transform, new Vector2(4.5f, -0.2f));

        BuildHud(square, receiver, stalker);
    }

    internal static PowerUpData EnsureData(string name, PowerUpKind kind, float multiplier, float duration, Sprite icon)
    {
        Directory.CreateDirectory(DataFolder);
        string path = $"{DataFolder}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<PowerUpData>(path);
        if (existing != null) return existing;
        var data = ScriptableObject.CreateInstance<PowerUpData>();
        var so = new SerializedObject(data);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("multiplier").floatValue = multiplier;
        so.FindProperty("duration").floatValue = duration;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    internal static SpriteRenderer MakeVisual(Transform parent, Sprite sprite, Color color, Vector3 scale, int order)
    {
        var go = new GameObject("Visual");
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    internal static GameObject MakeHazard(string name, Sprite sprite, int layer, Vector2 pos, Vector2 size, Color color, bool toCheckpoint)
    {
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        var hz = go.AddComponent<Hazard>();
        var so = new SerializedObject(hz);
        so.FindProperty("sendsToCheckpoint").boolValue = toCheckpoint;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    internal static GameObject MakeItem(string name, PowerUpData data, int layer, Sprite sprite, Vector2 pos, Color color)
    {
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 2;
        go.AddComponent<CircleCollider2D>().isTrigger = true;
        var c = go.AddComponent<Collectible>();
        var so = new SerializedObject(c);
        so.FindProperty("data").objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    internal static void SetHits(EnemyHealth enemy, int hits)
    {
        var so = new SerializedObject(enemy);
        so.FindProperty("maxHits").intValue = hits;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static GameObject MakeSlug(Sprite sprite, int layer, Vector2 pos)
    {
        var puddle = new GameObject("Poca");
        puddle.transform.position = new Vector3(pos.x, pos.y - 0.05f, 0f);
        puddle.transform.localScale = new Vector3(1.6f, 0.16f, 1f);
        var psr = puddle.AddComponent<SpriteRenderer>();
        psr.sprite = sprite;
        psr.color = new Color(0.35f, 0.65f, 0.85f);

        var slug = new GameObject("LesmaDePoca");
        slug.layer = layer;
        slug.transform.position = pos;
        var box = slug.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.offset = new Vector2(0f, 0.4f);
        box.size = new Vector2(0.9f, 0.8f);
        slug.AddComponent<Hazard>();
        SetHits(slug.AddComponent<EnemyHealth>(), 3);
        SpriteRenderer vis = MakeVisual(slug.transform, sprite, new Color(0.45f, 0.3f, 0.6f), new Vector3(0.9f, 0.8f, 1f), 3);
        var ps = slug.AddComponent<PuddleSlug>();
        var so = new SerializedObject(ps);
        so.FindProperty("sprite").objectReferenceValue = vis;
        so.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
        so.ApplyModifiedPropertiesWithoutUndo();
        return slug;
    }

    internal static GameObject MakeFrog(Sprite square, int layer, Vector2 pos)
    {
        var frog = new GameObject("Sapo");
        frog.layer = layer;
        frog.transform.position = pos;
        var box = frog.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.offset = new Vector2(0f, 0.3f);
        box.size = new Vector2(0.8f, 0.6f);
        frog.AddComponent<Hazard>();
        SetHits(frog.AddComponent<EnemyHealth>(), 2);
        SpriteRenderer vis = MakeVisual(frog.transform, square, new Color(0.35f, 0.7f, 0.3f), new Vector3(0.8f, 0.6f, 1f), 3);
        vis.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        var fh = frog.AddComponent<FrogHopper>();
        var so = new SerializedObject(fh);
        so.FindProperty("sprite").objectReferenceValue = vis;
        so.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
        so.ApplyModifiedPropertiesWithoutUndo();
        return frog;
    }

    internal static GameObject MakeBat(Sprite sprite, int layer, Transform target, Vector2 home)
    {
        var bat = new GameObject("GuardaChuvaMorcego");
        bat.layer = layer;
        bat.transform.position = home;
        bat.transform.localScale = new Vector3(0.9f, 0.5f, 1f);
        var sr = bat.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.45f, 0.3f, 0.6f);
        sr.sortingOrder = 3;
        bat.AddComponent<BoxCollider2D>().isTrigger = true;
        bat.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        bat.AddComponent<Hazard>();
        SetHits(bat.AddComponent<EnemyHealth>(), 1);
        var ub = bat.AddComponent<UmbrellaBat>();
        var so = new SerializedObject(ub);
        so.FindProperty("target").objectReferenceValue = target;
        so.ApplyModifiedPropertiesWithoutUndo();
        return bat;
    }

    internal static GameObject BuildHud(Sprite square, PowerUpReceiver receiver, ShadowStalker stalker)
    {
        GameObject canvas = InterfaceSetup.MakeCanvas("HUD");
        var hud = canvas.AddComponent<HUDController>();
        var so = new SerializedObject(hud);
        so.FindProperty("receiver").objectReferenceValue = receiver;
        so.FindProperty("stalker").objectReferenceValue = stalker;
        so.ApplyModifiedPropertiesWithoutUndo();
        BuildHudParts(hud);
        return canvas;
    }

    static readonly string[] HudParts = { "Vida", "Pontos", "VagaLumes", "Item", "Moldura", "Efeito", "Dica", "BarraDoVilao" };

    internal static void BuildHudParts(HUDController hud)
    {
        Transform root = hud.transform;
        for (int i = root.childCount - 1; i >= 0; i--)
            if (System.Array.Exists(HudParts, root.GetChild(i).name.StartsWith)) Object.DestroyImmediate(root.GetChild(i).gameObject);
        InterfaceSetup.ConfigureScaler(hud.GetComponent<CanvasScaler>(), CanvasScaler.ScreenMatchMode.Expand);

        Rect screen = InterfaceSetup.Screen;
        Vector2 topLeft = InterfaceSetup.TopLeft, topRight = InterfaceSetup.TopRight, bottom = InterfaceSetup.Bottom;
        var so = new SerializedObject(hud);

        so.FindProperty("lifeSprite").objectReferenceValue = InterfaceSetup.Art("hud_bota");
        so.FindProperty("lostLifeSprite").objectReferenceValue = InterfaceSetup.Art("ui_bota_perdida");
        SerializedProperty lives = so.FindProperty("lifeIcons");
        lives.arraySize = PlayerStats.MaxLives;
        for (int i = 0; i < PlayerStats.MaxLives; i++)
            lives.GetArrayElementAtIndex(i).objectReferenceValue =
                InterfaceSetup.Picture(root, screen, "Vida" + (i + 1), InterfaceSetup.Art("hud_bota"), new Rect(8f + i * 20f, 6f, 16f, 16f), topLeft);

        // Anchored right so it grows to the left as the text changes.
        var plateArt = new Rect(413f, 5f, 59f, 20f);
        Image plate = InterfaceSetup.Picture(root, screen, "VagaLumesPlaca", InterfaceSetup.Art("ui_placa"), plateArt, topRight);
        plate.rectTransform.pivot = topRight;
        plate.rectTransform.anchoredPosition += new Vector2(plateArt.width, 0f);
        InterfaceSetup.Picture(plate.transform, plateArt, "VagaLumesIcone", InterfaceSetup.Art("hud_vagalume"), new Rect(417f, 7f, 16f, 16f), topLeft);
        so.FindProperty("firefliesText").objectReferenceValue =
            InterfaceSetup.Label(plate.transform, plateArt, "VagaLumes", "0/0", 424f, 12f, 40f, TextAnchor.UpperRight, InterfaceSetup.Normal, topRight);
        so.FindProperty("firefliesPlate").objectReferenceValue = plate.rectTransform;

        string[] effectSheets = { "piao_corda", "botas_mola", "galocha" };
        SerializedProperty effects = so.FindProperty("effectIcons");
        effects.arraySize = effectSheets.Length;
        SerializedProperty frames = so.FindProperty("effectFrames");
        frames.arraySize = effectSheets.Length;
        for (int i = 0; i < effectSheets.Length; i++)
        {
            var jar = new Rect(8f + i * 24f, 28f, 20f, 24f);
            Image frame = InterfaceSetup.Picture(root, screen, "EfeitoMoldura" + (i + 1), InterfaceSetup.Art("ui_pote_uso"), jar, topLeft);
            Image icon = InterfaceSetup.Picture(frame.transform, jar, "EfeitoIcone" + (i + 1), ArtSetup.One(effectSheets[i]), new Rect(jar.x + 2f, jar.y + 6f, 16f, 16f), topLeft);
            frame.enabled = icon.enabled = false;
            frames.GetArrayElementAtIndex(i).objectReferenceValue = frame;
            effects.GetArrayElementAtIndex(i).objectReferenceValue = icon;
        }

        const int count = ItemInventory<PowerUpData>.DefaultCapacity;
        SerializedProperty slots = so.FindProperty("slotIcons");
        slots.arraySize = count;
        for (int i = 0; i < count; i++)
        {
            var jar = new Rect(206f + i * 24f, 240f, 20f, 24f);
            InterfaceSetup.Picture(root, screen, "Moldura" + (i + 1), InterfaceSetup.Art("ui_pote_item"), jar, bottom);
            Image icon = InterfaceSetup.Picture(root, screen, "Item" + (i + 1), null, new Rect(jar.x + 2f, jar.y + 6f, 16f, 16f), bottom);
            icon.enabled = false;
            slots.GetArrayElementAtIndex(i).objectReferenceValue = icon;
        }
        so.FindProperty("hintText").objectReferenceValue =
            InterfaceSetup.Label(root, screen, "Dica", "", 140f, 225f, 200f, TextAnchor.UpperCenter, InterfaceSetup.Normal, bottom);

        var barArt = new Rect(157f, 7f, 172f, 14f);
        Transform bar = InterfaceSetup.Place(root, screen, "BarraDoVilao", barArt, InterfaceSetup.Top);
        InterfaceSetup.Picture(bar, barArt, "Vilao", InterfaceSetup.Art("ui_vilao"), new Rect(157f, 7f, 13f, 14f), topLeft);
        InterfaceSetup.Picture(bar, barArt, "Vidro", InterfaceSetup.Art("ui_barra"), new Rect(170f, 8f, 140f, 12f), topLeft);
        so.FindProperty("chaseFill").objectReferenceValue =
            InterfaceSetup.Picture(bar, barArt, "Preenchimento", InterfaceSetup.Art("ui_barra_cheia"), new Rect(172f, 10f, 136f, 8f), topLeft);
        InterfaceSetup.Picture(bar, barArt, "Bren", InterfaceSetup.Art("ui_bren"), new Rect(311f, 7f, 18f, 13f), topLeft);
        so.FindProperty("chaseRoot").objectReferenceValue = bar.gameObject;
        bar.gameObject.SetActive(false);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static (PlayerHealth, PowerUpReceiver) WirePlayer(PlayerController player, ShadowStalker stalker,
                                                               ChaseTrigger[] triggers, PowerUpData marbles)
    {
        SpriteRenderer playerSprite = player.GetComponentInChildren<SpriteRenderer>();
        var health = player.gameObject.AddComponent<PlayerHealth>();
        var hso = new SerializedObject(health);
        hso.FindProperty("sprite").objectReferenceValue = playerSprite;
        hso.FindProperty("stalker").objectReferenceValue = stalker;
        SerializedProperty arr = hso.FindProperty("chaseTriggers");
        arr.arraySize = triggers.Length;
        for (int i = 0; i < triggers.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];
        hso.ApplyModifiedPropertiesWithoutUndo();

        var receiver = player.gameObject.AddComponent<PowerUpReceiver>();
        var rso = new SerializedObject(receiver);
        rso.FindProperty("health").objectReferenceValue = health;
        rso.FindProperty("marblesData").objectReferenceValue = marbles;
        rso.ApplyModifiedPropertiesWithoutUndo();
        return (health, receiver);
    }

}

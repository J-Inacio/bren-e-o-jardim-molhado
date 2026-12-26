using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class FeedbackSetup
{
    const string VignettePath = "Assets/_Project/Sprites/vinheta.png";

    static readonly string[] EffectNames =
        { "pulo", "pouso", "dano", "coleta", "usar_item", "captura", "checkpoint", "fim_fase", "botao", "derrota", "golpe_acerto", "golpe_erro", "respingo",
          "passo", "escada", "lama", "guarda_chuva", "bueiro", "bolinhas", "selecao", "sapo", "mergulho", "folha", "folha_afunda" };

    public static void MakeGameManager()
    {
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
        var audio = go.AddComponent<AudioManager>();
        FillEffects(audio);
        var so = new SerializedObject(audio);
        so.FindProperty("explorationMusic").objectReferenceValue = Clip("musica_exploracao");
        so.FindProperty("chaseMusic").objectReferenceValue = Clip("musica_perseguicao");
        so.FindProperty("heartbeat").objectReferenceValue = Clip("batimento");
        so.FindProperty("rain").objectReferenceValue = Clip("chuva");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static bool FillEffects(AudioManager audio)
    {
        var so = new SerializedObject(audio);
        SerializedProperty effects = so.FindProperty("effects");
        bool changed = effects.arraySize != EffectNames.Length;
        effects.arraySize = EffectNames.Length;
        for (int i = 0; i < EffectNames.Length; i++)
        {
            SerializedProperty e = effects.GetArrayElementAtIndex(i);
            AudioClip clip = Clip(EffectNames[i]);
            if (e.objectReferenceValue == clip) continue;
            e.objectReferenceValue = clip;
            changed = true;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return changed;
    }

    public static void ReimportAudio()
    {
        foreach (string file in Directory.GetFiles(AudioImport.Folder, "*.wav"))
            AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioImport.Folder}/{name}.wav");

    public static void Build(PlayerController player, PlayerHealth health, PowerUpReceiver receiver,
        ShadowStalker stalker, LevelExit exit, Transform hud)
    {
        var go = new GameObject("Feedback");
        var feedback = go.AddComponent<LevelFeedback>();
        var shake = go.AddComponent<CinemachineImpulseSource>();
        shake.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        shake.ImpulseDefinition.ImpulseDuration = 0.25f;
        shake.DefaultVelocity = new Vector3(0.15f, -0.2f, 0f);
        var vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        vcam.gameObject.AddComponent<CinemachineImpulseListener>();

        var so = new SerializedObject(feedback);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("health").objectReferenceValue = health;
        so.FindProperty("receiver").objectReferenceValue = receiver;
        so.FindProperty("stalker").objectReferenceValue = stalker;
        so.FindProperty("exit").objectReferenceValue = exit;
        SetArray(so.FindProperty("collectibles"), Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None));
        SetArray(so.FindProperty("checkpoints"), Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None));
        so.FindProperty("dust").objectReferenceValue = Particles(go.transform, "Poeira", new Color(0.7f, 0.72f, 0.85f, 0.8f), 1.2f, 0.35f, 0.6f, 30);
        so.FindProperty("sparkle").objectReferenceValue = Particles(go.transform, "Brilho", new Color(1f, 0.92f, 0.45f, 1f), 2.5f, 0.55f, -0.2f, 40);
        so.FindProperty("hit").objectReferenceValue = Particles(go.transform, "Impacto", new Color(0.85f, 0.75f, 1f, 1f), 4f, 0.4f, 1f, 40);
        var rain = GameObject.Find("Chuva");
        if (rain != null) so.FindProperty("rain").objectReferenceValue = rain.GetComponent<ParticleSystem>();
        so.FindProperty("shake").objectReferenceValue = shake;
        so.FindProperty("vignette").objectReferenceValue = Vignette(hud);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(SerializedProperty array, Object[] items)
    {
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static ParticleSystem Particles(Transform parent, string name, Color color, float speed, float life, float gravity, int max)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        renderer.sortingOrder = 8;
        ParticleSystem.MainModule m = ps.main;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = life;
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        m.startSize = 0.125f;
        m.startColor = color;
        m.gravityModifier = gravity;
        m.maxParticles = max;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;
        return ps;
    }

    static Image Vignette(Transform hud)
    {
        var go = new GameObject("Vinheta", typeof(RectTransform));
        go.transform.SetParent(hud, false);
        go.transform.SetAsFirstSibling();
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.sprite = VignetteSprite();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    static Sprite VignetteSprite()
    {
        if (!File.Exists(VignettePath))
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 63.5f;
                    float a = Mathf.Clamp01((d - 0.45f) / 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            File.WriteAllBytes(VignettePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(VignettePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(VignettePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(VignettePath);
    }
}

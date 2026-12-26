using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GuardaChuvaSetup
{
    const string SceneFolder = "Assets/_Project/Scenes";

    public static bool AddAttack(PlayerController player)
    {
        if (player.GetComponent<UmbrellaAttack>() != null) return false;
        var attack = Undo.AddComponent<UmbrellaAttack>(player.gameObject);
        var so = new SerializedObject(attack);
        so.FindProperty("enemyMask").intValue = LayerMask.GetMask("Hazard");
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    [MenuItem("Bren/Guarda-chuva/Adicionar golpe à Bren em todas as cenas")]
    public static void AddToAllScenes()
    {
        int changed = ForEachScene(scene =>
        {
            bool dirty = false;
            foreach (PlayerController pc in Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                dirty |= AddAttack(pc);
            return dirty;
        });
        Debug.Log($"Guarda-chuva: golpe adicionado em {changed} cena(s).");
    }

    // Safe to run again: writes only what differs.
    [MenuItem("Bren/Ajustes/Aplicar andar, golpe e lesma em todas as cenas")]
    public static void ApplyTuning()
    {
        bool animator = ArtSetup.MoveAttackToBaseLayer();
        int ground = LayerMask.GetMask("Ground");

        int changed = ForEachScene(scene =>
        {
            bool dirty = false;
            foreach (PlayerController pc in Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                dirty |= Set(pc, so => so.FindProperty("walkSpeed").floatValue = 5.5f, so => so.FindProperty("walkSpeed").floatValue != 5.5f);
            foreach (UmbrellaAttack ua in Object.FindObjectsByType<UmbrellaAttack>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                dirty |= Set(ua,
                    so => { so.FindProperty("reach").floatValue = 1.1f; so.FindProperty("hitSize").vector2Value = new Vector2(1.6f, 0.9f); so.FindProperty("poseTime").floatValue = ArtSetup.ThrustSeconds; },
                    so => so.FindProperty("reach").floatValue != 1.1f || so.FindProperty("poseTime").floatValue != ArtSetup.ThrustSeconds);
            foreach (PuddleSlug slug in Object.FindObjectsByType<PuddleSlug>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                dirty |= Set(slug, so => so.FindProperty("groundMask").intValue = ground, so => so.FindProperty("groundMask").intValue != ground);
                var box = slug.GetComponent<Collider2D>();
                if (!box.enabled) { box.enabled = true; dirty = true; }
            }
            return dirty;
        });
        Debug.Log($"Ajustes: Animator da Bren {(animator ? "atualizado" : "já estava certo")}; {changed} cena(s) atualizada(s).");
    }

    const string UmbrellaItemPath = "Assets/_Project/Data/PowerUps/GuardaChuva.asset";

    // Safe to run again: writes only what differs.
    [MenuItem("Bren/Ajustes/Aplicar vilão, itens e sapo em todas as cenas")]
    public static void ApplyVillainItemsFrog()
    {
        SetLevel("Fase1", 1.08f); SetLevel("Fase2", FaseSetup.StalkerRate2); SetLevel("Fase3", FaseSetup.StalkerRate3);
        var marbles = AssetDatabase.LoadAssetAtPath<PowerUpData>("Assets/_Project/Data/PowerUps/BolinhasDeGude.asset");
        if (marbles != null)
            Set(marbles, so => { so.FindProperty("multiplier").floatValue = 0.7f; so.FindProperty("duration").floatValue = 2f; },
                so => so.FindProperty("multiplier").floatValue != 0.7f || so.FindProperty("duration").floatValue != 2f);

        SetDuration("PiaoDeCorda", FaseSetup.SpinnerSeconds);
        SetDuration("BotasDeMola", FaseSetup.SpringsSeconds);
        SetDuration("Galocha", FaseSetup.GaloshesSeconds);

        bool umbrellaExists = !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(UmbrellaItemPath, AssetPathToGUIDOptions.OnlyExistingAssets));
        Debug.Log($"Ajustes: asset do guarda-chuva {(umbrellaExists ? "existe" : "não existe")}; carregado como {AssetDatabase.LoadMainAssetAtPath(UmbrellaItemPath)}.");
        Sprite square = MovimentoSetup.EnsureSquareSprite();
        int hazard = LayerMask.NameToLayer("Hazard");
        int removed = 0, frogs = 0;

        int changed = ForEachScene(scene =>
        {
            bool dirty = false;
            // Compared by asset path because the item type no longer exists in the enum.
            foreach (Collectible item in Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (item.Data != null && AssetDatabase.GetAssetPath(item.Data) == UmbrellaItemPath)
                { Object.DestroyImmediate(item.gameObject); removed++; dirty = true; }
            if (dirty)   // The LevelFeedback list cannot keep a hole.
                foreach (LevelFeedback fb in Object.FindObjectsByType<LevelFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    DropNulls(fb, "collectibles");

            FrogHopper[] existing = Object.FindObjectsByType<FrogHopper>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var spot in FaseSetup.FrogSpots)
            {
                if (spot.scene != scene.name || HasFrogAt(existing, spot.x)) continue;
                SistemasSetup.MakeFrog(square, hazard, new Vector2(spot.x, spot.top));
                frogs++;
                dirty = true;
            }
            return dirty;
        });

        if (umbrellaExists && !AssetDatabase.DeleteAsset(UmbrellaItemPath))   // Takes the .meta along.
            Debug.LogError($"Ajustes: não consegui apagar {UmbrellaItemPath}.");
        AssetDatabase.SaveAssets();
        Debug.Log($"Ajustes: {removed} guarda-chuva(s) removido(s), {frogs} sapo(s) criado(s), {changed} cena(s) atualizada(s).");
    }

    static void SetDuration(string file, float seconds)
    {
        var data = AssetDatabase.LoadAssetAtPath<PowerUpData>($"Assets/_Project/Data/PowerUps/{file}.asset");
        if (data == null) { Debug.LogError($"Ajustes: falta o item {file}."); return; }
        Set(data, so => so.FindProperty("duration").floatValue = seconds, so => so.FindProperty("duration").floatValue != seconds);
        EditorUtility.SetDirty(data);
    }

    static void SetLevel(string file, float rate)
    {
        var cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>($"Assets/_Project/Data/Levels/{file}.asset");
        if (cfg == null) { Debug.LogError($"Ajustes: falta o LevelConfig {file}."); return; }
        Set(cfg, so => { so.FindProperty("stalkerRate").floatValue = rate; so.FindProperty("stalkerCatchUpRate").floatValue = 1.25f; },
            so => so.FindProperty("stalkerRate").floatValue != rate || so.FindProperty("stalkerCatchUpRate").floatValue != 1.25f);
        EditorUtility.SetDirty(cfg);
    }

    static bool HasFrogAt(FrogHopper[] frogs, float x)
    {
        foreach (FrogHopper f in frogs)
            if (Mathf.Abs(f.transform.position.x - x) < 0.5f) return true;
        return false;
    }

    static void DropNulls(Object target, string arrayName)
    {
        var so = new SerializedObject(target);
        SerializedProperty arr = so.FindProperty(arrayName);
        for (int i = arr.arraySize - 1; i >= 0; i--)
            if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static bool Set(Object target, System.Action<SerializedObject> apply, System.Func<SerializedObject, bool> differs)
    {
        var so = new SerializedObject(target);
        if (!differs(so)) return false;
        apply(so);
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    internal static int ForEachScene(System.Func<UnityEngine.SceneManagement.Scene, bool> change)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return 0;
        string previous = EditorSceneManager.GetActiveScene().path;
        int changed = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder }))
        {
            var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
            if (!change(scene)) continue;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            changed++;
        }

        if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
        return changed;
    }
}

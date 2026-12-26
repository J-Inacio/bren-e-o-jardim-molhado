using UnityEditor;
using UnityEngine;

// Safe to run again: no step duplicates anything.
public static class Rodada3Setup
{
    [MenuItem("Bren/Ajustes/Rodada 3: refazer fases, câmera, sons e vida dos inimigos")]
    public static void Apply()
    {
        SfxGenerator.Generate();
        ArtSetup.ImportProps();
        CameraSetup.ApplyToAllScenes();
        FaseSetup.CreateAll();
        GuardaChuvaSetup.AddToAllScenes();
        GuardaChuvaSetup.ApplyTuning();
        GuardaChuvaSetup.ApplyVillainItemsFrog();
        CameraSetup.ApplyToAllScenes();
        int n = GuardaChuvaSetup.ForEachScene(scene => FixScene());
        Debug.Log($"Rodada 3: {n} cena(s) com sons e vida dos inimigos ajustados.");
    }

    static bool FixScene()
    {
        bool changed = false;
        foreach (AudioManager a in Object.FindObjectsByType<AudioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            changed |= FeedbackSetup.FillEffects(a);
        foreach (HUDController h in Object.FindObjectsByType<HUDController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (h.transform.Find("VagaLumesPlaca") != null) continue;
            SistemasSetup.BuildHudParts(h);
            changed = true;
        }
        foreach (Hazard h in Object.FindObjectsByType<Hazard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (h.name != "Espinhos") continue;
            var so = new SerializedObject(h);
            SerializedProperty p = so.FindProperty("sendsToCheckpoint");
            if (!p.boolValue) continue;
            p.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }
        foreach (EnemyHealth e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int hits = e.GetComponent<PuddleSlug>() != null ? 3 : e.GetComponent<FrogHopper>() != null ? 2 : 1;
            var so = new SerializedObject(e);
            SerializedProperty p = so.FindProperty("maxHits");
            if (p.intValue == hits) continue;
            p.intValue = hits;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }
        return changed;
    }
}

using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class CameraSetup
{
    public const int RefWidth = 480;
    public const int RefHeight = 270;
    public const int Ppu = 16;
    public const float OrthoSize = RefHeight / (float)Ppu / 2f;
    public const float RainWidth = 34f;

    // Already includes the level light, which does not affect the camera color.
    public static readonly Color SkyColor = new Color32(0x0C, 0x0A, 0x19, 0xFF);

    const string SceneFolder = "Assets/_Project/Scenes";
    const string BaseScene = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Bren/Câmera/Aplicar enquadramento 480×270 em todas as cenas")]
    public static void ApplyToAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = EditorSceneManager.GetActiveScene().path;

        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder });
        int changed = Apply(BaseScene);
        foreach (string guid in guids)
            changed += Apply(AssetDatabase.GUIDToAssetPath(guid));

        if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
        Debug.Log($"Câmera: {changed} cena(s) ajustada(s) para {RefWidth}×{RefHeight}.");
    }

    static int Apply(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool dirty = false;

        foreach (PixelPerfectCamera pp in Object.FindObjectsByType<PixelPerfectCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(pp, "Enquadramento");
            pp.assetsPPU = Ppu;
            pp.refResolutionX = RefWidth;
            pp.refResolutionY = RefHeight;
            EditorUtility.SetDirty(pp);
            dirty = true;

            if (pp.TryGetComponent(out Camera cam) && GameObject.Find("Fundos") != null)
            {
                Undo.RecordObject(cam, "Enquadramento");
                cam.backgroundColor = SkyColor;
                EditorUtility.SetDirty(cam);
            }
        }

        foreach (CinemachineCamera cm in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(cm, "Enquadramento");
            LensSettings lens = cm.Lens;
            lens.OrthographicSize = OrthoSize;
            cm.Lens = lens;
            EditorUtility.SetDirty(cm);
            dirty = true;
        }

        GameObject rain = GameObject.Find("Chuva");
        if (rain != null && rain.TryGetComponent(out ParticleSystem ps))
        {
            Undo.RecordObject(ps, "Enquadramento");
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.scale = new Vector3(RainWidth, shape.scale.y, shape.scale.z);
            EditorUtility.SetDirty(ps);
            dirty = true;
        }

        if (!dirty) return 0;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return 1;
    }
}

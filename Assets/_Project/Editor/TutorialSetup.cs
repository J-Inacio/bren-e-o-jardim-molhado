using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialSetup
{
    const float PlateY = 192f, PlateHeight = 26f, KeyHeight = 18f, Margin = 8f, Gap = 5f;
    const float Start = -100f;

    static readonly (string scene, TutorialAction action, float from, float until, string keyboard, string gamepad)[] Hints =
    {
        ("Fase1", TutorialAction.Walk, Start, 30f, "[A] [D] andar", "[Analógico] andar"),
        ("Fase1", TutorialAction.Jump, Start, 45f, "[Espaço] pular", "[A] pular"),
        ("Fase1", TutorialAction.Glide, Start, 62f, "Segure [Espaço] no ar para abrir o guarda-chuva", "Segure [A] no ar para abrir o guarda-chuva"),
        ("Fase1", TutorialAction.Attack, 21f, 34f, "[J] golpe de guarda-chuva", "[B] golpe de guarda-chuva"),
        ("Fase2", TutorialAction.Climb, 32f, 40f, "[W] [S] subir e descer", "[Analógico] subir e descer"),
    };

    internal static void Build(Transform hud, PlayerController player, string scene)
    {
        var list = new List<int>();
        for (int i = 0; i < Hints.Length; i++) if (Hints[i].scene == scene) list.Add(i);
        if (list.Count == 0) return;

        RectTransform root = InterfaceSetup.Place(hud, InterfaceSetup.Screen, "Tutorial", InterfaceSetup.Screen, InterfaceSetup.Middle);
        root.anchorMin = Vector2.zero;   // Covers the screen at any aspect ratio, so each hint sticks to the bottom.
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var so = new SerializedObject(root.gameObject.AddComponent<TutorialHints>());
        so.FindProperty("player").objectReferenceValue = player;
        SerializedProperty steps = so.FindProperty("steps");
        steps.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            var hint = Hints[list[i]];
            SerializedProperty step = steps.GetArrayElementAtIndex(i);
            step.FindPropertyRelative("action").enumValueIndex = (int)hint.action;
            step.FindPropertyRelative("fromX").floatValue = hint.from;
            step.FindPropertyRelative("untilX").floatValue = hint.until;
            step.FindPropertyRelative("keyboard").objectReferenceValue = Plate(root, hint.action + "Teclado", hint.keyboard);
            step.FindPropertyRelative("gamepad").objectReferenceValue = Plate(root, hint.action + "Controle", hint.gamepad);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Plate(Transform root, string name, string line)
    {
        var art = new Rect(0f, PlateY, 100f, PlateHeight);
        Image plate = InterfaceSetup.Picture(root, InterfaceSetup.Screen, name, InterfaceSetup.Art("ui_placa"), art, InterfaceSetup.Bottom);
        float x = Margin;
        foreach (string part in line.Split('[', ']'))
        {
            string text = part.Trim();
            if (text.Length == 0) continue;
            bool key = line.Contains("[" + part + "]");
            Text label = InterfaceSetup.Label(plate.transform, art, "Texto", text, x, PlateY + 9f, 0f, TextAnchor.UpperLeft,
                key ? InterfaceSetup.Yellow : InterfaceSetup.Normal, InterfaceSetup.TopLeft);
            float textWidth = Mathf.Ceil(label.preferredWidth), width = key ? Mathf.Max(textWidth + 12f, KeyHeight) : textWidth;
            label.rectTransform.sizeDelta = new Vector2(textWidth, label.rectTransform.sizeDelta.y);
            if (key)
            {
                Image cap = InterfaceSetup.Picture(plate.transform, art, "Tecla", InterfaceSetup.Art("ui_botao"),
                    new Rect(x, PlateY + 4f, width, KeyHeight), InterfaceSetup.TopLeft);
                cap.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
                label.rectTransform.anchoredPosition += new Vector2(Mathf.Floor((width - textWidth) * 0.5f), 0f);
            }
            x += width + Gap;
        }
        float total = x - Gap + Margin;
        if (total % 2f != 0f) total += 1f;   // Even width, so the middle lands on a whole pixel.
        plate.rectTransform.sizeDelta = new Vector2(total, PlateHeight);
        plate.rectTransform.anchoredPosition = new Vector2(-total * 0.5f, plate.rectTransform.anchoredPosition.y);
        plate.gameObject.SetActive(false);
        return plate.gameObject;
    }
}

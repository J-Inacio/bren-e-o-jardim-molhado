using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class InterfaceSetup
{
    const string SourceFolder = "Tools/arte/saida";
    const string FontFolder = "Assets/_Project/Fonts";
    const string MenuFolder = "Assets/_Project/Sprites/Menu";   // Outside the atlas: large images only the menu and result screen use.
    const string FontName = "ui_fonte";

    internal static readonly Rect Screen = new Rect(0f, 0f, CameraSetup.RefWidth, CameraSetup.RefHeight);
    internal static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = Vector2.one, Middle = new Vector2(0.5f, 0.5f),
        Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f);

    internal static readonly Color Normal = new Color32(0xCF, 0xD2, 0xDE, 0xFF), Yellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF),
        Faded = new Color32(0x6A, 0x71, 0x86, 0xFF), Dark = new Color32(0x12, 0x0E, 0x1C, 0xFF);

    static readonly string[] Pieces =
    {
        "ui_painel", "ui_botao", "ui_botao_sel", "ui_botao_ap", "ui_placa", "ui_barra", "ui_barra_cheia", "ui_pote_item", "ui_pote_uso",
        "ui_musica", "ui_musica_muda", "ui_som", "ui_som_mudo", "ui_estrela", "ui_estrela_apagada", "ui_bota_perdida", "ui_vilao", "ui_bren", "ui_gota",
    };
    static readonly string[] MenuImages = { "ui_menu_fundo", "ui_logo" };

    static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "ui_painel", new Vector4(16f, 16f, 16f, 20f) },
        { "ui_botao", new Vector4(8f, 8f, 8f, 8f) },
        { "ui_botao_sel", new Vector4(8f, 8f, 8f, 8f) },
        { "ui_botao_ap", new Vector4(8f, 8f, 8f, 8f) },
        { "ui_placa", new Vector4(6f, 6f, 6f, 6f) },
        { "ui_barra", new Vector4(6f, 4f, 6f, 4f) },
        { "ui_barra_cheia", new Vector4(3f, 3f, 3f, 3f) },
    };

    internal static Vector4 BorderOf(string name) => Borders.TryGetValue(name, out Vector4 b) ? b : Vector4.zero;

    [MenuItem("Bren/Interface/Importar peças e fonte")]
    public static void Import()
    {
        Directory.CreateDirectory(FontFolder);
        Directory.CreateDirectory(MenuFolder);
        foreach (string name in Pieces) File.Copy($"{SourceFolder}/{name}.png", $"{ArtSetup.ArtFolder}/{name}.png", true);
        foreach (string name in MenuImages) File.Copy($"{SourceFolder}/{name}.png", $"{MenuFolder}/{name}.png", true);
        File.Copy($"{SourceFolder}/{FontName}.png", $"{FontFolder}/{FontName}.png", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string name in Pieces) ArtSetup.ConfigureTexture($"{ArtSetup.ArtFolder}/{name}.png", name);
        foreach (string name in MenuImages) ArtSetup.ConfigureTexture($"{MenuFolder}/{name}.png", name);
        BuildFont();
        AssetDatabase.SaveAssets();
    }

#pragma warning disable 0649   // preenchidos pelo JsonUtility
    [System.Serializable] class Glyph { public int codigo, x, y, w, h, avanco; }
    [System.Serializable] class GlyphTable { public int linha, celulaAltura; public Glyph[] letras; }
#pragma warning restore 0649

    // Updates the same files so scenes do not lose the reference.
    static void BuildFont()
    {
        string png = $"{FontFolder}/{FontName}.png", mat = $"{FontFolder}/{FontName}.mat", path = $"{FontFolder}/{FontName}.fontsettings";
        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Default;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(png);

        var material = AssetDatabase.LoadAssetAtPath<Material>(mat);
        if (material == null)
        {
            material = new Material(Shader.Find("UI/Default"));
            AssetDatabase.CreateAsset(material, mat);
        }
        material.mainTexture = texture;

        var font = AssetDatabase.LoadAssetAtPath<Font>(path);
        if (font == null)
        {
            font = new Font(FontName);
            AssetDatabase.CreateAsset(font, path);
        }
        var table = JsonUtility.FromJson<GlyphTable>(File.ReadAllText($"{SourceFolder}/{FontName}.json"));
        var infos = new CharacterInfo[table.letras.Length];
        for (int i = 0; i < infos.Length; i++)
        {
            Glyph g = table.letras[i];
            float u0 = g.x / (float)texture.width, u1 = (g.x + g.w) / (float)texture.width;
            float v1 = 1f - g.y / (float)texture.height, v0 = 1f - (g.y + g.h) / (float)texture.height;
            // The order matters: each field is stored relative to the previous one.
            var info = new CharacterInfo { index = g.codigo, advance = g.avanco };
            info.minX = 0;
            info.maxX = g.w;
            info.maxY = 0;
            info.minY = -g.h;
            info.uvBottomLeft = new Vector2(u0, v0);
            info.uvBottomRight = new Vector2(u1, v0);
            info.uvTopRight = new Vector2(u1, v1);
            info.uvTopLeft = new Vector2(u0, v1);
            infos[i] = info;
        }
        font.material = material;
        font.characterInfo = infos;
        var so = new SerializedObject(font);
        so.FindProperty("m_FontSize").floatValue = table.celulaAltura;
        so.FindProperty("m_LineSpacing").floatValue = table.linha;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(font);
        EditorUtility.SetDirty(material);
        Debug.Log($"Interface: fonte com {infos.Length} letras.");
    }

    internal static Sprite Art(string name) => Load($"{ArtSetup.ArtFolder}/{name}.png");
    static Sprite MenuArt(string name) => Load($"{MenuFolder}/{name}.png");

    static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError($"Interface: falta {path}. Rode Bren > Interface > Importar peças e fonte.");
        return s;
    }

    internal static GameObject MakeCanvas(string name)
    {
        var go = new GameObject(name);
        go.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        ConfigureScaler(go.AddComponent<CanvasScaler>(), CanvasScaler.ScreenMatchMode.Expand);   // At other aspect ratios it shows more, never less.
        go.AddComponent<GraphicRaycaster>();   // Without it the mouse cannot click the buttons.
        return go;
    }

    internal static void ConfigureScaler(CanvasScaler scaler, CanvasScaler.ScreenMatchMode match)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = Screen.size;
        scaler.screenMatchMode = match;
        scaler.referencePixelsPerUnit = CameraSetup.Ppu;   // Without this the 9-slice borders come out enlarged.
    }

    internal static RectTransform Place(Transform parent, Rect parentArt, string name, Rect art, Vector2 anchor, bool centered = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = centered ? Middle : TopLeft;
        rt.sizeDelta = art.size;
        rt.anchoredPosition = new Vector2(
            art.x + rt.pivot.x * art.width - parentArt.x - anchor.x * parentArt.width,
            parentArt.y + (1f - anchor.y) * parentArt.height - art.y - (1f - rt.pivot.y) * art.height);
        return rt;
    }

    internal static Image Picture(Transform parent, Rect parentArt, string name, Sprite sprite, Rect art, Vector2 anchor, bool centered = false)
    {
        var img = Place(parent, parentArt, name, art, anchor, centered).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    internal static Text Label(Transform parent, Rect parentArt, string name, string text, float x, float y, float width, TextAnchor align, Color color, Vector2 anchor)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{FontName}.fontsettings");
        if (font == null) Debug.LogError("Interface: falta a fonte do jogo. Rode Bren > Interface > Importar peças e fonte.");
        GameObject go = Place(parent, parentArt, name, new Rect(x, y - 3f, width, 14f), anchor).gameObject;
        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = font.fontSize;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.color = color;
        t.raycastTarget = false;
        t.text = text;
        go.AddComponent<TextPixelSnap>();
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = Dark;
        shadow.effectDistance = new Vector2(0f, -1f);
        return t;
    }

    internal static GameObject Dim(Transform parent, string name, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = MovimentoSetup.EnsureSquareSprite();
        img.color = new Color(Dark.r, Dark.g, Dark.b, alpha);
        return go;
    }

    internal static Button TextButton(Transform parent, string name, string label, Rect art)
    {
        Button button = ButtonFrame(parent, name, art, Middle);
        Text text = Label(button.transform, art, "Texto", label, art.x, art.y + 8f, art.width, TextAnchor.UpperCenter, Normal, Middle);
        Image marker = Picture(button.transform, art, "VagaLume", Art("hud_vagalume"), new Rect(art.x - 20f, art.y + 3f, 16f, 16f), Middle);
        marker.enabled = false;
        AddMenuButton(button, text, marker, text.rectTransform);
        return button;
    }

    static Button ButtonFrame(Transform parent, string name, Rect art, Vector2 anchor)
    {
        Image frame = Picture(parent, Screen, name, Art("ui_botao"), art, anchor, true);
        frame.raycastTarget = true;
        var button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.transition = Selectable.Transition.SpriteSwap;
        // No hover frame: hovering already selects, and only one button may be lit.
        button.spriteState = new SpriteState { selectedSprite = Art("ui_botao_sel"), pressedSprite = Art("ui_botao_ap") };
        return button;
    }

    static void AddMenuButton(Button button, Text label, Image marker, RectTransform content)
    {
        var so = new SerializedObject(button.gameObject.AddComponent<MenuButton>());
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("marker").objectReferenceValue = marker;
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("normal").colorValue = Normal;
        so.FindProperty("chosen").colorValue = Yellow;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SoundIcons(GameObject host, Vector2 music, Vector2 sound, Vector2 anchor)
    {
        var so = new SerializedObject(host.AddComponent<SoundButtons>());
        foreach ((string name, string field, Vector2 at, string on, string off) in new[]
                 { ("MudoMusica", "music", music, "ui_musica", "ui_musica_muda"), ("MudoSom", "sound", sound, "ui_som", "ui_som_mudo") })
        {
            var art = new Rect(at.x, at.y, 26f, 24f);
            Button button = ButtonFrame(host.transform, name, art, anchor);
            Image icon = Picture(button.transform, art, "Icone", Art(on), new Rect(at.x + 5f, at.y + 4f, 16f, 16f), Middle);
            AddMenuButton(button, null, null, icon.rectTransform);
            so.FindProperty(field + "Button").objectReferenceValue = button;
            so.FindProperty(field + "Icon").objectReferenceValue = icon;
            so.FindProperty(field + "On").objectReferenceValue = Art(on);
            so.FindProperty(field + "Off").objectReferenceValue = Art(off);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Whole-pixel steps so the bar does not blur.
    internal static void VolumeBar(Transform parent, Rect art, float step)
    {
        Image frame = Picture(parent, Screen, "Volume", Art("ui_botao"), art, Middle, true);
        Text text = Label(frame.transform, art, "Texto", "Volume", art.x + 8f, art.y + 8f, 41f, TextAnchor.UpperLeft, Normal, Middle);
        Image marker = Picture(frame.transform, art, "VagaLume", Art("hud_vagalume"), new Rect(art.x - 20f, art.y + 3f, 16f, 16f), Middle);
        marker.enabled = false;

        float inner = step * AudioMath.MaxVolume;
        var glassArt = new Rect(art.xMax - inner - 10f, art.y + 5f, inner + 4f, 12f);
        Image glass = Picture(frame.transform, art, "Vidro", Art("ui_barra"), glassArt, Middle);
        glass.raycastTarget = true;   // Only the bar takes the mouse: clicking the text would set the volume to zero.
        glass.raycastPadding = new Vector4(-3f, -5f, -3f, -5f);
        RectTransform area = Place(glass.transform, glassArt, "Area", new Rect(glassArt.x + 2f, glassArt.y + 2f, inner, 8f), TopLeft);
        Image fill = Picture(area, new Rect(0f, 0f, inner, 8f), "Preenchimento", MovimentoSetup.EnsureSquareSprite(), new Rect(0f, 0f, inner, 8f), TopLeft);
        fill.color = Yellow;   // The purple piece from the villain bar disappears inside the purple frame.
        fill.rectTransform.anchorMin = Vector2.zero;   // The Slider stretches it through the anchors.
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = new Vector2(0f, 1f);
        fill.rectTransform.offsetMax = new Vector2(0f, -1f);

        var slider = frame.gameObject.AddComponent<Slider>();
        slider.targetGraphic = frame;
        slider.transition = Selectable.Transition.SpriteSwap;
        slider.spriteState = new SpriteState { selectedSprite = Art("ui_botao_sel"), pressedSprite = Art("ui_botao_sel") };
        slider.fillRect = fill.rectTransform;
        slider.wholeNumbers = true;
        slider.minValue = 0f;
        slider.maxValue = AudioMath.MaxVolume;
        slider.value = AudioMath.MaxVolume;

        var so = new SerializedObject(frame.gameObject.AddComponent<VolumeControl>());
        so.FindProperty("label").objectReferenceValue = text;
        so.FindProperty("marker").objectReferenceValue = marker;
        so.FindProperty("normal").colorValue = Normal;
        so.FindProperty("chosen").colorValue = Yellow;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Attached to the camera so the rain falls between it and the interface.
    internal static void MenuScenery(bool withCharacters)
    {
        Camera main = Camera.main;
        main.backgroundColor = CameraSetup.SkyColor;
        var go = new GameObject("Cenario");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = main;
        canvas.planeDistance = 10f;
        canvas.sortingOrder = -10;
        ConfigureScaler(go.AddComponent<CanvasScaler>(), CanvasScaler.ScreenMatchMode.Shrink);

        Picture(go.transform, Screen, "Fundo", MenuArt("ui_menu_fundo"), Screen, Middle);
        if (!withCharacters) return;
        Sprite[] fireflies = ArtSetup.Frames("vagalume");
        var spots = new[] { new Vector2(84f, 168f), new Vector2(356f, 162f), new Vector2(430f, 150f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var frames = new Sprite[4];
            System.Array.Copy(fireflies, i * 4, frames, 0, 4);
            Animated(go.transform, "VagaLume" + (i + 1), frames, new Rect(spots[i].x, spots[i].y, 16f, 16f), 6f, 2f, 3f + i * 0.7f);
        }
        Animated(go.transform, "Bren", ArtSetup.Frames("bren_planar"), new Rect(52f, 50f, 16f, 32f), 6f, 4f, 4f);
    }

    internal static void Logo(Transform canvas) => Picture(canvas, Screen, "Titulo", MenuArt("ui_logo"), new Rect(106f, 14f, 307f, 111f), Middle);

    static void Animated(Transform parent, string name, Sprite[] frames, Rect art, float fps, float sway, float period)
    {
        Image img = Picture(parent, Screen, name, frames[0], art, Middle);
        var so = new SerializedObject(img.gameObject.AddComponent<ImageFlipbook>());
        SerializedProperty list = so.FindProperty("frames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("fps").floatValue = fps;
        so.FindProperty("sway").floatValue = sway;
        so.FindProperty("period").floatValue = period;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

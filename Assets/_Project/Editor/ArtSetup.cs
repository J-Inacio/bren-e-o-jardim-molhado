using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ArtSetup
{
    public const string ArtFolder = "Assets/_Project/Sprites/Arte";
    const string AnimFolder = "Assets/_Project/Animations";
    const string SourceFolder = "Tools/arte/saida";

    struct Sheet
    {
        public int w, h;
        public bool feet;
        public string[] names;
        public Sheet(int w, int h, bool feet, string[] names = null) { this.w = w; this.h = h; this.feet = feet; this.names = names; }
    }

    public const string PantanoTiles = "cenario_pantano_tiles";
    public const string PantanoDeco = "cenario_pantano_deco";
    static readonly string[] PantanoTileNames =
    {
        "topo_esq", "topo", "topo_dir", "lado_esq", "meio", "lado_dir", "base_esq", "base",
        "base_dir", "coluna_topo", "coluna", "coluna_base", "bloco", "quina_int_esq", "quina_int_dir", "fino_esq",
        "fino", "fino_dir", "tronco_esq", "tronco", "tronco_dir", "agua_topo", "agua",
    };
    static readonly string[] PantanoDecoNames =
    {
        "grama_alta", "grama_baixa", "cogumelos", "pedra", "flores", "raiz", "taboa", "lanterna", "vitoria_regia",
    };
    static string[] Prefixed(string prefix, string[] names)
    {
        var o = new string[names.Length];
        for (int i = 0; i < names.Length; i++) o[i] = prefix + names[i];
        return o;
    }

    // Must come before Sheets: static fields are initialized in file order.
    static readonly string[] ItemSheets = { "biscoito", "piao_corda", "botas_mola", "bolinhas_gude", "galocha" };
    static readonly Dictionary<string, Sheet> Sheets = BuildTable();

    internal const int SpiritCount = 6, SpiritFrames = 6;
    static string[] SpiritNames()
    {
        var o = new string[SpiritCount * SpiritFrames];
        for (int i = 0; i < o.Length; i++) o[i] = $"espirito_{i / SpiritFrames}_{i % SpiritFrames}";
        return o;
    }

    static Dictionary<string, Sheet> BuildTable()
    {
        var t = new Dictionary<string, Sheet>();
        foreach (string a in new[] { "parado", "andar", "correr", "pular", "cair", "escalar" })
        {
            t["bren_" + a] = new Sheet(16, 24, true);
            t["vilao_" + a] = new Sheet(32, 48, true);
        }
        t["bren_escalar"] = new Sheet(24, 24, true);
        t["vilao_bueiro"] = new Sheet(32, 48, true);
        t["captura"] = new Sheet(48, 48, true);
        t["bueiro"] = new Sheet(32, 8, true);
        t["poca_agua"] = new Sheet(16, 16, false);
        t["poca_lama"] = new Sheet(48, 16, false);
        t["poca_lama_pontas"] = new Sheet(8, 16, false);
        t["bren_planar"] = new Sheet(16, 32, true);
        t["bren_golpe"] = new Sheet(64, 24, true);
        t["sapo"] = new Sheet(20, 20, true);
        t["lesma_pocas"] = new Sheet(24, 16, true);
        t["morcego_guardachuva"] = new Sheet(24, 16, false);
        t["lesma_apanha"] = new Sheet(24, 16, true);
        t["sapo_apanha"] = new Sheet(20, 20, true);
        t["lesma_derrete"] = new Sheet(24, 16, true);
        t["sapo_derrete"] = new Sheet(20, 20, true);
        t["morcego_derrete"] = new Sheet(24, 16, false);
        t["respingo"] = new Sheet(32, 16, true);
        t["vitoria_regia"] = new Sheet(48, 16, false);
        t["vitoria_ondas"] = new Sheet(64, 8, false);
        t["fundo2_espiritos"] = new Sheet(32, 32, false, SpiritNames());
        t["casa_fumaca"] = new Sheet(20, 26, true);
        foreach (string part in new[] { "", "_cresce", "_bate", "_solta", "_brilha" }) t["casa_bolha" + part] = new Sheet(192, 144, true);
        t["casa_porta"] = new Sheet(20, 40, true);
        t["casa_vilao"] = new Sheet(56, 48, true);
        t["casa_detalhes"] = new Sheet(4, 4, false);
        t["gota"] = new Sheet(4, 4, false);
        t["vagalume"] = new Sheet(16, 16, false);
        foreach (string item in ItemSheets) t[item] = new Sheet(16, 16, false);
        t["cenario_tiles"] = new Sheet(16, 16, false);
        t["poste_checkpoint"] = new Sheet(16, 32, true);
        t["placa_saida"] = new Sheet(44, 40, true);
        t[PantanoTiles] = new Sheet(16, 16, false, Prefixed("pantano_", PantanoTileNames));
        t[PantanoDeco] = new Sheet(32, 32, true, Prefixed("deco_", PantanoDecoNames));
        return t;
    }

    static readonly (string name, float fps, bool loop)[] Clips =
    {
        ("parado", 3f, true), ("andar", 8f, true), ("correr", 12f, true),
        ("pular", 1f, false), ("cair", 1f, false), ("escalar", 6f, true),
    };

    [MenuItem("Bren/Etapa 5/Importar arte")]
    public static void ImportAll()
    {
        Directory.CreateDirectory(ArtFolder);
        Directory.CreateDirectory(AnimFolder);
        string[] files = Directory.GetFiles(SourceFolder, "*.png");
        foreach (string file in files)
            File.Copy(file, $"{ArtFolder}/{Path.GetFileName(file)}", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (string file in files)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            ConfigureTexture($"{ArtFolder}/{name}.png", name);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        BuildAnimator("bren");
        BuildAnimator("vilao");
        AssetDatabase.SaveAssets();
        Debug.Log($"Etapa 5: {files.Length} folhas importadas; Animators da Bren e do vilão criados.");
    }

    // Placed by the corner: centered odd widths would land on half a pixel.
    static readonly string[] CornerSprites = { "fundo3_poco", "fundo3_ponte", "fundo3_arvore_balanco", "casa_bren", "casa_bren_luz" };

    internal static void ConfigureTexture(string path, string name)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = 16f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.isReadable = false;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        var common = new TextureImporterSettings();
        imp.ReadTextureSettings(common);
        common.spriteMeshType = SpriteMeshType.FullRect;   // Required by Tiled mode.
        imp.SetTextureSettings(common);

        if (!Sheets.TryGetValue(name, out Sheet sheet))
        {
            imp.spriteImportMode = SpriteImportMode.Single;
            var single = new TextureImporterSettings();
            imp.ReadTextureSettings(single);
            // Placed by the corner: centered odd widths would land on half a pixel.
            single.spriteAlignment = (int)(name.EndsWith("_balanco") ? SpriteAlignment.TopLeft : SpriteAlignment.Center);
            if (name == "fundo3_balanco")
            {
                single.spriteAlignment = (int)SpriteAlignment.Custom;
                single.spritePivot = new Vector2(19f / 39f, 1f);
            }
            else if (System.Array.IndexOf(CornerSprites, name) >= 0) single.spriteAlignment = (int)SpriteAlignment.BottomLeft;
            if (name.StartsWith("hud_moldura")) single.spriteBorder = new Vector4(5f, 5f, 5f, 5f);
            if (name.StartsWith("ui_")) single.spriteBorder = InterfaceSetup.BorderOf(name);
            imp.SetTextureSettings(single);
            imp.SaveAndReimport();
            return;
        }

        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        provider.InitSpriteEditorDataProvider();
        ISpriteNameFileIdDataProvider ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();

        imp.GetSourceTextureWidthAndHeight(out int texW, out int texH);
        int cols = texW / sheet.w;
        int count = sheet.names != null ? sheet.names.Length : cols;
        if (sheet.names != null && count > cols * (texH / sheet.h))
            Debug.LogError($"Arte: {name}.png tem {cols * (texH / sheet.h)} células, mas a tabela pede {count}. Confira a pasta Tools/arte/saida.");
        // Fixed names keep the sprite IDs when reimporting, so scenes do not lose their references.
        var oldIds = new Dictionary<string, GUID>();
        if (sheet.names != null)
            foreach (SpriteRect r in provider.GetSpriteRects()) oldIds[r.name] = r.spriteID;
        var rects = new SpriteRect[count];
        var pairs = new List<SpriteNameFileIdPair>();
        for (int i = 0; i < count; i++)
        {
            int row = i / cols, col = i % cols;
            string spriteName = sheet.names != null ? sheet.names[i] : $"{name}_{i}";
            rects[i] = new SpriteRect
            {
                name = spriteName,
                rect = new Rect(col * sheet.w, texH - (row + 1) * sheet.h, sheet.w, sheet.h),
                // Repeats from the left so the bubbles are not cut.
                alignment = name == "poca_lama" ? SpriteAlignment.LeftCenter : sheet.feet ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                pivot = name == "poca_lama" ? new Vector2(0f, 0.5f) : sheet.feet ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
                spriteID = oldIds.TryGetValue(spriteName, out GUID id) ? id : GUID.Generate()
            };
            pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
        }
        provider.SetSpriteRects(rects);
        ids.SetNameFileIdPairs(pairs);
        provider.Apply();
        imp.SaveAndReimport();
    }

    public static Sprite[] Frames(string name)
    {
        var list = new List<Sprite>();
        bool sheetNumbered = !Sheets.TryGetValue(name, out Sheet sheet) || sheet.names == null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{ArtFolder}/{name}.png"))
            if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => a.name.Length != b.name.Length && sheetNumbered ? a.name.Length - b.name.Length : string.CompareOrdinal(a.name, b.name));
        return list.ToArray();
    }

    public static Sprite One(string name, int index = 0)
    {
        Sprite[] f = Frames(name);
        return f.Length > index ? f[index] : null;
    }

    public static bool Available => One("bren_parado") != null;

    public static Sprite Named(string sheet, string spriteName)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{ArtFolder}/{sheet}.png"))
            if (o is Sprite s && s.name == spriteName) return s;
        return null;
    }

    public static bool PantanoAvailable => Named(PantanoTiles, "pantano_topo") != null;

    // Does not recreate the Animators: that would change their GUIDs and break scene references.
    [MenuItem("Bren/Cenário/Importar tileset do pântano")]
    public static void ImportPantano()
    {
        foreach (string name in new[] { PantanoTiles, PantanoDeco })
        {
            string src = $"{SourceFolder}/{name}.png";
            if (!File.Exists(src)) { Debug.LogError($"Pântano: falta {src}. Confira a pasta Tools/arte/saida."); return; }
            File.Copy(src, $"{ArtFolder}/{name}.png", true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTexture($"{ArtFolder}/{PantanoTiles}.png", PantanoTiles);
        ConfigureTexture($"{ArtFolder}/{PantanoDeco}.png", PantanoDeco);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        int tiles = 0, deco = 0;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{ArtFolder}/{PantanoTiles}.png")) if (o is Sprite) tiles++;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{ArtFolder}/{PantanoDeco}.png")) if (o is Sprite) deco++;
        if (tiles != PantanoTileNames.Length || deco != PantanoDecoNames.Length)
            Debug.LogError($"Pântano: esperava {PantanoTileNames.Length} tiles e {PantanoDecoNames.Length} decorações, vieram {tiles} e {deco}.");
        else
            Debug.Log($"Pântano: {tiles} tiles e {deco} decorações importados. Agora rode Bren > Ajustes > Rodada 3 para refazer as fases.");
    }

    [MenuItem("Bren/Cenário/Importar poças, bueiro e espinho")]
    public static void ImportProps()
    {
        var names = new List<string>(ItemSheets) { "poca_agua", "poca_lama", "poca_lama_pontas", "bueiro", "espinho_rosas", "placa_saida", "captura", "vagalume", "hud_vagalume", "lesma_pocas", "morcego_guardachuva", "sapo", "lesma_apanha", "sapo_apanha", "lesma_derrete", "sapo_derrete", "morcego_derrete", "respingo", "gota", "vitoria_regia", "vitoria_regia_flor", "vitoria_ondas" };
        foreach (string name in names)
        {
            string src = $"{SourceFolder}/{name}.png";
            if (!File.Exists(src)) { Debug.LogError($"Poças: falta {src}. Confira a pasta Tools/arte/saida."); return; }
            File.Copy(src, $"{ArtFolder}/{name}.png", true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string name in names) ConfigureTexture($"{ArtFolder}/{name}.png", name);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        InterfaceSetup.Import();
        ImportBackdrops();
        Debug.Log($"Poças: água {Frames("poca_agua").Length}, lama {Frames("poca_lama").Length}, bueiro {Frames("bueiro").Length} quadros.");
    }

    const string BackdropFolder = "Assets/_Project/Sprites/Fundos";   // Kept out of the atlas so each level loads only its own.

    static void ImportBackdrops()
    {
        Directory.CreateDirectory(BackdropFolder);
        var files = new List<string>(Directory.GetFiles(SourceFolder, "fundo?_*.png"));
        files.AddRange(Directory.GetFiles(SourceFolder, "casa_*.png"));
        foreach (string file in files) File.Copy(file, $"{BackdropFolder}/{Path.GetFileName(file)}", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string file in files) ConfigureTexture($"{BackdropFolder}/{Path.GetFileName(file)}", Path.GetFileNameWithoutExtension(file));
    }

    public static Sprite Backdrop(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{BackdropFolder}/{name}.png");

    public static Sprite[] BackdropFrames(string name)
    {
        var list = new List<Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{BackdropFolder}/{name}.png"))
            if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => a.name.Length != b.name.Length ? a.name.Length - b.name.Length : string.CompareOrdinal(a.name, b.name));   // _2 must come before _10.
        return list.ToArray();
    }

    public static Sprite[] Spirit(int index)
    {
        var list = new List<Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{BackdropFolder}/fundo2_espiritos.png"))
            if (o is Sprite s && s.name.StartsWith($"espirito_{index}_")) list.Add(s);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list.ToArray();
    }

    public static Color BackdropTopColor(string name)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes($"{BackdropFolder}/{name}.png"));
        Color c = tex.GetPixel(0, tex.height - 1);
        Object.DestroyImmediate(tex);
        return c;
    }

    static void BuildAnimator(string who)
    {
        string path = $"{AnimFolder}/{who}.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        var states = new AnimatorState[Clips.Length];
        for (int i = 0; i < Clips.Length; i++)
        {
            (string name, float fps, bool loop) = Clips[i];
            AnimationClip clip = MakeClip($"{who}_{name}", fps, loop);
            states[i] = sm.AddState(name, new Vector3(260f, i * 60f, 0f));
            states[i].motion = clip;
        }
        sm.defaultState = states[0];
        for (int i = 0; i < states.Length; i++)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(states[i]);
            t.AddCondition(AnimatorConditionMode.Equals, i, "State");
            t.hasExitTime = false;
            t.duration = 0f;
            t.canTransitionToSelf = false;
        }
        AddUmbrellaStates(ctrl, who);
        if (who == "vilao" && Frames("vilao_bueiro").Length > 0) AddDrainState(sm);
    }

    static readonly int[] DrainSequence = { 0, 0, 1, 2, 3, 4, 5, 5, 6, 7, 8, 7, 2, 3, 4, 9, 4, 9, 10, 11, 12, 13, 14, 14 };

    static void AddDrainState(AnimatorStateMachine sm)
    {
        AnimatorState state = FindState(sm, "bueiro");
        if (state == null) state = sm.AddState("bueiro", new Vector3(520f, 0f, 0f));
        state.motion = MakeClip("vilao_bueiro", 8f, false, true, DrainSequence);
    }

    [MenuItem("Bren/Ajustes/Vilão saindo do bueiro")]
    public static void ImportDrain()
    {
        string src = $"{SourceFolder}/vilao_bueiro.png";
        AnimatorController ctrl = Controller("vilao");
        if (!File.Exists(src) || ctrl == null) { Debug.LogError($"Bueiro: falta {src} ou vilao.controller."); return; }
        File.Copy(src, $"{ArtFolder}/vilao_bueiro.png", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTexture($"{ArtFolder}/vilao_bueiro.png", "vilao_bueiro");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        RefreshDrainClip();
    }

    [MenuItem("Bren/Ajustes/Refazer o clipe do bueiro")]
    public static void RefreshDrainClip()
    {
        AnimatorController ctrl = Controller("vilao");
        if (ctrl == null) { Debug.LogError("Bueiro: falta vilao.controller."); return; }
        AddDrainState(ctrl.layers[0].stateMachine);
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"Bueiro: clipe refeito com {Frames("vilao_bueiro").Length} quadros em {DrainSequence.Length} passos.");
    }

    static readonly int[] ThrustSteps = { 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3 };
    internal static float ThrustSeconds => ThrustSteps.Length / 100f;

    static AnimationClip MakeThrustClip() => MakeClip("bren_golpe", 100f, false, true, ThrustSteps);

    [MenuItem("Bren/Ajustes/Estocada com o guarda-chuva")]
    public static void ImportThrust()
    {
        const string sheet = "bren_golpe";
        string src = $"{SourceFolder}/{sheet}.png";
        AnimatorController ctrl = Controller("bren");
        if (!File.Exists(src) || ctrl == null) { Debug.LogError($"Estocada: falta {src} ou bren.controller."); return; }
        File.Copy(src, $"{ArtFolder}/{sheet}.png", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTexture($"{ArtFolder}/{sheet}.png", sheet);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AnimatorState state = FindState(ctrl.layers[0].stateMachine, "golpe");
        if (state == null) { Debug.LogError("Estocada: o Animator da Bren não tem o estado 'golpe'."); return; }
        state.motion = MakeThrustClip();
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        GuardaChuvaSetup.ApplyTuning();
        Debug.Log($"Estocada: {Frames(sheet).Length} quadros importados.");
    }

    [MenuItem("Bren/Ajustes/Bren na escada")]
    public static void ImportClimb()
    {
        const string sheet = "bren_escalar";
        string src = $"{SourceFolder}/{sheet}.png";
        AnimatorController ctrl = Controller("bren");
        if (!File.Exists(src) || ctrl == null) { Debug.LogError($"Escada: falta {src} ou bren.controller."); return; }
        File.Copy(src, $"{ArtFolder}/{sheet}.png", true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTexture($"{ArtFolder}/{sheet}.png", sheet);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AnimatorState state = FindState(ctrl.layers[0].stateMachine, "escalar");
        if (state == null) { Debug.LogError("Escada: o Animator da Bren não tem o estado 'escalar'."); return; }
        state.motion = MakeClip(sheet, 6f, true);
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"Escada: {Frames(sheet).Length} quadros importados.");
    }

    const string UmbrellaLayer = "GuardaChuva";

    // Adds to the existing Animators: recreating them changes the GUID and breaks scene references.
    [MenuItem("Bren/Guarda-chuva/Importar sprites e animações do guarda-chuva")]
    public static void ImportUmbrella()
    {
        foreach (string name in new[] { "bren_planar", "bren_golpe" })
        {
            string src = $"{SourceFolder}/{name}.png";
            if (!File.Exists(src)) { Debug.LogError($"Guarda-chuva: falta {src}. Confira a pasta Tools/arte/saida."); return; }
            File.Copy(src, $"{ArtFolder}/{name}.png", true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTexture($"{ArtFolder}/bren_planar.png", "bren_planar");
        ConfigureTexture($"{ArtFolder}/bren_golpe.png", "bren_golpe");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (string who in new[] { "bren", "vilao" })
        {
            AnimatorController ctrl = Controller(who);
            if (ctrl == null) { Debug.LogError($"Guarda-chuva: {who}.controller não existe. Rode Bren > Etapa 5 > Importar arte."); return; }
            AddUmbrellaStates(ctrl, who);
            EditorUtility.SetDirty(ctrl);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Guarda-chuva: folhas importadas; planar e golpe adicionados ao Animator da Bren.");
    }

    // The attack used to be a separate layer; mixing it with the base left the wrong sprite after attacking and
    // gliding, so the old layer is removed here.
    static void AddUmbrellaStates(AnimatorController ctrl, string who)
    {
        const int Glide = (int)PlayerState.Glide;
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        if (who != "bren")
        {
            AnimatorState fall = FindState(sm, "cair");
            if (fall != null && FindState(sm, "planar") == null && !HasStateTransition(sm, Glide))
                AddStateTransition(sm, fall, Glide);
            return;
        }

        if (FindState(sm, "planar") == null)
        {
            AnimatorState glide = sm.AddState("planar", new Vector3(260f, Clips.Length * 60f, 0f));
            glide.motion = MakeClip("bren_planar", 6f, true);
            AddStateTransition(sm, glide, Glide);
        }

        RemoveOldUmbrellaLayer(ctrl);
        if (FindState(sm, "golpe") == null)
            AddAttackState(sm, MakeThrustClip());
    }

    static void AddAttackState(AnimatorStateMachine sm, AnimationClip clip)
    {
        AnimatorState swing = sm.AddState("golpe", new Vector3(260f, (Clips.Length + 1) * 60f, 0f));
        swing.motion = clip;
        AddStateTransition(sm, swing, (int)PlayerState.Attack);
    }

    static bool RemoveOldUmbrellaLayer(AnimatorController ctrl)
    {
        bool changed = false;
        for (int i = ctrl.layers.Length - 1; i > 0; i--)
            if (ctrl.layers[i].name == UmbrellaLayer) { ctrl.RemoveLayer(i); changed = true; }
        for (int i = ctrl.parameters.Length - 1; i >= 0; i--)
            if (ctrl.parameters[i].name == "Attack") { ctrl.RemoveParameter(i); changed = true; }
        return changed;
    }

    internal static bool MoveAttackToBaseLayer()
    {
        AnimatorController ctrl = Controller("bren");
        if (ctrl == null) { Debug.LogError("Ajustes: bren.controller não existe. Rode Bren > Etapa 5 > Importar arte."); return false; }
        bool changed = RemoveOldUmbrellaLayer(ctrl);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        if (FindState(sm, "golpe") == null)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimFolder}/bren_golpe.anim");
            if (clip == null) { Debug.LogError("Ajustes: falta bren_golpe.anim. Rode Bren > Guarda-chuva > Importar sprites."); return changed; }
            AddAttackState(sm, clip);
            changed = true;
        }
        if (!changed) return false;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return true;
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState c in sm.states)
            if (c.state.name == name) return c.state;
        return null;
    }

    static bool HasStateTransition(AnimatorStateMachine sm, int value)
    {
        foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            foreach (AnimatorCondition c in t.conditions)
                if (c.parameter == "State" && c.mode == AnimatorConditionMode.Equals && Mathf.Approximately(c.threshold, value))
                    return true;
        return false;
    }

    static void AddStateTransition(AnimatorStateMachine sm, AnimatorState target, int value)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(target);
        t.AddCondition(AnimatorConditionMode.Equals, value, "State");
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = false;
    }

    // holdLast repeats the last frame so it lasts a full frame before the clip ends.
    static AnimationClip MakeClip(string sheet, float fps, bool loop, bool holdLast = false, int[] order = null)
    {
        string path = $"{AnimFolder}/{sheet}.anim";
        AssetDatabase.DeleteAsset(path);
        Sprite[] frames = Frames(sheet);
        if (order != null) frames = System.Array.ConvertAll(order, i => frames[i]);
        var clip = new AnimationClip { frameRate = fps };
        var binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
        int extra = holdLast && frames.Length > 0 ? 1 : 0;
        var keys = new ObjectReferenceKeyframe[frames.Length + extra];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        if (extra == 1) keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    internal static AnimatorController Controller(string who) =>
        AssetDatabase.LoadAssetAtPath<AnimatorController>($"{AnimFolder}/{who}.controller");
}

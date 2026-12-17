using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ImportarComidasAR
{
    const string Root = "Assets/CardapioRA/Modelos";
    const string PrefabRoot = "Assets/CardapioRA/PrefabsAR";
    const string Marker = "Assets/CardapioRA/Editor/IMPORTAR_MODELOS.flag";
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    static readonly string ReportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Documentacao/Modelos_3D/Importacao_AR_relatorio.txt");
    static Shader urpLit;

    static string AssetFullPath(string assetPath) => Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath.Replace('/', Path.DirectorySeparatorChar));

    static ImportarComidasAR()
    {
        EditorApplication.delayCall += RunIfRequested;
    }

    [MenuItem("Cardapio RA/Importar modelos/Drink, Petit Gateau e Coxinha")]
    public static void ImportarPeloMenu()
    {
        try
        {
            BuildAndConfigure();
            WriteReport("Importação concluída. A cena SampleScene foi atualizada e salva.\n\n" + ReportDetails());
            Debug.Log("Cardapio RA: drink, petit gâteau e coxinha importados; catálogo e miniaturas atualizados.");
        }
        catch (Exception ex) { WriteReport("ERRO\n" + ex); Debug.LogException(ex); throw; }
    }

    static void RunIfRequested()
    {
        string markerPath = AssetFullPath(Marker);
        if (!File.Exists(markerPath)) return;
        try
        {
            BuildAndConfigure();
            File.Delete(markerPath);
            WriteReport("Importação concluída. A cena SampleScene foi atualizada e salva.\n\n" + ReportDetails());
            Debug.Log("Cardapio RA: drink, petit gâteau e coxinha importados; catálogo e miniaturas atualizados.");
        }
        catch (Exception ex)
        {
            if (File.Exists(markerPath)) File.Delete(markerPath);
            WriteReport("ERRO NA IMPORTAÇÃO\n" + ex);
            Debug.LogException(ex);
        }
    }

    static void BuildAndConfigure()
    {
        if (Application.dataPath.Replace('\\','/').IndexOf("AR_Luminaria/Assets", StringComparison.OrdinalIgnoreCase) < 0)
            throw new InvalidOperationException("O editor aberto não é o projeto AR_Luminaria: " + Application.dataPath);
        urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (!urpLit) throw new InvalidOperationException("Shader URP/Lit não foi encontrado. Confirme que o projeto está no URP.");

        Directory.CreateDirectory(AssetFullPath(PrefabRoot));
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ImportRequiredAssets();
        ConfigureTextureImporters();
        var mats = CreateMaterials();
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var cox = CreateARPrefab("Coxinha_Carne_Seca_AR", Root + "/Coxinha/coxinha_ros.fbx", PrefabRoot + "/Coxinha_Carne_Seca_AR.prefab", 0.29f, false, FoodKind.Coxinha, mats);
        var petit = CreateARPrefab("Petit_Gateau_AR", Root + "/PetitGateau/PetitGateauROS.prefab", PrefabRoot + "/Petit_Gateau_AR.prefab", 0.24f, false, FoodKind.Petit, mats);
        var drink = CreateARPrefab("Drink_Vermelho_AR", Root + "/Drink/drink_v3.fbx", PrefabRoot + "/Drink_Vermelho_AR.prefab", 0.21f, true, FoodKind.Drink, mats);

        var spawner = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<MonoBehaviour>(true))
            .SingleOrDefault(component => component && component.GetType().Name == "ObjectSpawner");
        if (!spawner) throw new InvalidOperationException("Não encontrei ObjectSpawner em SampleScene.");
        var serialized = new SerializedObject(spawner);
        var catalog = serialized.FindProperty("m_ObjectPrefabs");
        if (catalog == null || catalog.arraySize < 4)
            throw new InvalidOperationException("O catálogo precisa de pelo menos quatro opções para manter o prato atual e substituir três formas geométricas.");

        // O índice 0 (prato já configurado) e as opções 4–6 ficam preservados. Os botões 1–3 viram os novos alimentos.
        catalog.GetArrayElementAtIndex(1).objectReferenceValue = cox;
        catalog.GetArrayElementAtIndex(2).objectReferenceValue = petit;
        catalog.GetArrayElementAtIndex(3).objectReferenceValue = drink;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawner);
        UpdateMenuIcons(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Não consegui salvar SampleScene.");
        AssetDatabase.SaveAssets();
    }

    static void ImportRequiredAssets()
    {
        string[] paths = {
            Root+"/Coxinha/coxinha_ros.fbx", Root+"/Drink/drink_v3.fbx", Root+"/Drink/V3Textures/Bebida_Espuma_cor.png", Root+"/Drink/V3Textures/Bebida_Espuma_normal.png",
            Root+"/PetitGateau/PetitGateauROS.prefab", Root+"/PetitGateau/PetitGateau.fbx",
            Root+"/Icons/coxinha.png", Root+"/Icons/petit_gateau.png", Root+"/Icons/drink.png"
        };
        foreach (string path in paths)
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    }

    static void ConfigureTextureImporters()
    {
        string assetsPath = AssetFullPath("Assets");
        foreach (string path in Directory.GetFiles(AssetFullPath(Root), "*.png", SearchOption.AllDirectories))
        {
            string assetPath = "Assets/" + path.Substring(assetsPath.Length + 1).Replace('\\','/');
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (!importer) continue;
            bool isNormal = assetPath.EndsWith("_normal.png", StringComparison.OrdinalIgnoreCase) ||
                            assetPath.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
            bool isIcon = assetPath.StartsWith(Root + "/Icons/", StringComparison.OrdinalIgnoreCase);
            var wantedType = isNormal ? TextureImporterType.NormalMap : (isIcon ? TextureImporterType.Sprite : TextureImporterType.Default);
            bool changed = importer.textureType != wantedType || importer.maxTextureSize != (isIcon ? 512 : 1024) || importer.textureCompression != TextureImporterCompression.Compressed || importer.mipmapEnabled != !isIcon || (isIcon && (!importer.alphaIsTransparency || !importer.crunchedCompression));
            importer.textureType = wantedType;
            importer.maxTextureSize = isIcon ? 512 : 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.mipmapEnabled = !isIcon;
            if (isIcon)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.crunchedCompression = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        var m = new Dictionary<string, Material>();
        Texture2D T(string relative) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/" + relative);
        m["coxCrosta"] = MakeMaterial("AR_Cox_Crosta", T("Coxinha/tex/crosta_albedo.png"), T("Coxinha/tex/crosta_normal.png"), new Color(1,1,1,1), .20f, false, true);
        m["coxPrato"] = MakeMaterial("AR_Cox_Prato", T("Coxinha/tex/prato_albedo.png"), null, Color.white, .48f, false, false);
        m["coxPotinho"] = MakeMaterial("AR_Cox_Potinho", null, null, new Color(.012f,.009f,.008f,1), .88f, false, false);
        m["coxMolho"] = MakeMaterial("AR_Cox_Molho", T("Coxinha/tex/molho_albedo.png"), T("Coxinha/tex/molho_normal.png"), Color.white, .48f, false, false);
        m["coxSalsinha"] = MakeMaterial("AR_Cox_Salsinha", T("Coxinha/tex/salsinha_albedo.png"), null, Color.white, .35f, false, true);

        m["petBolo"] = MakeMaterial("AR_Petit_Bolo", T("PetitGateau/texturas/Bolo_BaseColor.png"), T("PetitGateau/texturas/Bolo_Normal.png"), Color.white, .24f, false, false);
        m["petCalda"] = MakeMaterial("AR_Petit_Calda", T("PetitGateau/texturas/Calda_BaseColor.png"), T("PetitGateau/texturas/Calda_Normal.png"), Color.white, .72f, false, false);
        m["petFarofa"] = MakeMaterial("AR_Petit_Farofa", T("PetitGateau/texturas/Farofa_BaseColor.png"), T("PetitGateau/texturas/Farofa_Normal.png"), Color.white, .32f, false, false);
        m["petFolha"] = MakeMaterial("AR_Petit_Folha", T("PetitGateau/texturas/Folha_BaseColor.png"), T("PetitGateau/texturas/Folha_Normal.png"), Color.white, .36f, false, true);
        m["petPrato"] = MakeMaterial("AR_Petit_Prato", T("PetitGateau/texturas/Prato_BaseColor.png"), T("PetitGateau/texturas/Prato_Normal.png"), Color.white, .55f, false, false);
        m["petSorvete"] = MakeMaterial("AR_Petit_Sorvete", T("PetitGateau/texturas/Sorvete_BaseColor.png"), T("PetitGateau/texturas/Sorvete_Normal.png"), Color.white, .27f, false, false);

        m["drinkVidro"] = MakeMaterial("AR_Drink_Vidro", null, null, new Color(.88f,.95f,1f,.16f), .96f, true, false);
        m["drinkGelo"] = MakeMaterial("AR_Drink_Gelo", null, null, new Color(.88f,.58f,.62f,.42f), .86f, true, false);
        m["drinkBebida"] = MakeMaterial("AR_Drink_Bebida", T("Drink/V3Textures/Bebida_Espuma_cor.png"), T("Drink/V3Textures/Bebida_Espuma_normal.png"), Color.white, .28f, false, false);
        if (m["drinkBebida"].HasProperty("_BumpScale")) m["drinkBebida"].SetFloat("_BumpScale", .45f);
        m["drinkLimao"] = MakeMaterial("AR_Drink_Limao", null, null, new Color(.96f,.72f,.10f,1), .42f, false, false);
        m["drinkManjericao"] = MakeMaterial("AR_Drink_Manjericao", null, null, new Color(.10f,.42f,.08f,1), .34f, false, true);
        m["drinkPolpa"] = MakeMaterial("AR_Drink_Polpa", null, null, new Color(.99f,.91f,.61f,1), .38f, false, false);
        m["drinkSemente"] = MakeMaterial("AR_Drink_Semente", null, null, new Color(.30f,.19f,.08f,1), .32f, false, false);
        m["fallback"] = MakeMaterial("AR_Fallback", null, null, new Color(.55f,.32f,.16f,1), .32f, false, false);
        AssetDatabase.SaveAssets();
        return m;
    }

    static Material MakeMaterial(string name, Texture2D albedo, Texture2D normal, Color color, float smoothness, bool transparent, bool twoSided)
    {
        string path = Root + "/MaterialsAR/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(urpLit);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = urpLit;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
        if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normal);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", twoSided ? 0f : 2f);
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 1f);
        if (material.HasProperty("_EnvironmentReflections")) material.SetFloat("_EnvironmentReflections", 1f);
        if (normal) { material.EnableKeyword("_NORMALMAP"); material.SetFloat("_BumpScale", .8f); }
        else material.DisableKeyword("_NORMALMAP");
        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            material.SetFloat("_Surface", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.One);
            material.SetInt("_DstBlend", (int)BlendMode.Zero);
            material.SetInt("_ZWrite", 1);
            material.SetOverrideTag("RenderType", "Opaque");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.Geometry;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    enum FoodKind { Coxinha, Petit, Drink }

    static GameObject CreateARPrefab(string displayName, string sourcePath, string outputPath, float targetSize, bool targetIsHeight, FoodKind kind, Dictionary<string, Material> mats)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MobileARTemplateAssets/Prefabs/CubeVariant.prefab");
        if (!source) throw new InvalidOperationException("Modelo não importado: " + sourcePath);
        if (!template) throw new InvalidOperationException("Prefab AR de referência não encontrado: CubeVariant.prefab");
        var scene = SceneManager.GetActiveScene();
        var root = (GameObject)PrefabUtility.InstantiatePrefab(template, scene);
        if (!root) throw new InvalidOperationException("Não consegui instanciar o template AR.");
        try
        {
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = displayName;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            if (!visual) { visual = UnityEngine.Object.Instantiate(source, root.transform, false); }
            visual.name = displayName + "_Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            ConfigureVisualMaterials(visual, kind, mats);
            var renderers = visual.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("O modelo não possui renderers: " + sourcePath);
            Bounds bounds = GetBounds(renderers);
            float measured = targetIsHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
            if (measured < .0001f) throw new InvalidOperationException("Dimensão inválida para " + displayName);
            visual.transform.localScale *= targetSize / measured;
            bounds = GetBounds(renderers);
            visual.transform.position += root.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = GetBounds(renderers);

            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center - root.transform.position;
            box.size = new Vector3(Mathf.Max(.03f,bounds.size.x*1.04f), Mathf.Max(.025f,bounds.size.y*1.04f), Mathf.Max(.03f,bounds.size.z*1.04f));
            var grab = root.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(c => c && c.GetType().Name == "XRGrabInteractable");
            if (grab)
            {
                var grabSO = new SerializedObject(grab);
                var colliders = grabSO.FindProperty("m_Colliders");
                if (colliders != null) { colliders.arraySize = 1; colliders.GetArrayElementAtIndex(0).objectReferenceValue = box; grabSO.ApplyModifiedPropertiesWithoutUndo(); }
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(root, outputPath);
            if (!saved) throw new InvalidOperationException("Não consegui salvar prefab AR: " + outputPath);
            return saved;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Bounds GetBounds(Renderer[] renderers)
    {
        Bounds b = renderers[0].bounds;
        for (int i=1;i<renderers.Length;i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void ConfigureVisualMaterials(GameObject visual, FoodKind kind, Dictionary<string, Material> m)
    {
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i=0;i<materials.Length;i++)
            {
                string key = ((materials[i] ? materials[i].name : "") + " " + renderer.gameObject.name).ToLowerInvariant();
                if (kind == FoodKind.Drink && !IsDrinkPart(key)) { renderer.enabled = false; continue; }
                materials[i] = SelectMaterial(kind, key, m);
            }
            renderer.sharedMaterials = materials;
            EditorUtility.SetDirty(renderer);
        }
    }

    static bool IsDrinkPart(string key)
    {
        return key.Contains("taca") || key.Contains("vidro") || key.Contains("bebida") ||
               key.Contains("gelo") || key.Contains("ice") || key.Contains("limao") || key.Contains("limão") ||
               key.Contains("manjeric") || key.Contains("folha") || key.Contains("talo") || key.Contains("semente");
    }

    static Material SelectMaterial(FoodKind kind, string key, Dictionary<string, Material> m)
    {
        if (kind == FoodKind.Coxinha)
        {
            if (key.Contains("prato")) return m["coxPrato"];
            if (key.Contains("potinho")) return m["coxPotinho"];
            if (key.Contains("molho")) return m["coxMolho"];
            if (key.Contains("salsinha") || key.Contains("salsa")) return m["coxSalsinha"];
            return m["coxCrosta"];
        }
        if (kind == FoodKind.Petit)
        {
            if (key.Contains("calda")) return m["petCalda"];
            if (key.Contains("farofa")) return m["petFarofa"];
            if (key.Contains("folha")) return m["petFolha"];
            if (key.Contains("prato")) return m["petPrato"];
            if (key.Contains("sorvete")) return m["petSorvete"];
            return m["petBolo"];
        }
        if (key.Contains("vidro") || key.Contains("crystal")) return m["drinkVidro"];
        if (key.Contains("gelo") || key.Contains("ice")) return m["drinkGelo"];
        if (key.Contains("polpa")) return m["drinkPolpa"];
        if (key.Contains("casca") || key.Contains("limao") || key.Contains("limão")) return m["drinkLimao"];
        if (key.Contains("manjeric") || key.Contains("talo")) return m["drinkManjericao"];
        if (key.Contains("semente")) return m["drinkSemente"];
        if (key.Contains("mesa")) return m["fallback"];
        return m["drinkBebida"];
    }

    static void UpdateMenuIcons(Scene scene)
    {
        var sprites = new Dictionary<int, Sprite> {
            {1, AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Icons/coxinha.png")},
            {2, AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Icons/petit_gateau.png")},
            {3, AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Icons/drink.png")}
        };
        int assigned = 0;
        foreach (var button in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Button>(true)))
        {
            var so = new SerializedObject(button);
            var calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls == null) continue;
            for (int c=0;c<calls.arraySize;c++)
            {
                var call = calls.GetArrayElementAtIndex(c);
                var method = call.FindPropertyRelative("m_MethodName");
                if (method == null || method.stringValue != "SetObjectToSpawn") continue;
                int index = call.FindPropertyRelative("m_Arguments").FindPropertyRelative("m_IntArgument").intValue;
                if (!sprites.TryGetValue(index, out var sprite) || !sprite) continue;
                var image = button.GetComponentsInChildren<Image>(true).FirstOrDefault(x => x.gameObject.name == "ObjectIcon");
                if (!image) image = button.GetComponentsInChildren<Image>(true).FirstOrDefault(x => x.gameObject.name == "Icon");
                if (!image) { Debug.LogWarning("Botão do índice " + index + " não tem Image ObjectIcon/Icon para atualizar."); continue; }
                image.sprite = sprite;
                image.preserveAspect = true;
                image.color = Color.white;
                EditorUtility.SetDirty(image);
                button.gameObject.name = index == 1 ? "Button (Coxinha)" : index == 2 ? "Button (Petit Gateau)" : "Button (Drink)";
                EditorUtility.SetDirty(button.gameObject);
                assigned++;
                break;
            }
        }
        Debug.Log("Miniaturas de comida atualizadas: " + assigned + "/3.");
    }

    static void WriteReport(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, text + "\n");
    }

    static string ReportDetails()
    {
        return "Prefabs: " + PrefabRoot + "/Coxinha_Carne_Seca_AR.prefab, " + PrefabRoot + "/Petit_Gateau_AR.prefab, " + PrefabRoot + "/Drink_Vermelho_AR.prefab.\n" +
               "Catálogo SampleScene: índice 0 preservado; 1 Coxinha; 2 Petit Gâteau; 3 Drink; 4–6 preservados.\n" +
               "Tamanhos: pratos 0,29 m / 0,24 m; drink 0,21 m de altura.\n" +
               "Materiais novos URP/Lit; vidro transparente simples sem refração.\n" +
               "Aviso: o preview da câmera do celular precisa ser conferido no aparelho Android para validar iluminação/transparência em ambiente real.";
    }
}


using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PrepararApresentacaoAR
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string IconRoot = "Assets/CardapioRA/Modelos/Icons/";
    const string ReportPath = "Documentacao/Modelos_3D/Apresentacao_AR_relatorio.txt";

    [MenuItem("Cardapio RA/Apresentacao/Preparar para apresentacao")]
    static void Run()
    {
        ConfigureSprite(IconRoot + "menu_hamburger.png");
        ConfigureSprite(IconRoot + "rolinhos_plate.png");
        ConfigureSprite(IconRoot + "coxinha.png");
        ConfigureSprite(IconRoot + "petit_gateau.png");
        ConfigureSprite(IconRoot + "drink.png");
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var allObjects = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject).ToList();

        var spawner = FindBehaviour(roots, "ObjectSpawner");
        if (!spawner) throw new InvalidOperationException("ObjectSpawner não encontrado na SampleScene.");
        var spawnerData = new SerializedObject(spawner);
        var prefabList = spawnerData.FindProperty("m_ObjectPrefabs");
        if (prefabList == null || prefabList.arraySize < 4)
            throw new InvalidOperationException("O catálogo não contém os quatro pratos esperados.");
        for (int i = 0; i < 4; i++)
            if (!prefabList.GetArrayElementAtIndex(i).objectReferenceValue)
                throw new InvalidOperationException("O prato de índice " + i + " não está vinculado.");
        prefabList.arraySize = 4;
        spawnerData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawner);

        var sprites = new[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "rolinhos_plate.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "coxinha.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "petit_gateau.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "drink.png")
        };
        var labels = new[] { "Rolinhos", "Coxinha", "Petit Gâteau", "Drink" };
        var menuButtons = roots.SelectMany(root => root.GetComponentsInChildren<Button>(true));
        int configured = 0;
        foreach (var button in menuButtons)
        {
            if (!TryGetSpawnIndex(button, out int index)) continue;
            if (index >= 4)
            {
                button.gameObject.SetActive(false);
                EditorUtility.SetDirty(button.gameObject);
                continue;
            }

            button.gameObject.name = "Button (" + labels[index] + ")";
            button.gameObject.SetActive(true);
            var icon = FindNamedImage(button.gameObject, "ObjectIcon", "Icon");
            if (icon && sprites[index])
            {
                icon.sprite = sprites[index];
                icon.preserveAspect = true;
                icon.color = Color.white;
                EditorUtility.SetDirty(icon);
            }

            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.text = labels[index];
                EditorUtility.SetDirty(label);
            }
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                label.text = labels[index];
                EditorUtility.SetDirty(label);
            }
            EditorUtility.SetDirty(button.gameObject);
            configured++;
        }

        var createButtonObject = FindObject(allObjects, "Create Button");
        var menuManager = FindBehaviour(roots, "ARTemplateMenuManager");
        if (!createButtonObject || !menuManager)
            throw new InvalidOperationException("Botão inicial ou ARTemplateMenuManager não encontrado.");
        menuManager.enabled = true;
        EditorUtility.SetDirty(menuManager);
        createButtonObject.SetActive(true);
        var hamburger = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "menu_hamburger.png");
        var createImages = createButtonObject.GetComponentsInChildren<Image>(true);
        var iconImage = createImages.FirstOrDefault(image => image.gameObject.name == "Icon");
        if (!iconImage) iconImage = createImages.FirstOrDefault(image => image.gameObject.name != "Background");
        if (!iconImage || !hamburger)
            throw new InvalidOperationException("Ícone de menu ou imagem do botão inicial não encontrado.");
        iconImage.sprite = hamburger;
        iconImage.preserveAspect = true;
        iconImage.color = Color.white;
        EditorUtility.SetDirty(iconImage);

        string[] hideNames =
        {
            "Hints Button",
            "Options Button",
            "Options Modal",
            "Debug Plane Toggle",
            "Debug Menu Toggle",
            "Remove Objects Button",
            "Greeting Prompt"
        };
        foreach (var name in hideNames)
        {
            var go = FindObject(allObjects, name);
            if (go)
            {
                go.SetActive(false);
                EditorUtility.SetDirty(go);
            }
        }

        var goalManager = FindBehaviour(roots, "GoalManager");
        if (goalManager)
        {
            goalManager.enabled = false;
            EditorUtility.SetDirty(goalManager);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ReportPath)));
        File.WriteAllText(ReportPath,
            "Preparacao da SampleScene para apresentacao AR\n" +
            "Catalogo reduzido a quatro pratos: Rolinhos, Coxinha, Petit Gateau e Drink.\n" +
            "Formas de teste removidas do catalogo; controles de dicas, opcoes e depuracao ocultos.\n" +
            "Botao inicial atualizado com icone de menu; orientacao visual de planos AR desativada, mantendo o rastreamento.\n" +
            "Menu de pratos preservado e ligado ao ObjectSpawner; botao de apagar permanece disponivel quando um objeto e selecionado.\n" +
            "Botoes de pratos configurados: " + configured + "/4.\n" +
            "Para verificar em dispositivo, execute a cena no Android e confirme camera, deteccao de superficie e exibicao dos quatro modelos.\n",
            new System.Text.UTF8Encoding(false));
        Debug.Log("Apresentacao AR preparada: quatro pratos, icone de menu e controles extras ocultos.");
    }

    static void ConfigureSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException("Imagem nao encontrada: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();
    }

    static MonoBehaviour FindBehaviour(GameObject[] roots, string typeName)
    {
        return roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
            .FirstOrDefault(component => component && component.GetType().Name == typeName);
    }

    static GameObject FindObject(IEnumerable<GameObject> objects, string objectName)
    {
        return objects.FirstOrDefault(go => go && go.name == objectName);
    }

    static Image FindNamedImage(GameObject root, params string[] names)
    {
        var images = root.GetComponentsInChildren<Image>(true);
        foreach (var name in names)
        {
            var match = images.FirstOrDefault(image => image.gameObject.name == name);
            if (match) return match;
        }
        return null;
    }

    static bool TryGetSpawnIndex(Button button, out int index)
    {
        index = -1;
        var data = new SerializedObject(button);
        var calls = data.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        if (calls == null) return false;
        for (int i = 0; i < calls.arraySize; i++)
        {
            var call = calls.GetArrayElementAtIndex(i);
            var method = call.FindPropertyRelative("m_MethodName");
            if (method == null || method.stringValue != "SetObjectToSpawn") continue;
            index = call.FindPropertyRelative("m_Arguments").FindPropertyRelative("m_IntArgument").intValue;
            return true;
        }
        return false;
    }
}
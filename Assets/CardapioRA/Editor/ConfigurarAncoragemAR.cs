using System;
using System.Linq;
using System.IO;
using UnityEditor.Build.Reporting;
using CardapioRA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

public static class ConfigurarAncoragemAR
{
    [MenuItem("Cardapio RA/Apresentacao/Gerar APK com pratos fixos")]
    public static void ConfigureAndBuild()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Selecione Android antes do build.");

        Configure();
        var output = Path.GetFullPath(Path.Combine("Builds", "AR_Luminaria_PratosFixos.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build Android: " + report.summary.result);
        Debug.Log("APK com pratos fixos gerado: " + output);
    }

    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Cardapio RA/Apresentacao/Fixar pratos na superficie")]
    static void Configure()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException();
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        var roots = scene.GetRootGameObjects();
        var behaviours = roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();

        var origin = behaviours.OfType<XROrigin>().FirstOrDefault();
        if (!origin)
            throw new InvalidOperationException("Nao encontrei XROrigin na SampleScene.");

        var anchorManager = origin.GetComponent<ARAnchorManager>();
        if (!anchorManager)
            anchorManager = Undo.AddComponent<ARAnchorManager>(origin.gameObject);
        anchorManager.enabled = true;

        var objectSpawner = behaviours.OfType<ObjectSpawner>().FirstOrDefault();
        if (!objectSpawner)
            throw new InvalidOperationException("Nao encontrei ObjectSpawner na SampleScene.");

        var spawnTrigger = behaviours.OfType<ARInteractorSpawnTrigger>().FirstOrDefault();
        if (!spawnTrigger)
            throw new InvalidOperationException("Nao encontrei ARInteractorSpawnTrigger na SampleScene.");

        var anchoredSpawner = objectSpawner.GetComponent<ARAnchoredObjectSpawner>();
        if (!anchoredSpawner)
            anchoredSpawner = Undo.AddComponent<ARAnchoredObjectSpawner>(objectSpawner.gameObject);

        var anchoredSpawnerData = new SerializedObject(anchoredSpawner);
        anchoredSpawnerData.FindProperty("m_AnchorManager").objectReferenceValue = anchorManager;
        anchoredSpawnerData.FindProperty("m_ObjectSpawner").objectReferenceValue = objectSpawner;
        anchoredSpawnerData.FindProperty("m_ARInteractor").objectReferenceValue = spawnTrigger.arInteractor;
        anchoredSpawnerData.ApplyModifiedPropertiesWithoutUndo();

        var triggerData = new SerializedObject(spawnTrigger);
        var calls = triggerData.FindProperty("m_ObjectSpawnTriggered.m_PersistentCalls.m_Calls");
        if (calls == null)
            throw new InvalidOperationException("O evento de colocacao de prato nao foi encontrado.");

        calls.arraySize = 1;
        var call = calls.GetArrayElementAtIndex(0);
        call.FindPropertyRelative("m_Target").objectReferenceValue = anchoredSpawner;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue =
            typeof(ARAnchoredObjectSpawner).FullName + ", " + typeof(ARAnchoredObjectSpawner).Assembly.GetName().Name;
        call.FindPropertyRelative("m_MethodName").stringValue = "SpawnAtSurface";
        call.FindPropertyRelative("m_Mode").intValue = 0; // Dynamic event arguments: position and normal.
        call.FindPropertyRelative("m_CallState").intValue = 2;
        triggerData.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(anchorManager);
        EditorUtility.SetDirty(anchoredSpawner);
        EditorUtility.SetDirty(spawnTrigger);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Nao consegui salvar a SampleScene.");

        AssetDatabase.SaveAssets();
        Debug.Log("Ancoragem AR configurada: os pratos passam a acompanhar uma ancora no ponto de toque; a base dos modelos permanece alinhada a superficie.");
    }
}
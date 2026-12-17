using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class ImportarPratoAR
{
    private const string Pasta = "Assets/CardapioRA";
    [MenuItem("Cardapio RA/Configurar prato na SampleScene")]
    private static void Configurar()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
            throw new InvalidOperationException("Abra Assets/Scenes/SampleScene.unity primeiro.");
        var spawner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
            .Single(component => component && component.GetType().Name == "ObjectSpawner");
        var settings = new SerializedObject(spawner);
        var catalogo = settings.FindProperty("m_ObjectPrefabs");
        if (catalogo == null || catalogo.arraySize < 1)
            throw new InvalidOperationException("O catalogo do Object Spawner esta vazio.");
        var cube = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MobileARTemplateAssets/Prefabs/CubeVariant.prefab");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Pasta + "/Prato_Rolinhos_Rascunho.fbx");
        if (!cube || !model)
            throw new InvalidOperationException("Confira se o prefab do cubo e o FBX foram importados.");
        var plate = (GameObject)PrefabUtility.InstantiatePrefab(cube, scene);
        try
        {
            PrefabUtility.UnpackPrefabInstance(plate, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            plate.name = "Prato_Rolinhos_AR";
            plate.transform.localScale = Vector3.one;
            foreach (var renderer in plate.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, plate.transform);
            visual.transform.localPosition = Vector3.zero;
            var renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException("O FBX ficou sem malhas visiveis.");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            var width = Mathf.Max(bounds.size.x, bounds.size.z);
            if (width < 0.0001f) throw new InvalidOperationException("O FBX ficou com dimensoes invalidas.");
            visual.transform.localScale *= 0.30f / width;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            visual.transform.position += plate.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var collider in plate.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            var box = plate.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, bounds.size.y / 2f, 0f);
            box.size = bounds.size;
            var grab = plate.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(component => component && component.GetType().Name == "XRGrabInteractable");
            if (grab)
            {
                var grabSettings = new SerializedObject(grab);
                var colliders = grabSettings.FindProperty("m_Colliders");
                if (colliders != null)
                {
                    colliders.arraySize = 1;
                    colliders.GetArrayElementAtIndex(0).objectReferenceValue = box;
                    grabSettings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(plate, Pasta + "/Prato_Rolinhos_AR.prefab");
            if (!prefab) throw new InvalidOperationException("Nao foi possivel salvar o prefab.");
            Undo.RecordObject(spawner, "Colocar prato no catalogo de RA");
            catalogo.GetArrayElementAtIndex(0).objectReferenceValue = prefab;
            settings.ApplyModifiedProperties();
        }
        finally { DestroyTemporary(plate); }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Prato configurado no primeiro botao. Confira a cena e salve com Ctrl+S.");
    }

    private static void DestroyTemporary(GameObject plate) => UnityEngine.Object.DestroyImmediate(plate);
}

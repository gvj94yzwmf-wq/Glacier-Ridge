using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class BlankAlpineCanvasMenu
{
    [MenuItem("Tools/Worldbuilding/Create Blank Alpine Terrain")]
    private static void CreateBlankTerrain()
    {
        Terrain existingTerrain = Object.FindAnyObjectByType<Terrain>();
        if (existingTerrain != null)
        {
            Selection.activeGameObject = existingTerrain.gameObject;
            SceneView.lastActiveSceneView?.FrameSelected();
            return;
        }

        const string terrainFolder = "Assets/Terrain";
        if (!AssetDatabase.IsValidFolder(terrainFolder))
            AssetDatabase.CreateFolder("Assets", "Terrain");

        TerrainData terrainData = new TerrainData
        {
            heightmapResolution = 513,
            size = new Vector3(512f, 120f, 512f)
        };
        string assetPath = AssetDatabase.GenerateUniqueAssetPath(terrainFolder + "/BlankAlpineTerrain.asset");
        AssetDatabase.CreateAsset(terrainData, assetPath);

        GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "Blank Alpine Terrain";
        terrainObject.transform.position = new Vector3(-256f, 0f, -256f);
        terrainObject.GetComponent<Terrain>().drawInstanced = true;

        Undo.RegisterCreatedObjectUndo(terrainObject, "Create blank alpine terrain");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = terrainObject;
        SceneView.lastActiveSceneView?.FrameSelected();
    }
}

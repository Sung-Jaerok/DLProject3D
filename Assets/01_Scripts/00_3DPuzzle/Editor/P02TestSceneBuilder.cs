using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D.Editor
{
    public static class P02TestSceneBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/01_3DPuzzle/Tests/P02_Command.unity";

        const string UnbreakableWallPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BreakableRedWallPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab";
        const string RobotRedPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab";
        const string RobotGreenPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Green.prefab";
        const string RobotBluePath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Blue.prefab";

        [MenuItem("Tools/3D Puzzle/Create P02 Test Scene")]
        public static void CreateFromMenu()
        {
            CreateScene();
        }

        [MenuItem("Tools/3D Puzzle/Run P02 Checklist")]
        public static void RunChecklist()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                CreateScene();
            }

            EditorSceneManager.OpenScene(ScenePath);
            P02Checklist checklist = Object.FindAnyObjectByType<P02Checklist>();
            SerializedObject serializedChecklist = new SerializedObject(checklist);
            serializedChecklist.FindProperty("_runOnPlay").boolValue = true;
            serializedChecklist.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.EnterPlaymode();
        }

        public static void CreateScene()
        {
            string directory = System.IO.Path.GetDirectoryName(ScenePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var root = new GameObject("P02_Command");
            SceneManager.MoveGameObjectToScene(root, scene);
            Transform ground = CreateGroup(root.transform, "Ground", scene);
            Transform robots = CreateGroup(root.transform, "Robots", scene);
            Transform walls = CreateGroup(root.transform, "Walls", scene);

            for (int x = -3; x <= 3; x++)
            {
                for (int z = -1; z <= 2; z++)
                {
                    PlacePrefab(
                        UnbreakableWallPath,
                        ground,
                        $"Floor_{x + 3}_{z + 1}",
                        new Vector3(x * PuzzleTuning.CellSize, PuzzleTuning.FloorCenterHeight, z * PuzzleTuning.CellSize),
                        Quaternion.identity,
                        scene);
                }
            }

            RobotAgent red = PlaceRobot(RobotRedPath, robots, RobotColor.Red, new Vector3(-4f, PuzzleTuning.RobotFootHeight, 0f), scene);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, RobotColor.Green, new Vector3(0f, PuzzleTuning.RobotFootHeight, 0f), scene);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, RobotColor.Blue, new Vector3(4f, PuzzleTuning.RobotFootHeight, 0f), scene);
            GameObject blocker = PlacePrefab(
                UnbreakableWallPath,
                walls,
                "Blocker_GreenFront",
                new Vector3(0f, PuzzleTuning.BlockingWallCenterHeight, PuzzleTuning.CellSize),
                Quaternion.identity,
                scene);
            GameObject breakable = PlacePrefab(
                BreakableRedWallPath,
                walls,
                "Breakable_Red",
                new Vector3(-4f, PuzzleTuning.BlockingWallCenterHeight, 4f),
                Quaternion.identity,
                scene);
            breakable.AddComponent<BreakableWall>();

            PuzzleSession session = root.AddComponent<PuzzleSession>();
            SerializedObject serializedSession = new SerializedObject(session);
            SerializedProperty robotProperty = serializedSession.FindProperty("_robots");
            robotProperty.arraySize = 3;
            robotProperty.GetArrayElementAtIndex(0).objectReferenceValue = red;
            robotProperty.GetArrayElementAtIndex(1).objectReferenceValue = green;
            robotProperty.GetArrayElementAtIndex(2).objectReferenceValue = blue;
            serializedSession.ApplyModifiedPropertiesWithoutUndo();

            DevCommandConsole console = root.AddComponent<DevCommandConsole>();
            SerializedObject serializedConsole = new SerializedObject(console);
            serializedConsole.FindProperty("_session").objectReferenceValue = session;
            serializedConsole.ApplyModifiedPropertiesWithoutUndo();

            P02Checklist checklist = root.AddComponent<P02Checklist>();
            SerializedObject serializedChecklist = new SerializedObject(checklist);
            serializedChecklist.FindProperty("_session").objectReferenceValue = session;
            serializedChecklist.FindProperty("_runOnPlay").boolValue = false;
            serializedChecklist.ApplyModifiedPropertiesWithoutUndo();

            CreateCamera(scene);
            CreateLight(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            Debug.Log($"P02 테스트 씬 저장: {ScenePath}. 벽 {blocker.name}");
        }

        static Transform CreateGroup(Transform parent, string name, Scene scene)
        {
            var group = new GameObject(name);
            SceneManager.MoveGameObjectToScene(group, scene);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        static RobotAgent PlaceRobot(string prefabPath, Transform parent, RobotColor color, Vector3 position, Scene scene)
        {
            GameObject robotObject = PlacePrefab(prefabPath, parent, null, position, Quaternion.identity, scene);
            RobotAgent agent = robotObject.AddComponent<RobotAgent>();
            SerializedObject serializedAgent = new SerializedObject(agent);
            serializedAgent.FindProperty("_color").enumValueIndex = (int)color;
            serializedAgent.ApplyModifiedPropertiesWithoutUndo();
            return agent;
        }

        static GameObject PlacePrefab(
            string prefabPath,
            Transform parent,
            string instanceName,
            Vector3 position,
            Quaternion rotation,
            Scene scene)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(position, rotation);
            if (!string.IsNullOrEmpty(instanceName))
            {
                instance.name = instanceName;
            }

            return instance;
        }

        static void CreateCamera(Scene scene)
        {
            var cameraObject = new GameObject("Camera_Temporary");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
            camera.transform.position = new Vector3(0f, 16f, -12f);
            camera.transform.LookAt(new Vector3(0f, 1f, 1f));
            cameraObject.AddComponent<AudioListener>();
        }

        static void CreateLight(Scene scene)
        {
            var lightObject = new GameObject("Directional Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}

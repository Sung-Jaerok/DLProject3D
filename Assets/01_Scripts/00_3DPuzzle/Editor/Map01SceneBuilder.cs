using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D.Editor
{
    public static class Map01SceneBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/01_3DPuzzle/Map01.unity";

        const string FloorPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BreakableRedPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab";
        const string RobotRedPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab";
        const string GoalRedPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Red.prefab";

        [MenuItem("Tools/3D Puzzle/Create Map01 Scene")]
        public static void CreateFromMenu()
        {
            CreateScene();
        }

        public static void CreateScene()
        {
            string directory = System.IO.Path.GetDirectoryName(ScenePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootObject = new GameObject("Map01");
            Transform root = rootObject.transform;
            Transform ground = CreateGroup(root, "Ground");
            Transform walls = CreateGroup(root, "Walls");
            Transform robots = CreateGroup(root, "Robots");
            CreateGroup(root, "Buttons");
            Transform goals = CreateGroup(root, "Goals");
            CreateGroup(root, "Platforms");
            CreateGroup(root, "Hazards");

            PlaceFloor(ground, 'A', 6);
            PlaceFloor(ground, 'B', 6);
            PlaceFloor(ground, 'C', 6);
            PlaceFloor(ground, 'D', 6);
            PlaceFloor(ground, 'D', 5);
            PlaceFloor(ground, 'D', 4);
            PlaceFloor(ground, 'D', 3);
            PlaceFloor(ground, 'D', 2);
            PlaceFloor(ground, 'E', 2);
            PlaceFloor(ground, 'F', 2);
            PlaceFloor(ground, 'G', 2);
            PlaceFloor(ground, 'H', 2);

            GameObject wall = PlacePrefab(BreakableRedPath, walls, "Wall_D2", Cell('D', 2, PuzzleTuning.BlockingWallCenterHeight));
            BreakableWall breakable = wall.AddComponent<BreakableWall>();
            SerializedObject serializedWall = new SerializedObject(breakable);
            serializedWall.FindProperty("_color").enumValueIndex = (int)RobotColor.Red;
            serializedWall.ApplyModifiedPropertiesWithoutUndo();

            RobotAgent red = PlaceRobot(RobotRedPath, robots, Cell('A', 6, PuzzleTuning.RobotFootHeight));
            GoalPad goal = PlaceGoal(goals, "Goal_I2", Cell('I', 2, PuzzleTuning.FloorCenterHeight));

            PuzzleWorld world = rootObject.AddComponent<PuzzleWorld>();
            PuzzleSession session = rootObject.AddComponent<PuzzleSession>();
            SerializedObject serializedSession = new SerializedObject(session);
            SerializedProperty robotsProperty = serializedSession.FindProperty("_robots");
            robotsProperty.arraySize = 1;
            robotsProperty.GetArrayElementAtIndex(0).objectReferenceValue = red;
            serializedSession.ApplyModifiedPropertiesWithoutUndo();

            DevCommandConsole console = rootObject.AddComponent<DevCommandConsole>();
            SerializedObject serializedConsole = new SerializedObject(console);
            serializedConsole.FindProperty("_session").objectReferenceValue = session;
            serializedConsole.ApplyModifiedPropertiesWithoutUndo();

            GoalSet goalSet = rootObject.AddComponent<GoalSet>();
            SerializedObject serializedGoals = new SerializedObject(goalSet);
            SerializedProperty goalProperty = serializedGoals.FindProperty("_goals");
            goalProperty.arraySize = 1;
            goalProperty.GetArrayElementAtIndex(0).objectReferenceValue = goal;
            serializedGoals.ApplyModifiedPropertiesWithoutUndo();

            rootObject.AddComponent<NaturalLanguageInput>();
            MapFlow flow = rootObject.AddComponent<MapFlow>();
            SerializedObject serializedFlow = new SerializedObject(flow);
            serializedFlow.FindProperty("_session").objectReferenceValue = session;
            serializedFlow.FindProperty("_goals").objectReferenceValue = goalSet;
            serializedFlow.FindProperty("_mapId").stringValue = "Map01";
            serializedFlow.FindProperty("_nextSceneName").stringValue = string.Empty;
            serializedFlow.ApplyModifiedPropertiesWithoutUndo();

            CreateCamera(scene);
            CreateLight(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            Debug.Log($"Map01 저장: {ScenePath}. world={world.name}");
        }

        static void AddToBuildSettings()
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i].path == ScenePath)
                {
                    return;
                }
            }

            var scenes = new List<EditorBuildSettingsScene>(current)
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void PlaceFloor(Transform parent, char column, int row)
        {
            PlacePrefab(FloorPath, parent, $"Floor_{column}{row}", Cell(column, row, PuzzleTuning.FloorCenterHeight));
        }

        static GoalPad PlaceGoal(Transform parent, string name, Vector3 position)
        {
            GameObject goal = PlacePrefab(GoalRedPath, parent, name, position);
            ColorOccupancy occupancy = goal.AddComponent<ColorOccupancy>();
            SerializedObject serializedOccupancy = new SerializedObject(occupancy);
            serializedOccupancy.FindProperty("_accepted").enumValueIndex = (int)AcceptedColor.Red;
            serializedOccupancy.FindProperty("_skin").floatValue = PuzzleTuning.OccupancySkin;
            serializedOccupancy.ApplyModifiedPropertiesWithoutUndo();
            AddOccupancyVolume(goal);
            GoalPad pad = goal.AddComponent<GoalPad>();
            SerializedObject serializedPad = new SerializedObject(pad);
            serializedPad.FindProperty("_occupancy").objectReferenceValue = occupancy;
            serializedPad.ApplyModifiedPropertiesWithoutUndo();
            return pad;
        }

        static void AddOccupancyVolume(GameObject block)
        {
            Renderer[] renderers = block.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            var volumeObject = new GameObject("Occupancy");
            Transform volume = volumeObject.transform;
            volume.SetParent(block.transform, false);
            volume.localRotation = Quaternion.identity;
            Vector3 lossy = block.transform.lossyScale;
            volume.localScale = new Vector3(
                1f / Mathf.Max(0.001f, lossy.x),
                1f / Mathf.Max(0.001f, lossy.y),
                1f / Mathf.Max(0.001f, lossy.z));
            volume.position = new Vector3(bounds.center.x, bounds.max.y + 0.55f, bounds.center.z);
            BoxCollider box = volumeObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(Mathf.Max(1.4f, bounds.size.x * 0.65f), 1.2f, Mathf.Max(1.4f, bounds.size.z * 0.65f));
        }

        static Vector3 Cell(char column, int row, float height)
        {
            return new Vector3((column - 'A') * PuzzleTuning.CellSize, height, (row - 1) * PuzzleTuning.CellSize);
        }

        static RobotAgent PlaceRobot(string prefabPath, Transform parent, Vector3 position)
        {
            GameObject robotObject = PlacePrefab(prefabPath, parent, "Robot_Red", position);
            RobotAgent agent = robotObject.AddComponent<RobotAgent>();
            SerializedObject serializedAgent = new SerializedObject(agent);
            serializedAgent.FindProperty("_color").enumValueIndex = (int)RobotColor.Red;
            serializedAgent.ApplyModifiedPropertiesWithoutUndo();
            return agent;
        }

        static Transform CreateGroup(Transform parent, string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        static GameObject PlacePrefab(string prefabPath, Transform parent, string instanceName, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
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
            camera.transform.position = new Vector3(8f, 18f, -2f);
            camera.transform.LookAt(new Vector3(8f, 0f, 6f));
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

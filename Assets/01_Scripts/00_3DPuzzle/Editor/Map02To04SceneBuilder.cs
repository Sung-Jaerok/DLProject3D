using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class Map02To04SceneBuilder
    {
        const string FloorPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BreakableRedPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab";
        const string RobotRedPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab";
        const string RobotBluePath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Blue.prefab";
        const string ButtonRedPath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Red.prefab";
        const string ButtonBluePath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Blue.prefab";
        const string GoalRedPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Red.prefab";
        const string GoalBluePath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Blue.prefab";
        const string GoalWhitePath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_White.prefab";
        const float BridgeDrop = 6f;

        [MenuItem("Tools/3D Puzzle/Create Map02-04 Scenes")]
        public static void CreateFromMenu()
        {
            CreateAll();
        }

        public static void CreateAll()
        {
            CreateMap02();
            CreateMap03();
            CreateMap04();
            SetNextScene(Map01SceneBuilder.ScenePath, "Map02");
            Debug.Log("Map02, Map03, Map04를 저장하고 Map01 다음 씬을 Map02로 연결했다.");
        }

        static void CreateMap02()
        {
            Transform root = NewMap("Map02", out Transform ground, out _, out Transform robots, out _, out Transform goals, out _, out _);
            char[] row4 = { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I' };
            for (int i = 0; i < row4.Length; i++)
            {
                PlaceFloor(ground, row4[i], 4);
            }

            PlaceFloor(ground, 'I', 3);
            PlaceFloor(ground, 'E', 5);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, Cell('A', 4, PuzzleTuning.RobotFootHeight));
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, Cell('I', 4, PuzzleTuning.RobotFootHeight));
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, "Goal_I2", Cell('I', 2, PuzzleTuning.FloorCenterHeight), AcceptedColor.Red);
            GoalPad whiteGoal = PlaceGoal(GoalWhitePath, goals, "Goal_E6", Cell('E', 6, PuzzleTuning.FloorCenterHeight), AcceptedColor.White);
            Finish(root, "Map02", "Map03", new[] { red, blue }, new[] { redGoal, whiteGoal }, new Vector3(8f, 18f, 0f), new Vector3(8f, 0f, 8f));
        }

        static void CreateMap03()
        {
            Transform root = NewMap("Map03", out Transform ground, out _, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out _);
            PlaceFloor(ground, 'A', 2);
            PlaceFloor(ground, 'B', 2);
            PlaceFloor(ground, 'C', 2);
            PlaceFloor(ground, 'D', 3);
            PlaceFloor(ground, 'D', 4);
            PlaceFloor(ground, 'D', 5);
            PlaceFloor(ground, 'A', 6);
            PlaceFloor(ground, 'B', 6);
            PlaceFloor(ground, 'C', 6);
            PlaceFloor(ground, 'D', 6);
            PlaceFloor(ground, 'E', 6);
            PlaceFloor(ground, 'G', 6);
            MotionPlatform bridge = PlaceBridge(platforms, "Bridge_F6", 'F', 6);
            GameObject buttonP = PlaceButton(ButtonRedPath, buttons, "Button_P", 'D', 2, AcceptedColor.Red, bridge);
            GameObject buttonQ = PlaceButton(ButtonBluePath, buttons, "Button_Q", 'H', 5, AcceptedColor.Blue, bridge);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, Cell('A', 2, PuzzleTuning.RobotFootHeight));
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, Cell('A', 6, PuzzleTuning.RobotFootHeight));
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, "Goal_H6", Cell('H', 6, PuzzleTuning.FloorCenterHeight), AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, "Goal_I6", Cell('I', 6, PuzzleTuning.FloorCenterHeight), AcceptedColor.Blue);
            Finish(root, "Map03", "Map04", new[] { red, blue }, new[] { redGoal, blueGoal }, new Vector3(8f, 18f, -2f), new Vector3(8f, 0f, 8f));
            buttonP.name = "Button_P";
            buttonQ.name = "Button_Q";
        }

        static void CreateMap04()
        {
            Transform root = NewMap("Map04", out Transform ground, out Transform walls, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out _);
            PlaceFloor(ground, 'A', 2);
            PlaceFloor(ground, 'B', 2);
            PlaceFloor(ground, 'C', 2);
            PlaceFloor(ground, 'D', 2);
            PlaceFloor(ground, 'E', 2);
            PlaceFloor(ground, 'G', 2);
            PlaceFloor(ground, 'H', 2);
            PlaceFloor(ground, 'C', 3);
            PlaceFloor(ground, 'C', 4);
            PlaceFloor(ground, 'C', 5);
            PlaceFloor(ground, 'A', 6);
            PlaceFloor(ground, 'B', 6);
            PlaceFloor(ground, 'D', 6);
            PlaceFloor(ground, 'E', 6);
            PlaceFloor(ground, 'G', 6);
            GameObject wall = PlacePrefab(BreakableRedPath, walls, "Wall_C2", Cell('C', 2, PuzzleTuning.BlockingWallCenterHeight));
            BreakableWall breakable = wall.AddComponent<BreakableWall>();
            SerializedObject serializedWall = new SerializedObject(breakable);
            serializedWall.FindProperty("_color").enumValueIndex = (int)RobotColor.Red;
            serializedWall.ApplyModifiedPropertiesWithoutUndo();
            MotionPlatform bridgeRow2 = PlaceBridge(platforms, "Bridge_F2", 'F', 2);
            MotionPlatform bridgeRow6 = PlaceBridge(platforms, "Bridge_F6", 'F', 6);
            PlaceButton(ButtonRedPath, buttons, "Button_P", 'C', 6, AcceptedColor.Red, bridgeRow2, bridgeRow6);
            PlaceButton(ButtonBluePath, buttons, "Button_Q", 'H', 6, AcceptedColor.Blue, bridgeRow2, bridgeRow6);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, Cell('A', 2, PuzzleTuning.RobotFootHeight));
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, Cell('A', 6, PuzzleTuning.RobotFootHeight));
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, "Goal_I2", Cell('I', 2, PuzzleTuning.FloorCenterHeight), AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, "Goal_I6", Cell('I', 6, PuzzleTuning.FloorCenterHeight), AcceptedColor.Blue);
            Finish(root, "Map04", string.Empty, new[] { red, blue }, new[] { redGoal, blueGoal }, new Vector3(8f, 18f, -2f), new Vector3(8f, 0f, 8f));
        }

        static Transform NewMap(
            string mapId,
            out Transform ground,
            out Transform walls,
            out Transform robots,
            out Transform buttons,
            out Transform goals,
            out Transform platforms,
            out Transform hazards)
        {
            string path = $"Assets/00_Scenes/01_3DPuzzle/{mapId}.unity";
            string directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootObject = new GameObject(mapId);
            Transform root = rootObject.transform;
            ground = CreateGroup(root, "Ground");
            walls = CreateGroup(root, "Walls");
            robots = CreateGroup(root, "Robots");
            buttons = CreateGroup(root, "Buttons");
            goals = CreateGroup(root, "Goals");
            platforms = CreateGroup(root, "Platforms");
            hazards = CreateGroup(root, "Hazards");
            return root;
        }

        static void Finish(Transform root, string mapId, string nextScene, RobotAgent[] robots, GoalPad[] goalPads, Vector3 cameraPosition, Vector3 lookAt)
        {
            root.gameObject.AddComponent<PuzzleWorld>();
            PuzzleSession session = root.gameObject.AddComponent<PuzzleSession>();
            SerializedObject serializedSession = new SerializedObject(session);
            SerializedProperty robotProperty = serializedSession.FindProperty("_robots");
            robotProperty.arraySize = robots.Length;
            for (int i = 0; i < robots.Length; i++)
            {
                robotProperty.GetArrayElementAtIndex(i).objectReferenceValue = robots[i];
            }

            serializedSession.ApplyModifiedPropertiesWithoutUndo();
            NaturalLanguageInput language = root.gameObject.AddComponent<NaturalLanguageInput>();
            DevCommandConsole console = root.gameObject.AddComponent<DevCommandConsole>();
            SerializedObject serializedConsole = new SerializedObject(console);
            serializedConsole.FindProperty("_session").objectReferenceValue = session;
            serializedConsole.FindProperty("_language").objectReferenceValue = language;
            serializedConsole.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject serializedLanguage = new SerializedObject(language);
            serializedLanguage.FindProperty("_session").objectReferenceValue = session;
            serializedLanguage.ApplyModifiedPropertiesWithoutUndo();
            GoalSet goalSet = root.gameObject.AddComponent<GoalSet>();
            SerializedObject serializedGoals = new SerializedObject(goalSet);
            SerializedProperty goalsProperty = serializedGoals.FindProperty("_goals");
            goalsProperty.arraySize = goalPads.Length;
            for (int i = 0; i < goalPads.Length; i++)
            {
                goalsProperty.GetArrayElementAtIndex(i).objectReferenceValue = goalPads[i];
            }

            serializedGoals.ApplyModifiedPropertiesWithoutUndo();
            MapFlow flow = root.gameObject.AddComponent<MapFlow>();
            SerializedObject serializedFlow = new SerializedObject(flow);
            serializedFlow.FindProperty("_session").objectReferenceValue = session;
            serializedFlow.FindProperty("_goals").objectReferenceValue = goalSet;
            serializedFlow.FindProperty("_mapId").stringValue = mapId;
            serializedFlow.FindProperty("_nextSceneName").stringValue = nextScene ?? string.Empty;
            serializedFlow.ApplyModifiedPropertiesWithoutUndo();
            CreateCamera(cameraPosition, lookAt);
            CreateLight();
            string path = $"Assets/00_Scenes/01_3DPuzzle/{mapId}.unity";
            EditorSceneManager.SaveScene(root.gameObject.scene, path);
            AddToBuildSettings(path);
        }

        static void SetNextScene(string scenePath, string nextScene)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            MapFlow flow = Object.FindAnyObjectByType<MapFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            serialized.FindProperty("_nextSceneName").stringValue = nextScene;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        static void AddToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i].path == scenePath)
                {
                    return;
                }
            }

            var scenes = new List<EditorBuildSettingsScene>(current)
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static MotionPlatform PlaceBridge(Transform parent, string name, char column, int row)
        {
            GameObject bridge = PlacePrefab(
                FloorPath,
                parent,
                name,
                Cell(column, row, PuzzleTuning.FloorCenterHeight - BridgeDrop));
            MotionPlatform motion = bridge.AddComponent<MotionPlatform>();
            SerializedObject serialized = new SerializedObject(motion);
            serialized.FindProperty("_heldOffset").vector3Value = new Vector3(0f, BridgeDrop, 0f);
            serialized.FindProperty("_duration").floatValue = PuzzleTuning.PlatformMoveSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return motion;
        }

        static GameObject PlaceButton(
            string path,
            Transform parent,
            string name,
            char column,
            int row,
            AcceptedColor color,
            params MotionPlatform[] bridges)
        {
            GameObject button = PlacePrefab(path, parent, name, Cell(column, row, PuzzleTuning.FloorCenterHeight));
            ColorOccupancy occupancy = button.AddComponent<ColorOccupancy>();
            SerializedObject serializedOccupancy = new SerializedObject(occupancy);
            serializedOccupancy.FindProperty("_accepted").enumValueIndex = (int)color;
            serializedOccupancy.FindProperty("_skin").floatValue = PuzzleTuning.OccupancySkin;
            serializedOccupancy.ApplyModifiedPropertiesWithoutUndo();
            AddOccupancyVolume(button);
            PuzzleButton puzzleButton = button.AddComponent<PuzzleButton>();
            SerializedObject serializedButton = new SerializedObject(puzzleButton);
            serializedButton.FindProperty("_occupancy").objectReferenceValue = occupancy;
            SerializedProperty held = serializedButton.FindProperty("_heldEffects");
            held.arraySize = bridges.Length;
            for (int i = 0; i < bridges.Length; i++)
            {
                held.GetArrayElementAtIndex(i).objectReferenceValue = bridges[i];
            }

            serializedButton.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        static GoalPad PlaceGoal(string path, Transform parent, string name, Vector3 position, AcceptedColor color)
        {
            GameObject goal = PlacePrefab(path, parent, name, position);
            ColorOccupancy occupancy = goal.AddComponent<ColorOccupancy>();
            SerializedObject serializedOccupancy = new SerializedObject(occupancy);
            serializedOccupancy.FindProperty("_accepted").enumValueIndex = (int)color;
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
            box.size = new Vector3(1.2f, 1.2f, 1.2f);
        }

        static void PlaceFloor(Transform parent, char column, int row)
        {
            PlacePrefab(FloorPath, parent, $"Floor_{column}{row}", Cell(column, row, PuzzleTuning.FloorCenterHeight));
        }

        static RobotAgent PlaceRobot(string path, Transform parent, string name, RobotColor color, Vector3 position)
        {
            GameObject robotObject = PlacePrefab(path, parent, name, position);
            RobotAgent agent = robotObject.AddComponent<RobotAgent>();
            SerializedObject serialized = new SerializedObject(agent);
            serialized.FindProperty("_color").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return agent;
        }

        static Vector3 Cell(char column, int row, float height)
        {
            return new Vector3((column - 'A') * PuzzleTuning.CellSize, height, (row - 1) * PuzzleTuning.CellSize);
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

        static void CreateCamera(Vector3 position, Vector3 lookAt)
        {
            var cameraObject = new GameObject("Camera_Temporary");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            cameraObject.AddComponent<AudioListener>();
        }

        static void CreateLight()
        {
            var lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}

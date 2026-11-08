using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class Map05To07SceneBuilder
    {
        const string FloorPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BreakableRedPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab";
        const string BreakableBluePath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Blue.prefab";
        const string RobotRedPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab";
        const string RobotGreenPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Green.prefab";
        const string RobotBluePath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Blue.prefab";
        const string ButtonRedPath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Red.prefab";
        const string ButtonGreenPath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Green.prefab";
        const string ButtonBluePath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Blue.prefab";
        const string GoalRedPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Red.prefab";
        const string GoalGreenPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Green.prefab";
        const string GoalBluePath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Blue.prefab";
        const float BridgeDrop = 6f;

        [MenuItem("Tools/3D Puzzle/Create Map05-07 Scenes")]
        public static void CreateFromMenu()
        {
            CreateAll();
        }

        public static void CreateAll()
        {
            CreateMap05();
            CreateMap06();
            CreateMap07();
            SetNext("Assets/00_Scenes/01_3DPuzzle/Map04.unity", "Map05");
            Debug.Log("Map05, Map06, Map07을 저장하고 Map04 다음 씬을 Map05로 연결했다.");
        }

        static void CreateMap05()
        {
            Transform root = NewMap("Map05", out Transform ground, out Transform walls, out Transform robots, out Transform buttons, out Transform goals, out _, out _);
            PlaceFloors(ground, "A2 B2 C2 E2 F2 H2 A4 B4 C4 F4 G4 E5 A6 B6 D6 E6 F6 G6 H6");
            PlaceBreakable(walls, ground, BreakableRedPath, "Wall_D4", 'D', 4, RobotColor.Red);
            PlaceBreakable(walls, ground, BreakableBluePath, "Wall_H4", 'H', 4, RobotColor.Blue);
            PlaceBreakable(walls, ground, BreakableRedPath, "Wall_C6", 'C', 6, RobotColor.Red);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, 'A', 2);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, 'A', 4);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, "Robot_Green", RobotColor.Green, 'A', 6);
            GameObject buttonP = PlaceButton(ButtonRedPath, buttons, "Button_P", 'D', 2, AcceptedColor.Red);
            GameObject buttonQ = PlaceButton(ButtonBluePath, buttons, "Button_Q", 'E', 4, AcceptedColor.Blue);
            GameObject buttonS = PlaceButton(ButtonGreenPath, buttons, "Button_S", 'G', 2, AcceptedColor.Green);
            AddSwap(buttonP, red, green);
            AddSwap(buttonQ, blue, red);
            AddSwap(buttonS, green, blue);
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, ground, "Goal_I4", 'I', 4, AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, ground, "Goal_I2", 'I', 2, AcceptedColor.Blue);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, ground, "Goal_I6", 'I', 6, AcceptedColor.Green);
            Finish(root, "Map05", "Map06", new[] { red, green, blue }, new[] { redGoal, blueGoal, greenGoal });
        }

        static void CreateMap06()
        {
            Transform root = NewMap("Map06", out Transform ground, out _, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out _);
            PlaceFloors(ground, "F1 F2 F3 F4 F5 F7 B4 C4 I4 J4 K4");
            MotionPlatform bridgeY = PlaceBridge(platforms, "Bridge_Y_G4", 'G', 4);
            MotionPlatform bridgeX = PlaceBridge(platforms, "Bridge_X_H4", 'H', 4);
            PlaceButton(ButtonRedPath, buttons, "Button_P", 'D', 4, AcceptedColor.Red, bridgeX);
            PlaceButton(ButtonBluePath, buttons, "Button_Q", 'F', 6, AcceptedColor.Blue, bridgeY);
            PlaceButton(ButtonGreenPath, buttons, "Button_S", 'E', 4, AcceptedColor.Green, bridgeX);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, 'F', 1);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, 'A', 4);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, "Robot_Green", RobotColor.Green, 'L', 4);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, ground, "Goal_A4", 'A', 4, AcceptedColor.Green);
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, ground, "Goal_L4", 'L', 4, AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, ground, "Goal_F8", 'F', 8, AcceptedColor.Blue);
            Finish(root, "Map06", "Map07", new[] { red, green, blue }, new[] { redGoal, greenGoal, blueGoal });
        }

        static void CreateMap07()
        {
            Transform root = NewMap("Map07", out Transform ground, out Transform walls, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out Transform hazards);
            PlaceFloors(ground, "A2 B2 C2 E2 G2 H2 L2 A7 B7 C7 E7 F7 H7 I7 J7 K7 A8");
            PlaceBreakable(walls, ground, BreakableBluePath, "Wall_B3", 'B', 3, RobotColor.Blue);
            MotionPlatform bridgeX = PlaceBridge(platforms, "Bridge_X_K2", 'K', 2);
            MotionPlatform bridgeY = PlaceBridge(platforms, "Bridge_Y_G7", 'G', 7);
            GameObject buttonP = PlaceButton(ButtonRedPath, buttons, "Button_P", 'D', 2, AcceptedColor.Red);
            Transform spawnPoint = CreateMarker(hazards, "Spawn_J2", Cell('J', 2, PuzzleTuning.BlockingWallCenterHeight));
            PlaceFloor(ground, 'J', 2);
            GameObject buttonQ = PlaceButton(ButtonGreenPath, buttons, "Button_Q", 'D', 7, AcceptedColor.Green, bridgeX);
            AddSpawn(buttonQ, spawnPoint);
            PlaceButton(ButtonRedPath, buttons, "Button_S", 'I', 2, AcceptedColor.Red, bridgeY);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, 'A', 2);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, 'L', 2);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, "Robot_Green", RobotColor.Green, 'A', 8);
            AddSwap(buttonP, red, blue);
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, ground, "Goal_H1", 'H', 1, AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, ground, "Goal_B4", 'B', 4, AcceptedColor.Blue);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, ground, "Goal_L7", 'L', 7, AcceptedColor.Green);
            Finish(root, "Map07", string.Empty, new[] { red, green, blue }, new[] { redGoal, greenGoal, blueGoal });
        }

        static void AddSwap(GameObject button, RobotAgent first, RobotAgent second)
        {
            SwapEffect swap = button.AddComponent<SwapEffect>();
            SerializedObject serialized = new SerializedObject(swap);
            serialized.FindProperty("_first").objectReferenceValue = first;
            serialized.FindProperty("_second").objectReferenceValue = second;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject serializedButton = new SerializedObject(button.GetComponent<PuzzleButton>());
            SerializedProperty entry = serializedButton.FindProperty("_entryEffects");
            int index = entry.arraySize;
            entry.arraySize = index + 1;
            entry.GetArrayElementAtIndex(index).objectReferenceValue = swap;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddSpawn(GameObject button, Transform point)
        {
            SpawnWallEffect spawn = button.AddComponent<SpawnWallEffect>();
            SerializedObject serialized = new SerializedObject(spawn);
            serialized.FindProperty("_wallPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BreakableRedPath);
            SerializedProperty points = serialized.FindProperty("_points");
            points.arraySize = 1;
            points.GetArrayElementAtIndex(0).objectReferenceValue = point;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject serializedButton = new SerializedObject(button.GetComponent<PuzzleButton>());
            SerializedProperty entry = serializedButton.FindProperty("_entryEffects");
            int index = entry.arraySize;
            entry.arraySize = index + 1;
            entry.GetArrayElementAtIndex(index).objectReferenceValue = spawn;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceFloors(Transform parent, string cells)
        {
            string[] tokens = cells.Split(' ');
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].Length < 2)
                {
                    continue;
                }

                PlaceFloor(parent, tokens[i][0], int.Parse(tokens[i].Substring(1)));
            }
        }

        static void PlaceBreakable(Transform walls, Transform ground, string path, string name, char column, int row, RobotColor color)
        {
            PlaceFloor(ground, column, row);
            GameObject wall = PlacePrefab(path, walls, name, Cell(column, row, PuzzleTuning.BlockingWallCenterHeight));
            BreakableWall breakable = wall.AddComponent<BreakableWall>();
            SerializedObject serialized = new SerializedObject(breakable);
            serialized.FindProperty("_color").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            string directory = "Assets/00_Scenes/01_3DPuzzle";
            System.IO.Directory.CreateDirectory(directory);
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

        static void Finish(Transform root, string mapId, string nextScene, RobotAgent[] robots, GoalPad[] goalPads)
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
            var cameraObject = new GameObject("Camera_Temporary");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
            camera.transform.position = new Vector3(10f, 22f, -4f);
            camera.transform.LookAt(new Vector3(10f, 0f, 8f));
            cameraObject.AddComponent<AudioListener>();
            var lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            string path = $"Assets/00_Scenes/01_3DPuzzle/{mapId}.unity";
            EditorSceneManager.SaveScene(root.gameObject.scene, path);
            AddBuild(path);
        }

        static void SetNext(string scenePath, string nextScene)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            MapFlow flow = Object.FindAnyObjectByType<MapFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            serialized.FindProperty("_nextSceneName").stringValue = nextScene;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        static void AddBuild(string scenePath)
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
            GameObject bridge = PlacePrefab(FloorPath, parent, name, Cell(column, row, PuzzleTuning.FloorCenterHeight - BridgeDrop));
            MotionPlatform motion = bridge.AddComponent<MotionPlatform>();
            SerializedObject serialized = new SerializedObject(motion);
            serialized.FindProperty("_heldOffset").vector3Value = new Vector3(0f, BridgeDrop, 0f);
            serialized.FindProperty("_duration").floatValue = PuzzleTuning.PlatformMoveSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return motion;
        }

        static GameObject PlaceButton(string path, Transform parent, string name, char column, int row, AcceptedColor color, params MotionPlatform[] bridges)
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

        static GoalPad PlaceGoal(string path, Transform parent, Transform ground, string name, char column, int row, AcceptedColor color)
        {
            PlaceFloor(ground, column, row);
            GameObject goal = PlacePrefab(path, parent, name, Cell(column, row, PuzzleTuning.FloorCenterHeight));
            Collider[] colliders = goal.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            ColorOccupancy occupancy = goal.AddComponent<ColorOccupancy>();
            SerializedObject serializedOccupancy = new SerializedObject(occupancy);
            serializedOccupancy.FindProperty("_accepted").enumValueIndex = (int)color;
            serializedOccupancy.FindProperty("_skin").floatValue = PuzzleTuning.OccupancySkin;
            serializedOccupancy.ApplyModifiedPropertiesWithoutUndo();
            AddOccupancyVolume(goal, 0.6f);
            GoalPad pad = goal.AddComponent<GoalPad>();
            SerializedObject serializedPad = new SerializedObject(pad);
            serializedPad.FindProperty("_occupancy").objectReferenceValue = occupancy;
            serializedPad.ApplyModifiedPropertiesWithoutUndo();
            return pad;
        }

        static void AddOccupancyVolume(GameObject block, float worldSize = 1.2f)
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
            box.size = new Vector3(worldSize, worldSize, worldSize);
        }

        static void PlaceFloor(Transform parent, char column, int row)
        {
            PlacePrefab(FloorPath, parent, $"Floor_{column}{row}", Cell(column, row, PuzzleTuning.FloorCenterHeight));
        }

        static RobotAgent PlaceRobot(string path, Transform parent, string name, RobotColor color, char column, int row)
        {
            GameObject robotObject = PlacePrefab(path, parent, name, Cell(column, row, PuzzleTuning.RobotFootHeight));
            RobotAgent agent = robotObject.AddComponent<RobotAgent>();
            SerializedObject serialized = new SerializedObject(agent);
            serialized.FindProperty("_color").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return agent;
        }

        static Transform CreateMarker(Transform parent, string name, Vector3 position)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            return marker.transform;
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
            instance.name = instanceName;
            return instance;
        }
    }
}

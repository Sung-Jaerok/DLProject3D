using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class Map08To09SceneBuilder
    {
        const string FloorPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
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
        const float MissileTestSpeed = 1f;

        [MenuItem("Tools/3D Puzzle/Create Map08-09 Scenes")]
        public static void CreateFromMenu()
        {
            CreateAll();
        }

        public static void CreateAll()
        {
            CreateMap08();
            CreateMap09();
            SetNext("Assets/00_Scenes/01_3DPuzzle/Map07.unity", "Map08");
            Debug.Log("Map08, Map09를 저장하고 Map07 다음 씬을 Map08로 연결했다. 미사일 시험 속도는 " + MissileTestSpeed + "다.");
        }

        static void CreateMap08()
        {
            Transform root = NewMap("Map08", out Transform ground, out _, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out Transform hazards);
            PlaceFloors(ground, "C1 C2 C3 C4 C5 C6 C8 B2 D2 E2 F2 G2 I2 J2 K2 J3 J6 J7 K4 I5 D7 E7 F7 G7 H7 K7 L7");
            MotionPlatform bridgeY = PlaceBridge(platforms, "Bridge_Y_H2", 'H', 2);
            MotionPlatform bridgeX = PlaceBridge(platforms, "Bridge_X_I7", 'I', 7);
            PlaceButton(ButtonRedPath, buttons, "Button_P", 'C', 7, AcceptedColor.Red, bridgeX);
            PlaceButton(ButtonGreenPath, buttons, "Button_S", 'J', 5, AcceptedColor.Green, bridgeY);
            GameObject buttonQ = PlaceButton(ButtonBluePath, buttons, "Button_Q", 'J', 4, AcceptedColor.Blue);
            AddMissile(buttonQ, hazards, "Missile_C", 'C', MissileTestSpeed);
            AddMissile(buttonQ, hazards, "Missile_J", 'J', MissileTestSpeed);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, 'C', 1);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, "Robot_Green", RobotColor.Green, 'C', 8);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, 'L', 7);
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, ground, "Goal_L2", 'L', 2, AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, ground, "Goal_A2", 'A', 2, AcceptedColor.Blue);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, ground, "Goal_J8", 'J', 8, AcceptedColor.Green);
            Finish(root, "Map08", "Map09", new[] { red, green, blue }, new[] { redGoal, greenGoal, blueGoal }, false);
        }

        static void CreateMap09()
        {
            Transform root = NewMap("Map09", out Transform ground, out _, out Transform robots, out Transform buttons, out Transform goals, out Transform platforms, out Transform hazards);
            PlaceFloors(ground, "G1 H1 G8 C7 J7");
            MotionPlatform bridgeF2 = PlaceBridge(platforms, "Bridge_X_F2", 'F', 2);
            MotionPlatform bridgeH4 = PlaceBridge(platforms, "Bridge_X_H4", 'H', 4);
            MotionPlatform bridgeF6 = PlaceBridge(platforms, "Bridge_X_F6", 'F', 6);
            MotionPlatform bridgeG3 = PlaceBridge(platforms, "Bridge_Y_G3", 'G', 3);
            MotionPlatform bridgeG5 = PlaceBridge(platforms, "Bridge_Y_G5", 'G', 5);
            MotionPlatform bridgeG7 = PlaceBridge(platforms, "Bridge_Y_G7", 'G', 7);
            RobotAgent red = PlaceRobot(RobotRedPath, robots, "Robot_Red", RobotColor.Red, 'G', 8);
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, "Robot_Green", RobotColor.Green, 'C', 7);
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, "Robot_Blue", RobotColor.Blue, 'J', 7);
            GameObject buttonG6 = PlaceButton(ButtonRedPath, buttons, "Button_P_G6", 'G', 6, AcceptedColor.Red);
            GameObject buttonG4 = PlaceButton(ButtonRedPath, buttons, "Button_P_G4", 'G', 4, AcceptedColor.Red);
            GameObject buttonG2 = PlaceButton(ButtonRedPath, buttons, "Button_P_G2", 'G', 2, AcceptedColor.Red);
            GameObject buttonI1 = PlaceButton(ButtonRedPath, buttons, "Button_P_I1", 'I', 1, AcceptedColor.Red);
            AddSwap(buttonG6, blue, green);
            AddSwap(buttonG4, blue, green);
            AddSwap(buttonG2, blue, green);
            AddSwap(buttonI1, blue, green);
            PlaceButton(ButtonBluePath, buttons, "Button_Q", 'C', 6, AcceptedColor.Blue, bridgeF2, bridgeH4, bridgeF6);
            GameObject buttonS = PlaceButton(ButtonGreenPath, buttons, "Button_S", 'D', 7, AcceptedColor.Green, bridgeG3, bridgeG5, bridgeG7);
            AddMissile(buttonS, hazards, "Missile_G", 'G', MissileTestSpeed);
            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, ground, "Goal_J1", 'J', 1, AcceptedColor.Red);
            GoalPad blueGoal = PlaceGoal(GoalBluePath, goals, ground, "Goal_B7", 'B', 7, AcceptedColor.Blue);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, ground, "Goal_K7", 'K', 7, AcceptedColor.Green);
            Finish(root, "Map09", string.Empty, new[] { red, green, blue }, new[] { redGoal, greenGoal, blueGoal }, true);
        }

        static void AddMissile(GameObject button, Transform hazards, string name, char column, float speed)
        {
            Transform origin = CreateMarker(hazards, name, new Vector3((column - 'A') * PuzzleTuning.CellSize, 1f, -PuzzleTuning.CellSize));
            MissileEffect missile = origin.gameObject.AddComponent<MissileEffect>();
            SerializedObject serialized = new SerializedObject(missile);
            serialized.FindProperty("_origin").objectReferenceValue = origin;
            serialized.FindProperty("_direction").vector3Value = Vector3.forward;
            serialized.FindProperty("_speed").floatValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject serializedButton = new SerializedObject(button.GetComponent<PuzzleButton>());
            SerializedProperty entry = serializedButton.FindProperty("_entryEffects");
            int index = entry.arraySize;
            entry.arraySize = index + 1;
            entry.GetArrayElementAtIndex(index).objectReferenceValue = missile;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();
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

        static void Finish(Transform root, string mapId, string nextScene, RobotAgent[] robots, GoalPad[] goalPads, bool showResults)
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
            if (showResults)
            {
                CampaignResults results = root.gameObject.AddComponent<CampaignResults>();
                serializedFlow.FindProperty("_results").objectReferenceValue = results;
            }

            serializedFlow.ApplyModifiedPropertiesWithoutUndo();
            var cameraObject = new GameObject("Camera_Temporary");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
            camera.transform.position = new Vector3(12f, 26f, -6f);
            camera.transform.LookAt(new Vector3(12f, 0f, 8f));
            cameraObject.AddComponent<AudioListener>();
            var lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            string path = "Assets/00_Scenes/01_3DPuzzle/" + mapId + ".unity";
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
            AddOccupancyVolume(button, 1.2f);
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

        static void AddOccupancyVolume(GameObject block, float worldSize)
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
            PlacePrefab(FloorPath, parent, "Floor_" + column + row, Cell(column, row, PuzzleTuning.FloorCenterHeight));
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

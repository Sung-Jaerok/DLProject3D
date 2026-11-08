using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D.Editor
{
    public static class P03GizmoSceneBuilder
    {
        public const string ScenePath = "Assets/00_Scenes/01_3DPuzzle/Tests/P03_Gizmos.unity";

        const string FloorPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BreakableRedPath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab";
        const string RobotRedPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab";
        const string RobotGreenPath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Green.prefab";
        const string RobotBluePath = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Blue.prefab";
        const string ButtonRedPath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Red.prefab";
        const string ButtonGreenPath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Green.prefab";
        const string ButtonBluePath = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Blue.prefab";
        const string GoalRedPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Red.prefab";
        const string GoalGreenPath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Green.prefab";
        const string GoalWhitePath = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_White.prefab";

        const float BridgeDrop = 6f;

        [MenuItem("Tools/3D Puzzle/Create P03 Gizmo Scene")]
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
            var rootObject = new GameObject("P03_Gizmos");
            Transform root = rootObject.transform;
            Transform ground = CreateGroup(root, "Ground");
            Transform walls = CreateGroup(root, "Walls");
            Transform robots = CreateGroup(root, "Robots");
            Transform buttons = CreateGroup(root, "Buttons");
            Transform goals = CreateGroup(root, "Goals");
            Transform platforms = CreateGroup(root, "Platforms");
            Transform hazards = CreateGroup(root, "Hazards");

            for (int x = -1; x <= 11; x++)
            {
                for (int z = -1; z <= 9; z++)
                {
                    PlacePrefab(
                        FloorPath,
                        ground,
                        $"Floor_{x + 1}_{z + 1}",
                        new Vector3(x * PuzzleTuning.CellSize, PuzzleTuning.FloorCenterHeight, z * PuzzleTuning.CellSize));
                }
            }

            RobotAgent red = PlaceRobot(RobotRedPath, robots, RobotColor.Red, new Vector3(0f, PuzzleTuning.RobotFootHeight, 0f));
            RobotAgent green = PlaceRobot(RobotGreenPath, robots, RobotColor.Green, new Vector3(4f, PuzzleTuning.RobotFootHeight, 0f));
            RobotAgent blue = PlaceRobot(RobotBluePath, robots, RobotColor.Blue, new Vector3(8f, PuzzleTuning.RobotFootHeight, 0f));

            Transform emptyPoint = CreateMarker(hazards, "SpawnPoint_Empty", new Vector3(0f, PuzzleTuning.BlockingWallCenterHeight, 10f));
            Transform existingPoint = CreateMarker(hazards, "SpawnPoint_Existing", new Vector3(2f, PuzzleTuning.BlockingWallCenterHeight, 10f));
            Transform crushPoint = CreateMarker(hazards, "CrushPoint", new Vector3(8f, PuzzleTuning.BlockingWallCenterHeight, 0f));
            Transform missileOrigin = CreateMarker(hazards, "MissileOrigin", new Vector3(0f, PuzzleTuning.BlockingWallCenterHeight, -10f));
            Transform missileVictim = CreateMarker(hazards, "MissileVictim", new Vector3(0f, PuzzleTuning.RobotFootHeight, 0f));
            GameObject existingWall = PlacePrefab(FloorPath, walls, "Wall_AlreadyThere", existingPoint.position);

            GameObject entry = PlaceButton(ButtonRedPath, buttons, "Button_Entry", new Vector3(0f, PuzzleTuning.FloorCenterHeight, 4f), AcceptedColor.Red);
            EntryTally entryTally = entry.AddComponent<EntryTally>();
            SpawnWallEffect entrySpawn = entry.AddComponent<SpawnWallEffect>();
            WireSpawn(entrySpawn, emptyPoint, existingPoint);
            WireButton(entry, entry.GetComponent<ColorOccupancy>(), new Object[] { entryTally, entrySpawn }, System.Array.Empty<Object>());
            AddExtraCollider(entry);

            MotionPlatform swapPlatform = PlacePlatform(
                platforms,
                "Platform_Swap",
                new Vector3(4f, PuzzleTuning.FloorCenterHeight, 12f),
                new Vector3(PuzzleTuning.CellSize * 2f, 0f, 0f));
            GameObject swap = PlaceButton(ButtonBluePath, buttons, "Button_Swap", new Vector3(0f, PuzzleTuning.FloorCenterHeight, 8f), AcceptedColor.White);
            EntryTally swapTally = swap.AddComponent<EntryTally>();
            SwapEffect swapEffect = swap.AddComponent<SwapEffect>();
            SerializedObject serializedSwap = new SerializedObject(swapEffect);
            serializedSwap.FindProperty("_first").objectReferenceValue = red;
            serializedSwap.FindProperty("_second").objectReferenceValue = green;
            serializedSwap.ApplyModifiedPropertiesWithoutUndo();
            WireButton(swap, swap.GetComponent<ColorOccupancy>(), new Object[] { swapTally, swapEffect }, new Object[] { swapPlatform });

            GameObject crush = PlaceButton(ButtonRedPath, buttons, "Button_Crush", new Vector3(0f, PuzzleTuning.FloorCenterHeight, -2f), AcceptedColor.Red);
            SpawnWallEffect crushSpawn = crush.AddComponent<SpawnWallEffect>();
            WireSpawn(crushSpawn, crushPoint);
            WireButton(crush, crush.GetComponent<ColorOccupancy>(), new Object[] { crushSpawn }, System.Array.Empty<Object>());

            MotionPlatform bridge = PlacePlatform(
                platforms,
                "Bridge_OR",
                new Vector3(15f, PuzzleTuning.FloorCenterHeight - BridgeDrop, 22f),
                new Vector3(0f, BridgeDrop, 0f));
            GameObject orRed = PlaceButton(ButtonRedPath, buttons, "Button_OR_Red", new Vector3(12f, PuzzleTuning.FloorCenterHeight, 4f), AcceptedColor.Red);
            GameObject orBlue = PlaceButton(ButtonBluePath, buttons, "Button_OR_Blue", new Vector3(16f, PuzzleTuning.FloorCenterHeight, 4f), AcceptedColor.Blue);
            WireButton(orRed, orRed.GetComponent<ColorOccupancy>(), System.Array.Empty<Object>(), new Object[] { bridge });
            WireButton(orBlue, orBlue.GetComponent<ColorOccupancy>(), System.Array.Empty<Object>(), new Object[] { bridge });

            GameObject missileButton = PlaceButton(ButtonGreenPath, buttons, "Button_Missile", new Vector3(4f, PuzzleTuning.FloorCenterHeight, -2f), AcceptedColor.Green);
            MissileEffect missile = missileButton.AddComponent<MissileEffect>();
            SerializedObject serializedMissile = new SerializedObject(missile);
            serializedMissile.FindProperty("_origin").objectReferenceValue = missileOrigin;
            serializedMissile.FindProperty("_direction").vector3Value = Vector3.forward;
            serializedMissile.FindProperty("_speed").floatValue = PuzzleTuning.MissileSpeed;
            serializedMissile.ApplyModifiedPropertiesWithoutUndo();
            WireButton(missileButton, missileButton.GetComponent<ColorOccupancy>(), new Object[] { missile }, System.Array.Empty<Object>());
            PlacePrefab(FloorPath, walls, "Wall_MissileBlock", new Vector3(0f, PuzzleTuning.BlockingWallCenterHeight, -4f));

            GoalPad redGoal = PlaceGoal(GoalRedPath, goals, "Goal_Red", new Vector3(0f, PuzzleTuning.FloorCenterHeight, 16f), AcceptedColor.Red);
            GoalPad greenGoal = PlaceGoal(GoalGreenPath, goals, "Goal_Green", new Vector3(4f, PuzzleTuning.FloorCenterHeight, 16f), AcceptedColor.Green);
            GoalPad whiteGoal = PlaceGoal(GoalWhitePath, goals, "Goal_White", new Vector3(8f, PuzzleTuning.FloorCenterHeight, 16f), AcceptedColor.White);

            PuzzleWorld world = rootObject.AddComponent<PuzzleWorld>();
            PuzzleSession session = rootObject.AddComponent<PuzzleSession>();
            SerializedObject serializedSession = new SerializedObject(session);
            SerializedProperty robotProperty = serializedSession.FindProperty("_robots");
            robotProperty.arraySize = 3;
            robotProperty.GetArrayElementAtIndex(0).objectReferenceValue = red;
            robotProperty.GetArrayElementAtIndex(1).objectReferenceValue = green;
            robotProperty.GetArrayElementAtIndex(2).objectReferenceValue = blue;
            serializedSession.ApplyModifiedPropertiesWithoutUndo();

            DevCommandConsole console = rootObject.AddComponent<DevCommandConsole>();
            SerializedObject serializedConsole = new SerializedObject(console);
            serializedConsole.FindProperty("_session").objectReferenceValue = session;
            serializedConsole.ApplyModifiedPropertiesWithoutUndo();

            GoalSet goalSet = rootObject.AddComponent<GoalSet>();
            SerializedObject serializedGoals = new SerializedObject(goalSet);
            SetObjects(serializedGoals.FindProperty("_goals"), new Object[] { redGoal, greenGoal, whiteGoal });
            serializedGoals.ApplyModifiedPropertiesWithoutUndo();

            P03Checklist checklist = rootObject.AddComponent<P03Checklist>();
            SerializedObject serializedChecklist = new SerializedObject(checklist);
            serializedChecklist.FindProperty("_session").objectReferenceValue = session;
            serializedChecklist.FindProperty("_entryTally").objectReferenceValue = entryTally;
            serializedChecklist.FindProperty("_entryOccupancy").objectReferenceValue = entry.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_swapTally").objectReferenceValue = swapTally;
            serializedChecklist.FindProperty("_swapOccupancy").objectReferenceValue = swap.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_swapPlatform").objectReferenceValue = swapPlatform;
            serializedChecklist.FindProperty("_bridge").objectReferenceValue = bridge;
            serializedChecklist.FindProperty("_orRedOccupancy").objectReferenceValue = orRed.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_orBlueOccupancy").objectReferenceValue = orBlue.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_crushOccupancy").objectReferenceValue = crush.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_crushPoint").objectReferenceValue = crushPoint;
            serializedChecklist.FindProperty("_missileOccupancy").objectReferenceValue = missileButton.GetComponent<ColorOccupancy>();
            serializedChecklist.FindProperty("_missileVictimPoint").objectReferenceValue = missileVictim;
            serializedChecklist.FindProperty("_existingWall").objectReferenceValue = existingWall.transform;
            serializedChecklist.FindProperty("_goals").objectReferenceValue = goalSet;
            serializedChecklist.FindProperty("_redGoal").objectReferenceValue = redGoal;
            serializedChecklist.FindProperty("_greenGoal").objectReferenceValue = greenGoal;
            serializedChecklist.FindProperty("_whiteGoal").objectReferenceValue = whiteGoal;
            serializedChecklist.FindProperty("_red").objectReferenceValue = red;
            serializedChecklist.FindProperty("_green").objectReferenceValue = green;
            serializedChecklist.FindProperty("_blue").objectReferenceValue = blue;
            serializedChecklist.FindProperty("_runOnPlay").boolValue = false;
            serializedChecklist.ApplyModifiedPropertiesWithoutUndo();

            CreateCamera(scene);
            CreateLight(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"P03 기믹 씬 저장: {ScenePath}. world={world.name}");
        }

        static GoalPad PlaceGoal(string path, Transform parent, string name, Vector3 position, AcceptedColor color)
        {
            GameObject goal = PlacePad(path, parent, name, position, color);
            GoalPad pad = goal.AddComponent<GoalPad>();
            SerializedObject serialized = new SerializedObject(pad);
            serialized.FindProperty("_occupancy").objectReferenceValue = goal.GetComponent<ColorOccupancy>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return pad;
        }

        static GameObject PlaceButton(string path, Transform parent, string name, Vector3 position, AcceptedColor color)
        {
            GameObject button = PlacePad(path, parent, name, position, color);
            button.AddComponent<PuzzleButton>();
            return button;
        }

        static GameObject PlacePad(string path, Transform parent, string name, Vector3 position, AcceptedColor color)
        {
            GameObject pad = PlacePrefab(path, parent, name, position);
            ColorOccupancy occupancy = pad.AddComponent<ColorOccupancy>();
            SerializedObject serialized = new SerializedObject(occupancy);
            serialized.FindProperty("_accepted").enumValueIndex = (int)color;
            serialized.FindProperty("_skin").floatValue = PuzzleTuning.OccupancySkin;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AddOccupancyVolume(pad);
            return pad;
        }

        static void WireButton(GameObject button, ColorOccupancy occupancy, Object[] entry, Object[] held)
        {
            SerializedObject serialized = new SerializedObject(button.GetComponent<PuzzleButton>());
            serialized.FindProperty("_occupancy").objectReferenceValue = occupancy;
            SetObjects(serialized.FindProperty("_entryEffects"), entry);
            SetObjects(serialized.FindProperty("_heldEffects"), held);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireSpawn(SpawnWallEffect effect, params Transform[] points)
        {
            SerializedObject serialized = new SerializedObject(effect);
            serialized.FindProperty("_wallPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BreakableRedPath);
            SetObjects(serialized.FindProperty("_points"), points);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static MotionPlatform PlacePlatform(Transform parent, string name, Vector3 position, Vector3 offset)
        {
            GameObject platform = PlacePrefab(FloorPath, parent, name, position);
            MotionPlatform motion = platform.AddComponent<MotionPlatform>();
            SerializedObject serialized = new SerializedObject(motion);
            serialized.FindProperty("_heldOffset").vector3Value = offset;
            serialized.FindProperty("_duration").floatValue = PuzzleTuning.PlatformMoveSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return motion;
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

        static void AddExtraCollider(GameObject block)
        {
            var extra = new GameObject("ExtraCollider");
            extra.transform.SetParent(block.transform, false);
            extra.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            BoxCollider box = extra.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.4f, 0.4f, 0.4f);
        }

        static Transform CreateMarker(Transform parent, string name, Vector3 position)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            return marker.transform;
        }

        static void SetObjects(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        static Transform CreateGroup(Transform parent, string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        static RobotAgent PlaceRobot(string prefabPath, Transform parent, RobotColor color, Vector3 position)
        {
            GameObject robotObject = PlacePrefab(prefabPath, parent, null, position);
            RobotAgent agent = robotObject.AddComponent<RobotAgent>();
            SerializedObject serializedAgent = new SerializedObject(agent);
            serializedAgent.FindProperty("_color").enumValueIndex = (int)color;
            serializedAgent.ApplyModifiedPropertiesWithoutUndo();
            return agent;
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
            camera.transform.position = new Vector3(10f, 24f, -8f);
            camera.transform.LookAt(new Vector3(8f, 0f, 8f));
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

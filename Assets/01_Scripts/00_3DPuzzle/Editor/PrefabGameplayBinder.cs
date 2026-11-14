using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class PrefabGameplayBinder
    {
        const string ButtonDefault = "Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Default.prefab";
        const string GoalDefault = "Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Default.prefab";
        const string RobotDefault = "Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Default.prefab";
        const string BreakableDefault = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Default.prefab";
        const string Unbreakable = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Unbreakable_Wall.prefab";
        const string BridgePath = "Assets/03_Prefab/00_3DPuzzle/00_Wall/Bridge.prefab";
        const float ButtonJudgmentSize = 2f;
        const float GoalJudgmentSize = 0.6f;

        [MenuItem("Tools/3D Puzzle/Bind Gameplay To Prefabs")]
        public static void BindFromMenu()
        {
            Bind();
        }

        [MenuItem("Tools/3D Puzzle/Restore Scene Links")]
        public static void RestoreFromMenu()
        {
            RestoreLinks();
        }

        public static void RestoreLinks()
        {
            AssetDatabase.Refresh();
            string[] lines = System.IO.File.ReadAllLines("Logs/scene_links.tsv");
            var byScene = new Dictionary<string, List<string[]>>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                string[] parts = lines[i].Split('\t');
                if (!byScene.TryGetValue(parts[0], out List<string[]> list))
                {
                    list = new List<string[]>();
                    byScene.Add(parts[0], list);
                }

                list.Add(parts);
            }

            foreach (KeyValuePair<string, List<string[]>> sceneLinks in byScene)
            {
                var scene = EditorSceneManager.OpenScene(sceneLinks.Key, OpenSceneMode.Single);
                ReplaceBridges();
                RemoveAdded<ColorOccupancy>();
                RemoveAdded<PuzzleButton>();
                RemoveAdded<GoalPad>();
                RemoveAdded<RobotAgent>();
                RemoveAdded<BreakableWall>();
                RemoveAddedVolumes();
                ApplyLinks(sceneLinks.Value);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("씬 참조를 프리팹 컴포넌트로 다시 연결했다.");
        }

        static void ApplyLinks(List<string[]> links)
        {
            var arrays = new Dictionary<string, int>();
            for (int i = 0; i < links.Count; i++)
            {
                string path = links[i][3];
                int marker = path.IndexOf(".Array.data[", System.StringComparison.Ordinal);
                if (marker < 0)
                {
                    continue;
                }

                string key = links[i][1] + "|" + links[i][2] + "|" + path.Substring(0, marker);
                int index = int.Parse(path.Substring(marker + ".Array.data[".Length).TrimEnd(']'));
                if (!arrays.TryGetValue(key, out int size) || index + 1 > size)
                {
                    arrays[key] = index + 1;
                }
            }

            foreach (KeyValuePair<string, int> array in arrays)
            {
                string[] key = array.Key.Split('|');
                Component owner = FindNamed(key[0], key[1], true);
                if (owner == null)
                {
                    Debug.LogWarning("배열 주인을 찾지 못했다. " + array.Key);
                    continue;
                }

                SerializedObject serialized = new SerializedObject(owner);
                SerializedProperty property = serialized.FindProperty(key[2]);
                property.arraySize = array.Value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            for (int i = 0; i < links.Count; i++)
            {
                string[] link = links[i];
                Component owner = FindNamed(link[1], link[2], true);
                Component target = FindNamed(link[4], link[5], false);
                if (owner == null || target == null)
                {
                    Debug.LogWarning("연결 실패 " + link[1] + " " + link[3] + " -> " + link[4] + " " + link[5]);
                    continue;
                }

                SerializedObject serialized = new SerializedObject(owner);
                SerializedProperty property = serialized.FindProperty(link[3]);
                if (property == null)
                {
                    Debug.LogWarning("속성을 찾지 못했다. " + link[3]);
                    continue;
                }

                property.objectReferenceValue = target;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Component FindNamed(string objectName, string typeOrGuid, bool guid)
        {
            System.Type type = guid ? TypeFromGuid(typeOrGuid) : TypeFromName(typeOrGuid);
            if (type == null)
            {
                return null;
            }

            Component[] components = Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component != null && component.gameObject.name == objectName && type.IsInstanceOfType(component))
                {
                    return component;
                }
            }

            return null;
        }

        static System.Type TypeFromGuid(string guid)
        {
            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            return script == null ? null : script.GetClass();
        }

        static System.Type TypeFromName(string typeName)
        {
            System.Type[] types = typeof(RobotAgent).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                if (types[i].Name == typeName)
                {
                    return types[i];
                }
            }

            return null;
        }

        public static void Bind()
        {
            SetupButtons();
            SetupGoals();
            SetupRobots();
            SetupWalls();
            SetupBridge();
            AssetDatabase.SaveAssets();
            string[] scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/00_Scenes" });
            for (int i = 0; i < scenes.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(scenes[i]);
                CleanScene(path);
            }

            Debug.Log("버튼, 골, 로봇, 벽의 공통 컴포넌트를 Default 프리팹으로 옮겼다.");
        }

        static void SetupButtons()
        {
            AddBlockGameplay(ButtonDefault, ButtonJudgmentSize, false);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Red.prefab", AcceptedColor.Red);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Green.prefab", AcceptedColor.Green);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_Blue.prefab", AcceptedColor.Blue);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/02_Button/Button_Block_White.prefab", AcceptedColor.White);
        }

        static void SetupGoals()
        {
            AddBlockGameplay(GoalDefault, GoalJudgmentSize, true);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Red.prefab", AcceptedColor.Red);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Green.prefab", AcceptedColor.Green);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_Blue.prefab", AcceptedColor.Blue);
            SetAccepted("Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_White.prefab", AcceptedColor.White);
        }

        static void SetupRobots()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(RobotDefault);
            if (root.GetComponent<RobotAgent>() == null)
            {
                root.AddComponent<RobotAgent>();
            }

            PrefabUtility.SaveAsPrefabAsset(root, RobotDefault);
            PrefabUtility.UnloadPrefabContents(root);
            SetRobotColor("Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Red.prefab", RobotColor.Red);
            SetRobotColor("Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Green.prefab", RobotColor.Green);
            SetRobotColor("Assets/03_Prefab/00_3DPuzzle/01_Robot/Robot_Blue.prefab", RobotColor.Blue);
        }

        static void SetupWalls()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BreakableDefault);
            if (root.GetComponent<BreakableWall>() == null)
            {
                root.AddComponent<BreakableWall>();
            }

            PrefabUtility.SaveAsPrefabAsset(root, BreakableDefault);
            PrefabUtility.UnloadPrefabContents(root);
            SetWallColor("Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Red.prefab", RobotColor.Red);
            SetWallColor("Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Green.prefab", RobotColor.Green);
            SetWallColor("Assets/03_Prefab/00_3DPuzzle/00_Wall/Breakable_Wall_Blue.prefab", RobotColor.Blue);
        }

        static void SetupBridge()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BridgePath) != null)
            {
                return;
            }

            GameObject wall = AssetDatabase.LoadAssetAtPath<GameObject>(Unbreakable);
            GameObject variant = PrefabUtility.InstantiatePrefab(wall) as GameObject;
            MotionPlatform motion = variant.AddComponent<MotionPlatform>();
            SerializedObject serialized = new SerializedObject(motion);
            serialized.FindProperty("_heldOffset").vector3Value = new Vector3(0f, 6f, 0f);
            serialized.FindProperty("_duration").floatValue = PuzzleTuning.PlatformMoveSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(variant, BridgePath);
            Object.DestroyImmediate(variant);
        }

        static void AddBlockGameplay(string path, float size, bool goal)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform volume = root.transform.Find("Occupancy");
            if (volume == null)
            {
                var volumeObject = new GameObject("Occupancy");
                volume = volumeObject.transform;
                volume.SetParent(root.transform, false);
                BoxCollider box = volumeObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = Vector3.one * size;
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }

                    volume.position = new Vector3(bounds.center.x, bounds.max.y + 0.55f, bounds.center.z);
                }
            }

            ColorOccupancy occupancy = root.GetComponent<ColorOccupancy>();
            if (occupancy == null)
            {
                occupancy = root.AddComponent<ColorOccupancy>();
            }

            if (goal)
            {
                GoalPad pad = root.GetComponent<GoalPad>();
                if (pad == null)
                {
                    pad = root.AddComponent<GoalPad>();
                }

                SerializedObject serializedPad = new SerializedObject(pad);
                serializedPad.FindProperty("_occupancy").objectReferenceValue = occupancy;
                serializedPad.ApplyModifiedPropertiesWithoutUndo();
                Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    if (colliders[i].gameObject.name != "Occupancy")
                    {
                        colliders[i].enabled = false;
                    }
                }
            }
            else
            {
                PuzzleButton button = root.GetComponent<PuzzleButton>();
                if (button == null)
                {
                    button = root.AddComponent<PuzzleButton>();
                }

                SerializedObject serializedButton = new SerializedObject(button);
                serializedButton.FindProperty("_occupancy").objectReferenceValue = occupancy;
                serializedButton.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void SetAccepted(string path, AcceptedColor color)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            ColorOccupancy occupancy = root.GetComponent<ColorOccupancy>();
            SerializedObject serialized = new SerializedObject(occupancy);
            serialized.FindProperty("_accepted").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void SetRobotColor(string path, RobotColor color)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            RobotAgent agent = root.GetComponent<RobotAgent>();
            SerializedObject serialized = new SerializedObject(agent);
            serialized.FindProperty("_color").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void SetWallColor(string path, RobotColor color)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            BreakableWall wall = root.GetComponent<BreakableWall>();
            SerializedObject serialized = new SerializedObject(wall);
            serialized.FindProperty("_color").enumValueIndex = (int)color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void CleanScene(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ReplaceBridges();
            CopyButtonEffects();
            RetargetAddedComponents();
            RemoveAddedVolumes();
            EditorSceneManager.SaveScene(scene);
        }

        static void ReplaceBridges()
        {
            GameObject bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BridgePath);
            MotionPlatform[] platforms = Object.FindObjectsByType<MotionPlatform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < platforms.Length; i++)
            {
                MotionPlatform platform = platforms[i];
                if (platform == null || PrefabUtility.GetCorrespondingObjectFromSource(platform) != null)
                {
                    continue;
                }

                GameObject replacement = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab);
                replacement.transform.SetPositionAndRotation(platform.transform.position, platform.transform.rotation);
                replacement.transform.localScale = platform.transform.localScale;
                replacement.name = platform.name;
                Retarget(platform, replacement.GetComponent<MotionPlatform>());
                Object.DestroyImmediate(platform.gameObject);
            }
        }

        static void CopyButtonEffects()
        {
            PuzzleButton[] buttons = Object.FindObjectsByType<PuzzleButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                PuzzleButton added = buttons[i];
                if (added == null || !PrefabUtility.IsAddedComponentOverride(added))
                {
                    continue;
                }

                PuzzleButton[] onObject = added.GetComponents<PuzzleButton>();
                PuzzleButton kept = null;
                for (int j = 0; j < onObject.Length; j++)
                {
                    if (!PrefabUtility.IsAddedComponentOverride(onObject[j]))
                    {
                        kept = onObject[j];
                    }
                }

                if (kept == null)
                {
                    continue;
                }

                SerializedObject from = new SerializedObject(added);
                SerializedObject to = new SerializedObject(kept);
                CopyArray(from.FindProperty("_entryEffects"), to.FindProperty("_entryEffects"));
                CopyArray(from.FindProperty("_heldEffects"), to.FindProperty("_heldEffects"));
                to.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void CopyArray(SerializedProperty from, SerializedProperty to)
        {
            to.arraySize = from.arraySize;
            for (int i = 0; i < from.arraySize; i++)
            {
                to.GetArrayElementAtIndex(i).objectReferenceValue = from.GetArrayElementAtIndex(i).objectReferenceValue;
            }
        }

        static void RetargetAddedComponents()
        {
            var owners = new List<SerializedObject>();
            var paths = new List<string>();
            var hosts = new List<GameObject>();
            var types = new List<System.Type>();
            Component[] components = Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < components.Length; i++)
            {
                Component owner = components[i];
                if (owner == null || (IsReplacedComponent(owner) && PrefabUtility.IsAddedComponentOverride(owner)))
                {
                    continue;
                }

                SerializedObject serialized = new SerializedObject(owner);
                SerializedProperty property = serialized.GetIterator();
                bool entered = true;
                while (property.Next(entered))
                {
                    entered = false;
                    if (property.propertyType != SerializedPropertyType.ObjectReference)
                    {
                        continue;
                    }

                    var target = property.objectReferenceValue as Component;
                    if (target == null || !IsReplacedComponent(target) || !PrefabUtility.IsAddedComponentOverride(target))
                    {
                        continue;
                    }

                    owners.Add(serialized);
                    paths.Add(property.propertyPath);
                    hosts.Add(target.gameObject);
                    types.Add(target.GetType());
                }
            }

            RemoveAdded<ColorOccupancy>();
            RemoveAdded<PuzzleButton>();
            RemoveAdded<GoalPad>();
            RemoveAdded<RobotAgent>();
            RemoveAdded<BreakableWall>();
            for (int i = 0; i < owners.Count; i++)
            {
                Component replacement = hosts[i] == null ? null : hosts[i].GetComponent(types[i]);
                SerializedProperty property = owners[i].FindProperty(paths[i]);
                if (property != null)
                {
                    property.objectReferenceValue = replacement;
                    owners[i].ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static bool IsReplacedComponent(Component component)
        {
            return component is ColorOccupancy
                || component is PuzzleButton
                || component is GoalPad
                || component is RobotAgent
                || component is BreakableWall;
        }

        static void RemoveAdded<T>() where T : Component
        {
            T[] components = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null && PrefabUtility.IsAddedComponentOverride(components[i]))
                {
                    Object.DestroyImmediate(components[i]);
                }
            }
        }

        static void RemoveAddedVolumes()
        {
            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null
                    && transforms[i].name == "Occupancy"
                    && PrefabUtility.IsAddedGameObjectOverride(transforms[i].gameObject))
                {
                    Object.DestroyImmediate(transforms[i].gameObject);
                }
            }
        }

        static void Retarget(Object from, Object to)
        {
            Component[] components = Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    continue;
                }

                SerializedObject serialized = new SerializedObject(components[i]);
                SerializedProperty property = serialized.GetIterator();
                bool changed = false;
                bool entered = true;
                while (property.Next(entered))
                {
                    entered = false;
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == from)
                    {
                        property.objectReferenceValue = to;
                        changed = true;
                    }
                }

                if (changed)
                {
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }
}

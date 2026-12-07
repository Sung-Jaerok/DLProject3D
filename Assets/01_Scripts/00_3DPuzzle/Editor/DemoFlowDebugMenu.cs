#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class DemoFlowDebugMenu
    {
        const string RunsKey = "VoiceLinkDemoRuns";

        [MenuItem("Tools/3D Puzzle/Demo/Press A")]
        public static void PressA()
        {
            DemoFlowController flow = Object.FindAnyObjectByType<DemoFlowController>();
            if (flow == null)
            {
                Debug.LogError("DemoFlowController가 없습니다.");
                return;
            }

            flow.PressA();
        }

        [MenuItem("Tools/3D Puzzle/Demo/Rehearse 1 Run")]
        public static void RehearseOnce()
        {
            Queue(1);
        }

        [MenuItem("Tools/3D Puzzle/Demo/Rehearse 3 Runs")]
        public static void Rehearse()
        {
            Queue(3);
        }

        static void Queue(int runs)
        {
            SessionState.SetInt(RunsKey, runs);
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
        }
    }
}
#endif

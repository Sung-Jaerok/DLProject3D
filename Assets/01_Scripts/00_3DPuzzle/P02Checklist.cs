using System.Collections.Generic;
using System.IO;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class P02Checklist : MonoBehaviour
    {
        [SerializeField] PuzzleSession _session;
        [SerializeField] bool _runOnPlay;

        readonly List<string> _lines = new List<string>();

        public bool RunOnPlay
        {
            get => _runOnPlay;
            set => _runOnPlay = value;
        }

        void Start()
        {
            if (_runOnPlay)
            {
                RunAsync().Forget();
            }
        }

        public void Run()
        {
            RunAsync().Forget();
        }

        async UniTaskVoid RunAsync()
        {
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }

            await UniTask.Delay(300);
            RobotAgent red = Find(RobotColor.Red);
            RobotAgent green = Find(RobotColor.Green);
            RobotAgent blue = Find(RobotColor.Blue);
            Check("로봇 3색", red != null && green != null && blue != null, "red/green/blue");

            await CheckIgnoredMoveWithoutSelection(red);
            await CheckAttackBreaksSameColor(red);
            await CheckDefaultMoveIsOneSecond(red);
            await CheckDefaultRotateIs90(red);
            await CheckFortyFiveThenLocalMove(red);
            await CheckFrontRotateIgnored(red);
            await CheckMissingRobotClearsSelection(red, blue);
            await CheckMove5BlockedStillLasts(green);
            await CheckReplaceDoesNotSnap(red);
            await CheckEmptyKeepsExecution(red);
            await CheckOldFinallyDoesNotCorrupt(red);

            string report = string.Join("\n", _lines);
            Debug.Log(report);
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "P02Checklist.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? string.Empty);
            File.WriteAllText(path, report, Encoding.UTF8);
        }

        async UniTask CheckIgnoredMoveWithoutSelection(RobotAgent red)
        {
            _session.RestoreWorld();
            RobotAgent blue = Find(RobotColor.Blue);
            blue.gameObject.SetActive(false);
            _session.SubmitText("Select(blue)");
            await WaitUntilIdle(1f);
            blue.gameObject.SetActive(true);
            Vector3 before = red.transform.position;
            _session.SubmitText("Move(Front)");
            await UniTask.Delay(400);
            float moved = Vector3.Distance(before, red.transform.position);
            Check("무선택 Move 무시", _session.Selected == null && moved < 0.2f, $"moved={moved:0.00}");
        }

        async UniTask CheckAttackBreaksSameColor(RobotAgent red)
        {
            _session.RestoreWorld();
            BreakableWall wall = Object.FindAnyObjectByType<BreakableWall>();
            Vector3 position = wall.transform.position + Vector3.back * 1.2f;
            position.y = red.InitialPosition.y;
            red.transform.SetPositionAndRotation(position, Quaternion.identity);
            Physics.SyncTransforms();
            _session.SubmitText("Select(red) Interact()");
            await WaitUntilIdle(1f);
            Check("같은 색 벽 공격", wall.IsBroken, $"broken={wall.IsBroken}");
            _session.RestoreWorld();
        }

        async UniTask CheckDefaultMoveIsOneSecond(RobotAgent red)
        {
            _session.RestoreWorld();
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
            Vector3 before = red.transform.position;
            float started = Time.time;
            _session.SubmitText("Select(red) Move(Front)");
            await WaitUntilIdle(3f);
            float elapsed = Time.time - started;
            float moved = Vector3.Distance(before, red.transform.position);
            Check("생략 Move 1초", elapsed >= 0.85f && elapsed <= 1.4f && moved > 1.2f, $"time={elapsed:0.00} moved={moved:0.00}");
        }

        async UniTask CheckDefaultRotateIs90(RobotAgent red)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red) Rotate(Left)");
            await WaitUntilIdle(2f);
            float yaw = FlatYaw(red.transform);
            Check("생략 Rotate 90도", Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 8f, $"yaw={yaw:0.0}");
        }

        async UniTask CheckFortyFiveThenLocalMove(RobotAgent red)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red) Rotate(Left,45) Move(Front)");
            await WaitUntilIdle(3f);
            float yaw = FlatYaw(red.transform);
            Vector3 delta = red.transform.position - red.InitialPosition;
            delta.y = 0f;
            Vector3 forward = red.transform.forward;
            forward.y = 0f;
            float align = Vector3.Angle(forward, delta);
            Check(
                "45도 후 로컬 이동",
                Mathf.Abs(Mathf.DeltaAngle(yaw, -45f)) < 8f && delta.magnitude > 1.2f && align < 20f,
                $"yaw={yaw:0.0} move={delta.magnitude:0.00} align={align:0.0}");
        }

        async UniTask CheckFrontRotateIgnored(RobotAgent red)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red) Rotate(Front) Move(Front)");
            await WaitUntilIdle(3f);
            float yaw = FlatYaw(red.transform);
            float movedZ = red.transform.position.z - red.InitialPosition.z;
            Check("Front 회전 무시 후 이동", Mathf.Abs(yaw) < 8f && movedZ > 1.2f, $"yaw={yaw:0.0} dz={movedZ:0.00}");
        }

        async UniTask CheckMissingRobotClearsSelection(RobotAgent red, RobotAgent blue)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red)");
            await WaitUntilIdle(1f);
            blue.gameObject.SetActive(false);
            Vector3 before = red.transform.position;
            _session.SubmitText("Select(blue) Move(Front)");
            await UniTask.Delay(500);
            float moved = Vector3.Distance(before, red.transform.position);
            Check("없는 로봇 선택 후 무선택", _session.Selected == null && moved < 0.2f, $"moved={moved:0.00}");
            blue.gameObject.SetActive(true);
        }

        async UniTask CheckMove5BlockedStillLasts(RobotAgent green)
        {
            _session.RestoreWorld();
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
            float started = Time.time;
            _session.SubmitText("Select(green) Move(Front,5)");
            await WaitUntilIdle(8f);
            float elapsed = Time.time - started;
            float z = green.transform.position.z;
            Check("벽 앞 Move5가 5초", elapsed >= 4.6f && elapsed <= 5.8f && z < 1.3f, $"time={elapsed:0.00} z={z:0.00}");
        }

        async UniTask CheckReplaceDoesNotSnap(RobotAgent red)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red) Move(Front,5)");
            await UniTask.Delay(400);
            Vector3 atCancel = red.transform.position;
            Quaternion rotationAtCancel = red.transform.rotation;
            _session.SubmitText("Rotate(Left,45)");
            await WaitUntilIdle(2f);
            float jump = Vector3.Distance(atCancel, red.transform.position);
            float yaw = FlatYaw(red.transform);
            float cancelYaw = FlatYaw(rotationAtCancel);
            Check(
                "교체 후 스냅 없음",
                jump < 0.45f && Mathf.Abs(Mathf.DeltaAngle(yaw, -45f)) < 10f && Mathf.Abs(cancelYaw) < 15f,
                $"jump={jump:0.00} yaw={yaw:0.0}");
        }

        async UniTask CheckEmptyKeepsExecution(RobotAgent red)
        {
            _session.RestoreWorld();
            int countBefore = _session.CommandCount;
            _session.SubmitText("Select(red) Move(Front,3)");
            await UniTask.Delay(250);
            bool wasRunning = _session.IsRunning;
            _session.SubmitText(string.Empty);
            await UniTask.Delay(400);
            float moved = red.transform.position.z - red.InitialPosition.z;
            Check(
                "빈 입력은 횟수만 증가하고 실행 유지",
                wasRunning && _session.IsRunning && _session.CommandCount == countBefore + 2 && moved > 0.3f,
                $"running={_session.IsRunning} countDelta={_session.CommandCount - countBefore} dz={moved:0.00}");
            _session.SubmitText("ResetGame()");
            await WaitUntilIdle(1f);
        }

        async UniTask CheckOldFinallyDoesNotCorrupt(RobotAgent red)
        {
            _session.RestoreWorld();
            _session.SubmitText("Select(red) Move(Front,5)");
            await UniTask.Delay(100);
            _session.SubmitText("Move(Back,5)");
            await UniTask.Delay(100);
            Vector3 atLast = red.transform.position;
            _session.SubmitText("Rotate(Left,20)");
            await WaitUntilIdle(2f);
            float jump = Vector3.Distance(atLast, red.transform.position);
            float yaw = FlatYaw(red.transform);
            Check(
                "연속 취소 후 마지막 회전만 유지",
                jump < 0.5f && Mathf.Abs(Mathf.DeltaAngle(yaw, -20f)) < 10f,
                $"jump={jump:0.00} yaw={yaw:0.0}");
        }

        async UniTask WaitUntilIdle(float timeoutSeconds)
        {
            float start = Time.time;
            await UniTask.Yield();
            while (_session.IsRunning && Time.time - start < timeoutSeconds)
            {
                await UniTask.Yield();
            }
        }

        RobotAgent Find(RobotColor color)
        {
            IReadOnlyList<RobotAgent> robots = _session.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                if (robots[i] != null && robots[i].Color == color)
                {
                    return robots[i];
                }
            }

            return null;
        }

        static float FlatYaw(Transform body)
        {
            Vector3 forward = body.forward;
            forward.y = 0f;
            return Vector3.SignedAngle(Vector3.forward, forward, Vector3.up);
        }

        static float FlatYaw(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;
            return Vector3.SignedAngle(Vector3.forward, forward, Vector3.up);
        }

        void Check(string name, bool passed, string detail)
        {
            _lines.Add($"{(passed ? "PASS" : "FAIL")} {name} {detail}");
        }
    }
}

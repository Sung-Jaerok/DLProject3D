using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class P03Checklist : MonoBehaviour
    {
        [SerializeField] PuzzleSession _session;
        [SerializeField] EntryTally _entryTally;
        [SerializeField] ColorOccupancy _entryOccupancy;
        [SerializeField] EntryTally _swapTally;
        [SerializeField] ColorOccupancy _swapOccupancy;
        [SerializeField] MotionPlatform _swapPlatform;
        [SerializeField] MotionPlatform _bridge;
        [SerializeField] ColorOccupancy _orRedOccupancy;
        [SerializeField] ColorOccupancy _orBlueOccupancy;
        [SerializeField] ColorOccupancy _crushOccupancy;
        [SerializeField] Transform _crushPoint;
        [SerializeField] ColorOccupancy _missileOccupancy;
        [SerializeField] Transform _missileVictimPoint;
        [SerializeField] Transform _existingWall;
        [SerializeField] GoalSet _goals;
        [SerializeField] GoalPad _redGoal;
        [SerializeField] GoalPad _greenGoal;
        [SerializeField] GoalPad _whiteGoal;
        [SerializeField] RobotAgent _red;
        [SerializeField] RobotAgent _green;
        [SerializeField] RobotAgent _blue;
        [SerializeField] bool _runOnPlay;

        readonly List<string> _lines = new List<string>();

        void Start()
        {
            if (_runOnPlay)
            {
                StartCoroutine(RunRoutine());
            }
        }

        public void Run()
        {
            StartCoroutine(RunRoutine());
        }

        IEnumerator RunRoutine()
        {
            Application.runInBackground = true;
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }

            yield return WaitPhysics(2);
            _session.RestoreWorld();
            yield return WaitPhysics(2);

            yield return CheckWrongColor();
            yield return CheckEntryOnceAndColliders();
            yield return CheckLeaveAndReenter();
            yield return CheckSwap();
            yield return CheckOrBridge();
            yield return CheckBridgeDescent();
            yield return CheckCrushAndExistingWall();
            yield return CheckMissilePassesWall();
            yield return CheckGoals();
            yield return CheckCommandDoesNotCancelPlatform();
            yield return CheckReset();

            string report = string.Join("\n", _lines);
            Debug.Log(report);
            WriteReport();
        }

        IEnumerator CheckWrongColor()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            int spawned = SpawnedWall.Count;
            Teleport(_green, StandOn(_entryOccupancy));
            yield return new WaitForSeconds(0.35f);
            Check(
                "잘못된 색 무반응",
                _entryTally.Count == 0 && !_entryOccupancy.Contains(_green) && SpawnedWall.Count == spawned,
                $"tally={_entryTally.Count} spawned={SpawnedWall.Count}");
        }

        IEnumerator CheckEntryOnceAndColliders()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            int colliders = _entryOccupancy.GetComponentsInChildren<Collider>(true).Length;
            Teleport(_red, StandOn(_entryOccupancy));
            yield return new WaitForSeconds(0.35f);
            int afterEnter = _entryTally.Count;
            int spawned = SpawnedWall.Count;
            yield return new WaitForSeconds(0.5f);
            Check(
                "서 있는 동안 진입 1회, 다중 Collider",
                colliders >= 2 && afterEnter == 1 && _entryTally.Count == 1 && spawned >= 2,
                $"colliders={colliders} tally={_entryTally.Count} spawned={spawned}");
        }

        IEnumerator CheckLeaveAndReenter()
        {
            Teleport(_red, _red.InitialPosition);
            yield return new WaitForSeconds(0.3f);
            int afterLeave = _entryTally.Count;
            Teleport(_red, StandOn(_entryOccupancy));
            yield return new WaitForSeconds(0.35f);
            Check(
                "이탈 후 재진입",
                afterLeave == 1 && _entryTally.Count == 2,
                $"afterLeave={afterLeave} tally={_entryTally.Count}");
        }

        IEnumerator CheckSwap()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            SetYaw(_red, 30f);
            SetYaw(_green, -20f);
            Teleport(_red, StandOn(_swapOccupancy));
            yield return new WaitForSeconds(0.3f);
            int tally = _swapTally.Count;
            bool greenThere = _swapOccupancy.Contains(_green);
            bool redGone = !_swapOccupancy.Contains(_red);
            float redYaw = Yaw(_red);
            float greenYaw = Yaw(_green);
            bool positionsSwapped = Vector3.Distance(_red.transform.position, _green.InitialPosition) < 0.4f
                && Vector3.Distance(_green.transform.position, StandOn(_swapOccupancy)) < 0.8f;
            yield return new WaitForSeconds(1.1f);
            float heldGap = Vector3.Distance(_swapPlatform.transform.position, _swapPlatform.HeldPosition);
            Check(
                "교환 방향 유지, 연쇄 없음, 유지 효과",
                tally == 1
                    && _swapTally.Count == 1
                    && greenThere
                    && redGone
                    && positionsSwapped
                    && Mathf.Abs(Mathf.DeltaAngle(redYaw, 30f)) < 8f
                    && Mathf.Abs(Mathf.DeltaAngle(greenYaw, -20f)) < 8f
                    && heldGap < 0.45f,
                $"tally={_swapTally.Count} yaw={redYaw:0}/{greenYaw:0} heldGap={heldGap:0.00}");

            Teleport(_green, _green.InitialPosition + Vector3.right * 2f);
            yield return new WaitForSeconds(1.1f);
            float restGap = Vector3.Distance(_swapPlatform.transform.position, _swapPlatform.RestPosition);
            Check(
                "점유가 빠지면 유지 효과 복귀",
                restGap < 0.45f && _swapTally.Count == 1,
                $"restGap={restGap:0.00} tally={_swapTally.Count}");
        }

        IEnumerator CheckOrBridge()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            Teleport(_red, StandOn(_orRedOccupancy));
            Teleport(_blue, StandOn(_orBlueOccupancy));
            yield return new WaitForSeconds(1.15f);
            float raised = Vector3.Distance(_bridge.transform.position, _bridge.HeldPosition);
            Teleport(_red, _red.InitialPosition);
            yield return new WaitForSeconds(0.45f);
            float stillRaised = Vector3.Distance(_bridge.transform.position, _bridge.HeldPosition);
            Check(
                "OR 버튼 하나만 놓아도 유지",
                raised < 0.45f && stillRaised < 0.45f && _orBlueOccupancy.Contains(_blue),
                $"raised={raised:0.00} still={stillRaised:0.00}");
        }

        IEnumerator CheckBridgeDescent()
        {
            float top = TopOf(_bridge);
            Teleport(_blue, new Vector3(_bridge.transform.position.x, top, _bridge.transform.position.z));
            Teleport(_red, _red.InitialPosition);
            yield return new WaitForSeconds(0.25f);
            float earlyY = _blue.transform.position.y;
            bool earlyAlive = !_blue.IsDead;
            yield return new WaitForSeconds(1f);
            Check(
                "다리 하강에 로봇이 함께 내려가 추락",
                earlyAlive && earlyY < top - 0.35f && earlyY > top - 2.6f && _blue.IsDead && _blue.LastFailure == RobotFailureKind.Fall,
                $"earlyY={earlyY:0.00} finalY={_blue.transform.position.y:0.00} top={top:0.00} dead={_blue.IsDead} kind={_blue.LastFailure}");
        }

        IEnumerator CheckCrushAndExistingWall()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            bool wallRemains = _existingWall != null && _existingWall.gameObject.activeInHierarchy;
            Teleport(_blue, new Vector3(_crushPoint.position.x, 0f, _crushPoint.position.z));
            Teleport(_red, StandOn(_crushOccupancy));
            yield return new WaitForSeconds(0.35f);
            Check(
                "로봇 위 생성은 사망, 기존 벽 위치에도 생성",
                wallRemains
                    && _existingWall.gameObject.activeInHierarchy
                    && _blue.IsDead
                    && _blue.LastFailure == RobotFailureKind.Crushed
                    && SpawnedWall.Count >= 1,
                $"dead={_blue.IsDead} kind={_blue.LastFailure} spawned={SpawnedWall.Count} wall={_existingWall.gameObject.activeInHierarchy}");
        }

        IEnumerator CheckMissilePassesWall()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            Teleport(_red, new Vector3(_missileVictimPoint.position.x, 0f, _missileVictimPoint.position.z));
            Teleport(_green, StandOn(_missileOccupancy));
            yield return new WaitForSeconds(0.35f);
            int flying = Missile.Count;
            yield return new WaitForSeconds(1.1f);
            int afterWall = Missile.Count;
            bool redAliveMid = !_red.IsDead;
            yield return new WaitForSeconds(1.4f);
            Check(
                "미사일은 벽을 지나 로봇만 제거",
                flying >= 1 && afterWall >= 1 && redAliveMid && _red.IsDead && _red.LastFailure == RobotFailureKind.Missile && Missile.Count == 0,
                $"flying={flying} afterWall={afterWall} dead={_red.IsDead} left={Missile.Count}");
        }

        IEnumerator CheckGoals()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            Teleport(_green, StandOn(_redGoal));
            yield return WaitPhysics(2);
            bool wrong = !_redGoal.IsSatisfied && !_goals.AllSatisfied;
            Teleport(_red, StandOn(_redGoal));
            Teleport(_green, StandOn(_greenGoal));
            Teleport(_blue, StandOn(_whiteGoal));
            yield return WaitPhysics(2);
            bool all = _redGoal.IsSatisfied && _greenGoal.IsSatisfied && _whiteGoal.IsSatisfied && _goals.AllSatisfied;
            Vector3 whitePosition = _whiteGoal.transform.position;
            Vector3 redPosition = _redGoal.transform.position;
            _whiteGoal.transform.position = redPosition;
            Physics.SyncTransforms();
            Teleport(_green, _green.InitialPosition);
            Teleport(_blue, _blue.InitialPosition);
            Teleport(_red, StandOn(_redGoal));
            yield return WaitPhysics(2);
            bool shared = _redGoal.IsSatisfied && _whiteGoal.IsSatisfied;
            _whiteGoal.transform.position = whitePosition;
            Physics.SyncTransforms();
            Teleport(_red, _red.InitialPosition);
            yield return WaitPhysics(2);
            Check(
                "목적지 색, 동시 점유, 한 로봇의 겹친 목적지",
                wrong && all && shared && !_goals.AllSatisfied,
                $"wrong={wrong} all={all} shared={shared} afterLeave={_goals.AllSatisfied}");
        }

        IEnumerator CheckCommandDoesNotCancelPlatform()
        {
            _session.RestoreWorld();
            yield return WaitPhysics(2);
            Teleport(_red, StandOn(_orRedOccupancy));
            yield return new WaitForSeconds(0.25f);
            _session.SubmitText("Select(green) Move(Back,1)");
            yield return new WaitForSeconds(1.05f);
            float heldGap = Vector3.Distance(_bridge.transform.position, _bridge.HeldPosition);
            float moved = _green.InitialPosition.z - _green.transform.position.z;
            Check(
                "명령 교체가 다리 Tween을 유지",
                heldGap < 0.45f && moved > 0.8f,
                $"heldGap={heldGap:0.00} moved={moved:0.00}");
        }

        IEnumerator CheckReset()
        {
            int failures = _session.FailureCount;
            _session.SubmitText("ResetGame()");
            yield return WaitPhysics(3);
            float redGap = Vector3.Distance(_red.transform.position, _red.InitialPosition);
            float bridgeGap = Vector3.Distance(_bridge.transform.position, _bridge.RestPosition);
            float platformGap = Vector3.Distance(_swapPlatform.transform.position, _swapPlatform.RestPosition);
            Check(
                "초기화 뒤 최초 상태",
                redGap < 0.05f
                    && !_red.IsDead
                    && !_blue.IsDead
                    && SpawnedWall.Count == 0
                    && Missile.Count == 0
                    && bridgeGap < 0.05f
                    && platformGap < 0.05f
                    && _entryTally.Count == 0
                    && _swapTally.Count == 0
                    && _session.CommandCount == 0
                    && _session.FailureCount == failures + 1
                    && _session.Selected == null,
                $"red={redGap:0.00} spawned={SpawnedWall.Count} missile={Missile.Count} fail={_session.FailureCount}");
        }

        static IEnumerator WaitPhysics(int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        static Vector3 StandOn(Component pad)
        {
            Transform volume = pad.transform.Find("Occupancy");
            if (volume != null)
            {
                return volume.position - Vector3.up * 0.55f;
            }

            return pad.transform.position;
        }

        static float TopOf(Component block)
        {
            Renderer[] renderers = block.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return block.transform.position.y;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds.max.y;
        }

        static void Teleport(RobotAgent robot, Vector3 position)
        {
            robot.Teleport(position);
        }

        static void SetYaw(RobotAgent robot, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            robot.transform.rotation = rotation;
            if (robot.TryGetComponent(out Rigidbody body))
            {
                body.rotation = rotation;
            }
        }

        static float Yaw(RobotAgent robot)
        {
            Vector3 forward = robot.transform.forward;
            forward.y = 0f;
            return Vector3.SignedAngle(Vector3.forward, forward, Vector3.up);
        }

        void Check(string name, bool passed, string detail)
        {
            _lines.Add($"{(passed ? "PASS" : "FAIL")} {name} {detail}");
            WriteReport();
        }

        void WriteReport()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "P03Checklist.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? string.Empty);
            File.WriteAllText(path, string.Join("\n", _lines), Encoding.UTF8);
        }
    }
}

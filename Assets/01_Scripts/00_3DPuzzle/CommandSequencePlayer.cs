using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    public enum GuidedMoveMode
    {
        UntilEdge = 0,
        UntilBlocked = 1,
        WithAttack = 2
    }

    public static class RobotEnvironmentSensor
    {
        const float FloorProbeHeight = 0.35f;
        const float FloorProbeDepth = 2.2f;
        const float BlockCastHeight = 0.6f;
        const float BlockCastRadius = 0.18f;

        public static bool HasFloorAhead(Transform body, Vector3 direction, float lookAhead)
        {
            if (body == null)
            {
                return false;
            }

            Vector3 planar = direction;
            planar.y = 0f;
            if (planar.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            planar.Normalize();
            Vector3 point = body.position + Vector3.up * FloorProbeHeight + planar * Mathf.Max(0.05f, lookAhead);
            PhysicsScene physics = body.gameObject.scene.GetPhysicsScene();
            for (int i = 0; i < 3; i++)
            {
                if (!physics.Raycast(point, Vector3.down, out RaycastHit hit, FloorProbeDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                if (hit.collider != null && hit.collider.transform.IsChildOf(body))
                {
                    point = hit.point + Vector3.down * 0.05f;
                    continue;
                }

                return hit.normal.y > 0.45f;
            }

            return false;
        }

        public static bool IsBlocked(Transform body, float bodyRadius, Vector3 direction, float extraDistance)
        {
            if (body == null)
            {
                return true;
            }

            Vector3 planar = direction;
            planar.y = 0f;
            if (planar.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            planar.Normalize();
            float lead = Mathf.Max(0.05f, bodyRadius);
            Vector3 origin = body.position + Vector3.up * BlockCastHeight + planar * (lead + 0.02f);
            float distance = Mathf.Max(0.04f, extraDistance);
            PhysicsScene physics = body.gameObject.scene.GetPhysicsScene();
            if (!physics.SphereCast(origin, BlockCastRadius, planar, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (hit.collider != null && hit.collider.transform.IsChildOf(body))
            {
                return false;
            }

            return hit.normal.y <= 0.55f;
        }
    }

    public sealed class CommandSequencePlayer
    {
        struct LaneRuntime
        {
            public LaneRuntime(RobotAgent robot, List<GameCommand> commands)
            {
                Robot = robot;
                Commands = commands;
                Index = 0;
                Wait = 0f;
                Waiting = false;
            }

            public RobotAgent Robot { get; }
            public List<GameCommand> Commands { get; }
            public int Index { get; set; }
            public float Wait { get; set; }
            public bool Waiting { get; set; }
        }

        readonly PuzzleSession _session;
        CompiledPlan _plan;
        LaneRuntime[] _lanes;
        int _step;
        int _runId;
        RobotAgent _busyRobot;
        RobotAgent _mutedRobot;
        float _waitRemaining;
        bool _waiting;
        bool _parallel;

        public CommandSequencePlayer(PuzzleSession session)
        {
            _session = session;
        }

        public bool IsRunning { get; private set; }
        public int RunId => _runId;

        public void Replace(IReadOnlyList<GameCommand> commands)
        {
            BeginRun();
            _plan = CommandPlanCompiler.Compile(commands);
            _step = 0;
            _busyRobot = null;
            _mutedRobot = null;
            _waiting = false;
            _parallel = false;
            _lanes = null;
            IsRunning = _plan.Steps.Count > 0;
            Tick();
        }

        public void ApplyImmediate(IReadOnlyList<GameCommand> commands)
        {
            if (commands == null)
            {
                return;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                _session.DispatchSystem(commands[i]);
                if (!IsRunning && commands[i].Kind == GameCommandKind.ClearQueue)
                {
                    return;
                }
            }
        }

        public void ApplyStops(IReadOnlyList<GameCommand> commands)
        {
            if (commands == null)
            {
                return;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                GameCommand command = commands[i];
                if (command.Kind == GameCommandKind.Select)
                {
                    _session.Select(command.Color);
                    continue;
                }

                if (command.Kind != GameCommandKind.Stop)
                {
                    continue;
                }

                RobotAgent robot = command.StopUsesSelection
                    ? _session.Selected
                    : _session.FindRobot(command.Color);
                Mute(robot);
            }
        }

        public void Cancel()
        {
            BeginRun();
            ClearPlan();
        }

        public bool TryUndoLastPending()
        {
            if (!IsRunning || _plan == null || _plan.Steps == null)
            {
                return false;
            }

            if (_step < _plan.Steps.Count)
            {
                _plan.Steps.RemoveAt(_plan.Steps.Count - 1);
                return true;
            }

            if (!_parallel || _lanes == null)
            {
                return false;
            }

            for (int i = _lanes.Length - 1; i >= 0; i--)
            {
                LaneRuntime lane = _lanes[i];
                if (lane.Commands == null || lane.Index >= lane.Commands.Count)
                {
                    continue;
                }

                lane.Commands.RemoveAt(lane.Commands.Count - 1);
                _lanes[i] = lane;
                return true;
            }

            return false;
        }

        public void Tick()
        {
            if (!IsRunning || _plan == null)
            {
                return;
            }

            if (_busyRobot != null && _busyRobot.IsBusy && _busyRobot.ActiveRunId == _runId)
            {
                return;
            }

            _busyRobot = null;
            if (_waiting)
            {
                _waitRemaining -= Time.deltaTime;
                if (_waitRemaining > 0f)
                {
                    return;
                }

                _waiting = false;
            }

            if (_parallel)
            {
                if (TickParallel())
                {
                    return;
                }

                _parallel = false;
                _lanes = null;
            }

            while (_step < _plan.Steps.Count)
            {
                PlanStep step = _plan.Steps[_step];
                _step++;
                if (step.Kind == PlanStepKind.Parallel)
                {
                    BeginParallel(step);
                    if (TickParallel())
                    {
                        return;
                    }

                    _parallel = false;
                    _lanes = null;
                    continue;
                }

                if (Start(step.Command))
                {
                    return;
                }

                if (!IsRunning)
                {
                    return;
                }
            }

            IsRunning = false;
        }

        bool TickParallel()
        {
            if (_lanes == null)
            {
                return false;
            }

            bool pending = false;
            for (int i = 0; i < _lanes.Length; i++)
            {
                LaneRuntime lane = _lanes[i];
                if (lane.Robot == null)
                {
                    continue;
                }

                if (lane.Waiting)
                {
                    lane.Wait -= Time.deltaTime;
                    if (lane.Wait > 0f)
                    {
                        _lanes[i] = lane;
                        pending = true;
                        continue;
                    }

                    lane.Waiting = false;
                }

                if (lane.Robot.IsBusy && lane.Robot.ActiveRunId == _runId)
                {
                    _lanes[i] = lane;
                    pending = true;
                    continue;
                }

                if (Advance(ref lane))
                {
                    pending = true;
                }

                _lanes[i] = lane;
            }

            return pending;
        }

        bool Advance(ref LaneRuntime lane)
        {
            while (lane.Index < lane.Commands.Count)
            {
                GameCommand command = lane.Commands[lane.Index];
                lane.Index++;
                if (StartOn(lane.Robot, command, ref lane))
                {
                    return true;
                }

                if (!IsRunning)
                {
                    return false;
                }
            }

            return false;
        }

        void BeginParallel(PlanStep step)
        {
            _parallel = true;
            if (step.Lanes == null || step.Lanes.Count == 0)
            {
                _lanes = System.Array.Empty<LaneRuntime>();
                return;
            }

            var lanes = new List<LaneRuntime>(step.Lanes.Count);
            for (int i = 0; i < step.Lanes.Count; i++)
            {
                LanePlan plan = step.Lanes[i];
                RobotAgent robot = _session.FindRobot(plan.Color);
                if (robot == null || plan.Commands == null || plan.Commands.Count == 0)
                {
                    continue;
                }

                lanes.Add(new LaneRuntime(robot, plan.Commands));
            }

            _lanes = lanes.ToArray();
        }

        bool Start(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.Select:
                    _session.Select(command.Color);
                    return false;
                case GameCommandKind.Move:
                case GameCommandKind.Rotate:
                case GameCommandKind.Interact:
                case GameCommandKind.IgnoredRotate:
                case GameCommandKind.MoveUntilEdge:
                case GameCommandKind.MoveUntilBlocked:
                case GameCommandKind.MoveWithAttack:
                case GameCommandKind.Wait:
                case GameCommandKind.Stop:
                    if (_session.Selected == null)
                    {
                        return false;
                    }

                    if (_session.Selected == _mutedRobot && command.Kind != GameCommandKind.Stop)
                    {
                        return false;
                    }

                    LaneRuntime unused = default;
                    bool busy = StartOn(_session.Selected, command, ref unused);
                    if (unused.Waiting)
                    {
                        _waiting = true;
                        _waitRemaining = unused.Wait;
                    }

                    if (busy && command.Kind != GameCommandKind.Wait && command.Kind != GameCommandKind.Stop)
                    {
                        _busyRobot = _session.Selected;
                    }

                    return busy || _waiting;
                default:
                    _session.DispatchSystem(command);
                    return false;
            }
        }

        bool StartOn(RobotAgent robot, GameCommand command, ref LaneRuntime lane)
        {
            if (robot == null || robot.IsDead)
            {
                return false;
            }

            if (robot == _mutedRobot && command.Kind != GameCommandKind.Stop)
            {
                return false;
            }

            switch (command.Kind)
            {
                case GameCommandKind.Move:
                    robot.BeginMove(command.Direction, command.Amount, _runId);
                    return true;
                case GameCommandKind.Rotate:
                    robot.BeginRotate(command.Direction, command.Amount, _runId);
                    return true;
                case GameCommandKind.MoveUntilEdge:
                    robot.BeginGuided(command.Direction, GuidedMoveMode.UntilEdge, command.Amount, _runId);
                    return true;
                case GameCommandKind.MoveUntilBlocked:
                    robot.BeginGuided(command.Direction, GuidedMoveMode.UntilBlocked, command.Amount, _runId);
                    return true;
                case GameCommandKind.MoveWithAttack:
                    robot.BeginGuided(command.Direction, GuidedMoveMode.WithAttack, command.Amount, _runId);
                    return true;
                case GameCommandKind.Interact:
                    robot.Attack();
                    return false;
                case GameCommandKind.IgnoredRotate:
                    return false;
                case GameCommandKind.Wait:
                    lane.Waiting = true;
                    lane.Wait = Mathf.Max(0f, command.Amount);
                    return true;
                case GameCommandKind.Stop:
                    Mute(robot);
                    return false;
                default:
                    return false;
            }
        }

        void Mute(RobotAgent robot)
        {
            if (robot == null)
            {
                return;
            }

            robot.HaltMotion();
            _mutedRobot = robot;
            if (_busyRobot == robot)
            {
                _busyRobot = null;
            }

            if (_lanes == null)
            {
                return;
            }

            for (int i = 0; i < _lanes.Length; i++)
            {
                if (_lanes[i].Robot != robot)
                {
                    continue;
                }

                LaneRuntime lane = _lanes[i];
                lane.Index = lane.Commands.Count;
                lane.Waiting = false;
                _lanes[i] = lane;
            }
        }

        int BeginRun()
        {
            int runId = ++_runId;
            IReadOnlyList<RobotAgent> robots = _session.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                RobotAgent robot = robots[i];
                if (robot == null)
                {
                    continue;
                }

                robot.BeginRun(runId);
                robot.HaltMotion();
            }

            return runId;
        }

        void ClearPlan()
        {
            _plan = null;
            _lanes = null;
            _step = 0;
            _busyRobot = null;
            _mutedRobot = null;
            _waiting = false;
            _parallel = false;
            IsRunning = false;
        }
    }
}

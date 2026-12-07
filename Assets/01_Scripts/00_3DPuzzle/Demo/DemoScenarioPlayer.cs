using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Puzzle3D
{
    /// <summary>
    /// 시연 대사와 Stage 8 칸 이동을 한곳에서 본다.
    /// 칸은 2m이고 이동 속도는 초당 2m라서 1초가 1칸이다.
    /// 대사 속 미터 수가 목적지 칸과 어긋나면 실제 클리어가 되는 칸 수로 맞춘다.
    /// </summary>
    public static class DemoScenarioCatalog
    {
        public const int Count = 10;

        static readonly string[] Titles =
        {
            "SCENARIO 01 이어하기",
            "SCENARIO 02 초록 낙하",
            "SCENARIO 03 2배속",
            "SCENARIO 04 스테이지 초기화",
            "SCENARIO 05 4배속 초록 이동",
            "SCENARIO 06 빨강 벽 파괴",
            "SCENARIO 07 초록 우회",
            "SCENARIO 08 파랑·빨강",
            "SCENARIO 09 초록 도착",
            "SCENARIO 10 종료"
        };

        static readonly string[] Lines =
        {
            "전에 하던거 이어서 진행할레 오버",
            "초록 뒤로 돌아서 앞으로 갔다가 왼쪽으로 돌아서 앞으로 쭉 가 오버",
            "배속 2배로 변경 오버",
            "아 다시 오버",
            "초록 뒤로 돌아서 앞으로 갔다가 왼쪽으로 돌아서 떨어지기 전까지만 직진해. 그리고 게임 진행 속도 4배로 바꿔줘 오버",
            "파랑은 왼쪽으로 돌아서 앞으로 가..지말고 그냥 가만히 있어 그리고 빨강만 앞으로 6칸 이동 아 가다가 빨간 벽 보이면 부수고 이동해 오버",
            "초록 앞으로 2미터 갔다가 우회전해서 2미터 더 직전 오버",
            "파랑이랑 빨강 동시에 움직여. 파랑은 왼쪽으로 돌아서 앞으로 최대한 가고, 빨강은 뒤로 돌아서 앞으로 가다가 왼쪽으로 돌아 끝까지 가. 파랑은 이어서 왼쪽으로 돌아 벽 부수고 앞으로 더 가 오버",
            "초록 뒤로 돌아서 앞으로 3미터 이동 오버",
            "게임 그만할레"
        };

        public static string Title(int index)
        {
            return index >= 0 && index < Titles.Length ? Titles[index] : "없음";
        }

        public static string Line(int index)
        {
            return index >= 0 && index < Lines.Length ? Lines[index] : string.Empty;
        }
    }

    public sealed class DemoScenarioPlayer
    {
        const float CellSeconds = 1f;
        const float PositionTolerance = 1.15f;
        const float CommandTimeout = 45f;

        readonly PuzzleSession _session;
        readonly MapFlow _flow;
        readonly DevCommandConsole _console;
        readonly DemoHudView _hud;

        public string ActiveCommand { get; private set; } = string.Empty;
        public string LastError { get; private set; } = string.Empty;

        public DemoScenarioPlayer(PuzzleSession session, MapFlow flow, DevCommandConsole console, DemoHudView hud)
        {
            _session = session;
            _flow = flow;
            _console = console;
            _hud = hud;
        }

        public IEnumerator Play(int index)
        {
            ActiveCommand = DemoScenarioCatalog.Title(index);
            switch (index)
            {
                case 1:
                    yield return BeginCommands(FallGreen(), "초록 이동 시작");
                    _hud.ArmFailureWatch(GreenHasFallen);
                    break;
                case 2:
                    _console.SetSpeed(2f);
                    ActiveCommand = "이동 중 2x";
                    break;
                case 3:
                    ActiveCommand = "RestartAttempt";
                    float deadline = Time.unscaledTime + 20f;
                    while (!_hud.FailurePresented && Time.unscaledTime < deadline)
                    {
                        yield return null;
                    }

                    yield return _hud.DismissFailed();
                    _flow.ResumePlayingAfterDemoReset();
                    yield return null;
                    break;
                case 4:
                    _console.SetSpeed(4f);
                    ActiveCommand = "4x 후 초록 H7 정지";
                    yield return Commands(ParkGreen(), ActiveCommand);
                    Expect(Robot(RobotColor.Green), 14f, 12f, "초록이 H7에 멈추지 않았다");
                    break;
                case 5:
                    yield return Commands(BreakRedWall(), "빨강 C2에서 공격 후 C7");
                    Expect(Robot(RobotColor.Red), 4f, 12f, "빨강이 C7에 도착하지 않았다");
                    ExpectWall("Wall_C6", true, "빨간 벽이 파괴되지 않았다");
                    ExpectStill(RobotColor.Blue, 22f, 12f, "파랑 로봇이 움직였다");
                    ExpectStill(RobotColor.Green, 14f, 12f, "초록 로봇이 움직였다");
                    break;
                case 6:
                    yield return WaitBridgeRaised();
                    yield return Commands(DetourGreen(), "초록 다리를 건너 J5");
                    Expect(Robot(RobotColor.Green), 18f, 8f, "초록이 J5 버튼에 도착하지 않았다");
                    break;
                case 7:
                    yield return PlayCompound();
                    Expect(Robot(RobotColor.Red), 22f, 2f, "빨강이 L2에 도착하지 않았다");
                    Expect(Robot(RobotColor.Blue), 0f, 2f, "파랑이 A2에 도착하지 않았다");
                    Expect(Robot(RobotColor.Green), 18f, 8f, "초록이 J5를 벗어났다");
                    ExpectWall("Wall_H4", true, "파란 벽이 파괴되지 않았다");
                    break;
                case 8:
                    yield return Commands(FinishGreen(), "초록 J8");
                    Expect(Robot(RobotColor.Green), 18f, 14f, "초록이 J8에 도착하지 않았다");
                    yield return WaitUntil(() => _flow.IsCleared, 3f, "세 목적지가 동시에 점유되지 않았다\n" + Dump());
                    if (_flow.IsCleared)
                    {
                        yield return _hud.ShowClear();
                    }

                    break;
                case 9:
                    ActiveCommand = "SESSION ENDED";
                    yield return _hud.ShowEnded();
                    break;
            }
        }

        IEnumerator BeginCommands(List<GameCommand> commands, string label)
        {
            ActiveCommand = label;
            _session.Submit(commands, true);
            yield return null;
        }

        IEnumerator Commands(List<GameCommand> commands, string label)
        {
            ActiveCommand = label;
            _session.Submit(commands, true);
            yield return null;
            float deadline = Time.unscaledTime + CommandTimeout;
            int calmFrames = 0;
            while (Time.unscaledTime < deadline)
            {
                if (!_session.IsRunning && !AnyBusy())
                {
                    calmFrames++;
                    if (calmFrames > 4)
                    {
                        yield break;
                    }
                }
                else
                {
                    calmFrames = 0;
                }

                yield return null;
            }

            Fail(label + " 시간 초과\n" + Dump());
        }

        IEnumerator WaitBridgeRaised()
        {
            MotionPlatform bridge = null;
            MotionPlatform[] platforms = Object.FindObjectsByType<MotionPlatform>(FindObjectsSortMode.None);
            for (int i = 0; i < platforms.Length; i++)
            {
                if (platforms[i] != null && platforms[i].name.Contains("I7"))
                {
                    bridge = platforms[i];
                    break;
                }
            }

            float deadline = Time.unscaledTime + 5f;
            while (bridge != null && bridge.transform.position.y < -1.6f && Time.unscaledTime < deadline)
            {
                yield return null;
            }
        }

        IEnumerator WaitUntil(System.Func<bool> ready, float seconds, string error)
        {
            float deadline = Time.unscaledTime + seconds;
            while (Time.unscaledTime < deadline)
            {
                if (ready())
                {
                    yield break;
                }

                yield return null;
            }

            if (!ready())
            {
                Fail(error);
            }
        }

        static List<GameCommand> FallGreen()
        {
            return new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Green),
                GameCommand.Rotate(RelativeDirection.Left, 180f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds),
                GameCommand.Rotate(RelativeDirection.Left, 90f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 6f)
            };
        }

        static List<GameCommand> ParkGreen()
        {
            return new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Green),
                GameCommand.Rotate(RelativeDirection.Left, 180f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds),
                GameCommand.Rotate(RelativeDirection.Left, 90f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 5f)
            };
        }

        static List<GameCommand> BreakRedWall()
        {
            return new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Red),
                GameCommand.Move(RelativeDirection.Front, CellSeconds),
                GameCommand.Interact(),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 5f)
            };
        }

        static List<GameCommand> DetourGreen()
        {
            // 대사 2미터는 1칸이다. 1칸만 가면 내려가 있는 I7 다리 위에서 우회전해 구멍으로 떨어진다.
            // 다리가 올라온 뒤 2칸을 가 J7에 서고, 남쪽으로 2칸을 가 초록 버튼 J5에 선다.
            return new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Green),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 2f),
                GameCommand.Rotate(RelativeDirection.Right, 90f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 2f)
            };
        }

        IEnumerator PlayCompound()
        {
            // 둘 다 바로 돈 다음 걷는다. 빨강이 C7을 비우면 I7 다리가 내려가므로,
            // 파랑이 다리를 지날 때까지만 시연용으로 다리를 붙잡아 둔다.
            ActiveCommand = "파랑·빨강 동시 이동";
            const int runId = 7107;
            const float bridgeClearX = 14.2f;
            RobotAgent blue = Robot(RobotColor.Blue);
            RobotAgent red = Robot(RobotColor.Red);
            if (blue == null || red == null)
            {
                Fail("파랑 또는 빨강 로봇이 없다");
                yield break;
            }

            MotionPlatform bridge = FindBridge("I7");
            bool bridgePinned = false;
            if (bridge != null)
            {
                bridge.SetHeld(_session, true);
                bridgePinned = true;
            }

            _session.NoteInput();
            blue.BeginRun(runId);
            red.BeginRun(runId);
            blue.BeginRotate(RelativeDirection.Left, 90f, runId);
            red.BeginRotate(RelativeDirection.Left, 180f, runId);

            int bluePhase = 0;
            int blueSub = 0;
            int redPhase = 0;
            float deadline = Time.unscaledTime + 45f;
            while (Time.unscaledTime < deadline && (bluePhase < 3 || redPhase < 5))
            {
                if (blue.IsDead || red.IsDead)
                {
                    ReleaseBridge(bridge, _session, ref bridgePinned);
                    Fail("동시 이동 중 로봇이 쓰러졌다\n" + Dump());
                    yield break;
                }

                if (bridgePinned && blue.transform.position.x <= bridgeClearX)
                {
                    ReleaseBridge(bridge, _session, ref bridgePinned);
                }

                if (bluePhase == 0 && !blue.IsBusy)
                {
                    blue.BeginMove(RelativeDirection.Front, CellSeconds * 8f, runId);
                    bluePhase = 1;
                }
                else if (bluePhase == 1 && !blue.IsBusy)
                {
                    blue.BeginMove(RelativeDirection.Front, CellSeconds, runId);
                    bluePhase = 2;
                    blueSub = 0;
                }
                else if (bluePhase == 2 && !blue.IsBusy)
                {
                    switch (blueSub)
                    {
                        case 0:
                            blue.BeginRotate(RelativeDirection.Left, 90f, runId);
                            blueSub = 1;
                            break;
                        case 1:
                            blue.BeginMove(RelativeDirection.Front, CellSeconds * 5f, runId);
                            blueSub = 2;
                            break;
                        case 2:
                            blue.BeginRotate(RelativeDirection.Right, 90f, runId);
                            blueSub = 3;
                            break;
                        case 3:
                            blue.Attack();
                            blue.BeginMove(RelativeDirection.Front, CellSeconds * 2f, runId);
                            blueSub = 4;
                            break;
                        default:
                            bluePhase = 3;
                            break;
                    }
                }

                if (redPhase == 0 && !red.IsBusy)
                {
                    Debug.Log("[VoiceLinkDemo] 빨강 출발. 파랑 이동 중=" + blue.IsBusy + " x=" + blue.transform.position.x.ToString("0.00"));
                    red.BeginMove(RelativeDirection.Front, CellSeconds * 5f, runId);
                    redPhase = 2;
                }
                else if (redPhase == 2 && !red.IsBusy)
                {
                    red.BeginRotate(RelativeDirection.Left, 90f, runId);
                    redPhase = 3;
                }
                else if (redPhase == 3 && !red.IsBusy)
                {
                    red.BeginMove(RelativeDirection.Front, CellSeconds * 9f, runId);
                    redPhase = 4;
                }
                else if (redPhase == 4 && !red.IsBusy)
                {
                    redPhase = 5;
                }

                yield return null;
            }

            ReleaseBridge(bridge, _session, ref bridgePinned);
            if (bluePhase < 3 || redPhase < 5)
            {
                Fail("동시 이동 시간 초과\n" + Dump());
            }
        }

        static MotionPlatform FindBridge(string token)
        {
            MotionPlatform[] platforms = UnityEngine.Object.FindObjectsByType<MotionPlatform>(FindObjectsSortMode.None);
            for (int i = 0; i < platforms.Length; i++)
            {
                if (platforms[i] != null && platforms[i].name.Contains(token))
                {
                    return platforms[i];
                }
            }

            return null;
        }

        static void ReleaseBridge(MotionPlatform bridge, UnityEngine.Object source, ref bool pinned)
        {
            if (!pinned || bridge == null)
            {
                pinned = false;
                return;
            }

            bridge.SetHeld(source, false);
            pinned = false;
        }

        static List<GameCommand> FinishGreen()
        {
            // J5에서 J8까지는 3칸, 6m다. 대사 3미터는 목표 칸에 닿지 않는다.
            return new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Green),
                GameCommand.Rotate(RelativeDirection.Left, 180f),
                GameCommand.Move(RelativeDirection.Front, CellSeconds * 3f)
            };
        }

        bool GreenHasFallen()
        {
            RobotAgent green = Robot(RobotColor.Green);
            return green != null && green.IsDead;
        }

        bool AnyBusy()
        {
            IReadOnlyList<RobotAgent> robots = _session.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                if (robots[i] != null && robots[i].IsBusy)
                {
                    return true;
                }
            }

            return false;
        }

        RobotAgent Robot(RobotColor color)
        {
            IReadOnlyList<RobotAgent> robots = _session.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                RobotAgent robot = robots[i];
                if (robot != null && robot.Color == color)
                {
                    return robot;
                }
            }

            return null;
        }

        void Expect(RobotAgent robot, float x, float z, string error)
        {
            if (robot == null)
            {
                Fail(error);
                return;
            }

            Vector3 position = robot.transform.position;
            if (position.y < -1.2f || Mathf.Abs(position.x - x) > PositionTolerance || Mathf.Abs(position.z - z) > PositionTolerance)
            {
                Fail(error + " 실제 (" + position.x.ToString("0.00") + ", " + position.y.ToString("0.00") + ", " + position.z.ToString("0.00") + ")");
            }
        }

        void ExpectStill(RobotColor color, float x, float z, string error)
        {
            Expect(Robot(color), x, z, error);
        }

        void ExpectWall(string name, bool broken, string error)
        {
            BreakableWall[] walls = Object.FindObjectsByType<BreakableWall>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < walls.Length; i++)
            {
                if (walls[i] != null && walls[i].name == name)
                {
                    if (walls[i].IsBroken != broken)
                    {
                        Fail(error);
                    }

                    return;
                }
            }

            Fail(error + " 벽을 찾지 못했다");
        }

        void Fail(string error)
        {
            LastError = error;
            Debug.LogError("[VoiceLinkDemo] " + error);
        }

        string Dump()
        {
            StringBuilder builder = new StringBuilder();
            IReadOnlyList<RobotAgent> robots = _session.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                RobotAgent robot = robots[i];
                if (robot == null)
                {
                    continue;
                }

                Vector3 position = robot.transform.position;
                builder.Append(robot.name);
                builder.Append(" (");
                builder.Append(position.x.ToString("0.00"));
                builder.Append(", ");
                builder.Append(position.y.ToString("0.00"));
                builder.Append(", ");
                builder.Append(position.z.ToString("0.00"));
                builder.Append(") dead=");
                builder.Append(robot.IsDead);
                builder.Append('\n');
            }

            return builder.ToString();
        }
    }
}

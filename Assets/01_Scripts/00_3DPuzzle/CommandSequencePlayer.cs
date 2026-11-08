using System.Collections.Generic;

namespace Puzzle3D
{
    public sealed class CommandSequencePlayer
    {
        readonly PuzzleSession _session;
        IReadOnlyList<GameCommand> _commands;
        int _index;
        int _runId;
        RobotAgent _busyRobot;

        public CommandSequencePlayer(PuzzleSession session)
        {
            _session = session;
        }

        public bool IsRunning { get; private set; }
        public int RunId => _runId;

        public void Replace(IReadOnlyList<GameCommand> commands)
        {
            BeginRun();
            _commands = commands;
            _index = 0;
            _busyRobot = null;
            IsRunning = commands != null && commands.Count > 0;
            Tick();
        }

        public void Cancel()
        {
            BeginRun();
            _commands = null;
            _index = 0;
            _busyRobot = null;
            IsRunning = false;
        }

        public void Tick()
        {
            if (!IsRunning || _commands == null)
            {
                return;
            }

            if (_busyRobot != null && _busyRobot.IsBusy && _busyRobot.ActiveRunId == _runId)
            {
                return;
            }

            while (_index < _commands.Count)
            {
                GameCommand command = _commands[_index];
                _index++;
                if (Start(command))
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

        bool Start(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.Select:
                    _session.Select(command.Color);
                    return false;
                case GameCommandKind.Move:
                    if (_session.Selected == null)
                    {
                        return false;
                    }

                    _session.Selected.BeginMove(command.Direction, command.Amount, _runId);
                    _busyRobot = _session.Selected;
                    return true;
                case GameCommandKind.Rotate:
                    if (_session.Selected == null)
                    {
                        return false;
                    }

                    _session.Selected.BeginRotate(command.Direction, command.Amount, _runId);
                    _busyRobot = _session.Selected;
                    return true;
                case GameCommandKind.Interact:
                    if (_session.Selected != null)
                    {
                        _session.Selected.Attack();
                    }

                    return false;
                case GameCommandKind.IgnoredRotate:
                    return false;
                case GameCommandKind.ResetGame:
                    _session.ResetFromCommand();
                    return false;
                case GameCommandKind.ExitGame:
                    _session.ExitFromCommand();
                    return false;
                default:
                    return false;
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
    }
}

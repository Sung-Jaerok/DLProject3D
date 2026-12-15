using System;
using System.Collections.Generic;
using System.Globalization;

namespace Puzzle3D
{
    public struct ModelCall
    {
        public string Name;
        public string Id;
        public string Direction;
        public float Amount;
    }

    public sealed class ModelTranscript
    {
        public bool Usable;
        public bool LowConfidence;
        public bool Truncated;
        public string Error;
        public ModelCall[] Calls = Array.Empty<ModelCall>();
    }

    public sealed class RuleParseResult
    {
        public bool Success;
        public bool PreferRules;
        public string Error = string.Empty;
        public List<GameCommand> Commands = new List<GameCommand>();
    }

    public sealed class HybridParseResult
    {
        public bool Accepted;
        public string Status = string.Empty;
        public CommandOrigin Origin;
        public List<GameCommand> Commands = new List<GameCommand>();
    }

    public static class RuleBasedCommandParser
    {
        enum Tok
        {
            Color,
            Direction,
            Number,
            Cell,
            Meter,
            Second,
            Times,
            Move,
            RotLeft,
            RotRight,
            RotBack,
            Edge,
            Blocked,
            Attack,
            Stop,
            Negate,
            Parallel,
            Sequential,
            Speed,
            Wait,
            Start,
            Continue,
            Reset,
            Exit,
            Tutorial,
            Advance,
            EndTurn,
            Undo,
            Clear
        }

        readonly struct Lexeme
        {
            public Lexeme(string text, Tok kind, int data, bool number)
            {
                Text = text;
                Kind = kind;
                Data = data;
                Number = number;
            }

            public string Text { get; }
            public Tok Kind { get; }
            public int Data { get; }
            public bool Number { get; }
        }

        struct Token
        {
            public Tok Kind;
            public float Value;
        }

        struct Draft
        {
            public bool Rotated;
            public RelativeDirection RotateDirection;
            public float Degrees;
            public bool MoveVerb;
            public bool DirectionSet;
            public RelativeDirection MoveDirection;
            public bool HasNumber;
            public float Number;
            public int Unit;
            public bool Edge;
            public bool Blocked;
            public bool Attack;
            public bool Stop;
            public bool Negate;
            public bool Wait;
        }

        const int UnitNone = 0;
        const int UnitCell = 1;
        const int UnitMeter = 2;
        const int UnitSecond = 3;

        static readonly string[] Suffixes =
        {
            "하면서", "이랑", "하고", "해서", "해줘", "주세요", "까지", "으로", "에서", "면서",
            "해", "하", "고", "서", "은", "는", "을", "를", "의", "로", "에",
            "와", "과", "도", "만", "좀", "요", "며", "랑"
        };

        static readonly string[] Units = { "칸", "미터", "초", "배속", "배", "m" };

        static readonly Lexeme[] Lexicon = BuildLexicon();

        public static RuleParseResult Parse(string text)
        {
            var result = new RuleParseResult();
            string normalized = Normalize(text);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                result.Error = "실행 유지";
                return result;
            }

            List<Token> tokens = Lex(normalized);
            return Interpret(tokens);
        }

        static RuleParseResult Interpret(List<Token> tokens)
        {
            var result = new RuleParseResult();
            bool parallel = false;
            for (int i = 0; i < tokens.Count; i++)
            {
                if (tokens[i].Kind == Tok.Parallel)
                {
                    parallel = true;
                    break;
                }
            }

            var lanes = new List<LanePlan>();
            Draft draft = default;
            RobotColor? subject = null;
            RobotColor? lastSelect = null;
            bool speedArmed = false;
            bool failed = false;

            void Fail(string error)
            {
                failed = true;
                result.Error = error;
            }

            void Commit()
            {
                if (failed)
                {
                    draft = default;
                    return;
                }

                List<GameCommand> built = BuildDraft(ref draft, ref speedArmed, subject, Fail);
                draft = default;
                if (failed || built.Count == 0)
                {
                    return;
                }

                if (parallel)
                {
                    if (!subject.HasValue)
                    {
                        Fail("병렬 명령에 로봇이 없습니다");
                        return;
                    }

                    Lane(lanes, subject.Value).Commands.AddRange(built);
                    return;
                }

                if (subject.HasValue && subject != lastSelect)
                {
                    result.Commands.Add(Stamp(GameCommand.Select(subject.Value)));
                    lastSelect = subject;
                }

                result.Commands.AddRange(built);
            }

            for (int i = 0; i < tokens.Count; i++)
            {
                if (failed)
                {
                    break;
                }

                Token token = tokens[i];
                switch (token.Kind)
                {
                    case Tok.Color:
                        Commit();
                        subject = (RobotColor)(int)token.Value;
                        break;
                    case Tok.Sequential:
                        Commit();
                        break;
                    case Tok.Parallel:
                        break;
                    case Tok.Direction:
                        draft.DirectionSet = true;
                        draft.MoveDirection = (RelativeDirection)(int)token.Value;
                        break;
                    case Tok.Number:
                        draft.HasNumber = true;
                        draft.Number = token.Value;
                        break;
                    case Tok.Cell:
                        draft.Unit = UnitCell;
                        break;
                    case Tok.Meter:
                        draft.Unit = UnitMeter;
                        break;
                    case Tok.Second:
                        draft.Unit = UnitSecond;
                        break;
                    case Tok.Times:
                        EmitSpeed(ref draft, ref speedArmed, result, Fail);
                        break;
                    case Tok.Speed:
                        speedArmed = true;
                        if (draft.HasNumber)
                        {
                            EmitSpeed(ref draft, ref speedArmed, result, Fail);
                        }

                        break;
                    case Tok.Move:
                        draft.MoveVerb = true;
                        break;
                    case Tok.RotLeft:
                        draft.Rotated = true;
                        draft.RotateDirection = RelativeDirection.Left;
                        draft.Degrees = CommandUnits.DefaultRotateDegrees;
                        break;
                    case Tok.RotRight:
                        draft.Rotated = true;
                        draft.RotateDirection = RelativeDirection.Right;
                        draft.Degrees = CommandUnits.DefaultRotateDegrees;
                        break;
                    case Tok.RotBack:
                        draft.Rotated = true;
                        draft.RotateDirection = RelativeDirection.Left;
                        draft.Degrees = 180f;
                        break;
                    case Tok.Edge:
                        draft.Edge = true;
                        break;
                    case Tok.Blocked:
                        draft.Blocked = true;
                        break;
                    case Tok.Attack:
                        draft.Attack = true;
                        break;
                    case Tok.Stop:
                        draft.Stop = true;
                        break;
                    case Tok.Negate:
                        draft.Negate = true;
                        break;
                    case Tok.Wait:
                        draft.Wait = true;
                        break;
                    case Tok.Start:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.StartGame()));
                        break;
                    case Tok.Continue:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.ContinueGame()));
                        break;
                    case Tok.Reset:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.ResetGame()));
                        break;
                    case Tok.Exit:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.ExitGame()));
                        break;
                    case Tok.Tutorial:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.Tutorial()));
                        break;
                    case Tok.Advance:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.AdvanceStage()));
                        break;
                    case Tok.EndTurn:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.EndTurn()));
                        break;
                    case Tok.Undo:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.UndoLast()));
                        break;
                    case Tok.Clear:
                        Commit();
                        result.Commands.Add(Stamp(GameCommand.ClearQueue()));
                        break;
                }
            }

            if (!failed)
            {
                Commit();
            }

            if (!failed && speedArmed)
            {
                Fail("배속 값이 없습니다");
            }

            if (failed)
            {
                result.Success = false;
                result.Commands.Clear();
                return result;
            }

            if (parallel && lanes.Count > 0)
            {
                result.Commands.Add(Stamp(GameCommand.ParallelBegin()));
                for (int i = 0; i < lanes.Count; i++)
                {
                    LanePlan lane = lanes[i];
                    if (lane.Commands.Count == 0)
                    {
                        continue;
                    }

                    result.Commands.Add(Stamp(GameCommand.Select(lane.Color)));
                    result.Commands.AddRange(lane.Commands);
                }

                result.Commands.Add(Stamp(GameCommand.ParallelEnd()));
            }

            result.Success = result.Commands.Count > 0;
            result.PreferRules = result.Success && (parallel || HasExtended(result.Commands));
            if (!result.Success)
            {
                result.Error = "실행 유지";
            }

            return result;
        }

        static void EmitSpeed(ref Draft draft, ref bool speedArmed, RuleParseResult result, Action<string> fail)
        {
            if (!draft.HasNumber)
            {
                fail("배속 값이 없습니다");
                return;
            }

            result.Commands.Add(Stamp(GameCommand.SetSpeed(draft.Number)));
            draft.HasNumber = false;
            draft.Number = 0f;
            speedArmed = false;
        }

        static List<GameCommand> BuildDraft(ref Draft draft, ref bool speedArmed, RobotColor? subject, Action<string> fail)
        {
            var built = new List<GameCommand>();
            if (speedArmed && draft.HasNumber)
            {
                built.Add(Stamp(GameCommand.SetSpeed(draft.Number)));
                draft.HasNumber = false;
                speedArmed = false;
            }

            if (draft.Negate)
            {
                if (draft.Stop)
                {
                    built.Add(Stamp(subject.HasValue ? GameCommand.Stop(subject.Value) : GameCommand.StopSelected()));
                }

                return built;
            }

            bool wantsMove = draft.Edge || draft.Blocked
                || (draft.DirectionSet && (draft.HasNumber || draft.Unit != UnitNone))
                || (draft.MoveVerb && (draft.DirectionSet || draft.HasNumber || draft.Unit != UnitNone));
            if (draft.Stop)
            {
                built.Add(Stamp(subject.HasValue ? GameCommand.Stop(subject.Value) : GameCommand.StopSelected()));
            }

            if (draft.Rotated)
            {
                built.Add(Stamp(GameCommand.Rotate(draft.RotateDirection, draft.Degrees)));
            }

            if (draft.Wait && !wantsMove)
            {
                float seconds = draft.HasNumber ? draft.Number : 1f;
                if (draft.Unit == UnitCell)
                {
                    seconds = CommandUnits.CellsToSeconds(seconds);
                }

                built.Add(Stamp(GameCommand.Wait(seconds)));
            }
            else if (draft.Edge)
            {
                built.Add(Stamp(GameCommand.MoveUntilEdge(draft.DirectionSet ? draft.MoveDirection : RelativeDirection.Front)));
            }
            else if (draft.Blocked)
            {
                built.Add(Stamp(GameCommand.MoveUntilBlocked(draft.DirectionSet ? draft.MoveDirection : RelativeDirection.Front)));
            }
            else if (draft.Attack && wantsMove)
            {
                built.Add(Stamp(GameCommand.MoveWithAttack(
                    draft.DirectionSet ? draft.MoveDirection : RelativeDirection.Front,
                    AttackCells(draft))));
            }
            else if (wantsMove)
            {
                built.Add(Stamp(GameCommand.Move(
                    draft.DirectionSet ? draft.MoveDirection : RelativeDirection.Front,
                    SpokenMoveSeconds(draft))));
            }
            else if (draft.Attack)
            {
                built.Add(Stamp(GameCommand.Interact()));
            }

            return built;
        }

        static float SpokenMoveSeconds(Draft draft)
        {
            float number = draft.HasNumber ? draft.Number : CommandUnits.DefaultMoveSeconds;
            switch (draft.Unit)
            {
                case UnitCell:
                    return CommandUnits.CellsToSeconds(number);
                case UnitMeter:
                    return CommandUnits.MetersToSeconds(number);
                default:
                    return number;
            }
        }

        static float AttackCells(Draft draft)
        {
            float number = draft.HasNumber ? draft.Number : 1f;
            switch (draft.Unit)
            {
                case UnitMeter:
                    return CommandUnits.MetersToCells(number);
                case UnitSecond:
                    return CommandUnits.SecondsToCells(number);
                default:
                    return number;
            }
        }

        static LanePlan Lane(List<LanePlan> lanes, RobotColor color)
        {
            for (int i = 0; i < lanes.Count; i++)
            {
                if (lanes[i].Color == color)
                {
                    return lanes[i];
                }
            }

            var created = new LanePlan { Color = color };
            lanes.Add(created);
            return created;
        }

        static GameCommand Stamp(GameCommand command)
        {
            return command.WithOrigin(CommandOrigin.Rule);
        }

        static bool HasExtended(List<GameCommand> commands)
        {
            for (int i = 0; i < commands.Count; i++)
            {
                switch (commands[i].Kind)
                {
                    case GameCommandKind.Select:
                    case GameCommandKind.Move:
                    case GameCommandKind.Rotate:
                    case GameCommandKind.Interact:
                    case GameCommandKind.IgnoredRotate:
                        break;
                    default:
                        return true;
                }
            }

            return false;
        }

        static List<Token> Lex(string text)
        {
            var tokens = new List<Token>();
            int index = 0;
            while (index < text.Length)
            {
                if (char.IsWhiteSpace(text[index]))
                {
                    index++;
                    continue;
                }

                if (TryLexeme(text, index, out Lexeme lexeme, out int end))
                {
                    if (lexeme.Kind == Tok.Color && LookaheadWall(text, end))
                    {
                        index = SkipWall(text, end);
                        continue;
                    }

                    tokens.Add(new Token { Kind = lexeme.Kind, Value = lexeme.Data });
                    index = end;
                    continue;
                }

                if (char.IsDigit(text[index]) || text[index] == '.')
                {
                    int start = index;
                    index++;
                    while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.'))
                    {
                        index++;
                    }

                    if (float.TryParse(text.Substring(start, index - start), NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
                    {
                        tokens.Add(new Token { Kind = Tok.Number, Value = number });
                    }

                    continue;
                }

                index++;
            }

            return tokens;
        }

        static bool TryLexeme(string text, int index, out Lexeme lexeme, out int end)
        {
            for (int i = 0; i < Lexicon.Length; i++)
            {
                Lexeme candidate = Lexicon[i];
                if (!Begins(text, index, candidate.Text))
                {
                    continue;
                }

                int after = index + candidate.Text.Length;
                if (!CanEnd(text, after, candidate.Number))
                {
                    continue;
                }

                lexeme = candidate;
                end = ConsumeSuffix(text, after);
                return true;
            }

            lexeme = default;
            end = index;
            return false;
        }

        static bool CanEnd(string text, int end, bool number)
        {
            if (end >= text.Length || char.IsWhiteSpace(text[end]))
            {
                return true;
            }

            if (StartsWithAny(text, end, Suffixes))
            {
                return true;
            }

            return number && StartsWithAny(text, end, Units);
        }

        static int ConsumeSuffix(string text, int index)
        {
            int guard = 0;
            while (guard < 3 && index < text.Length)
            {
                int taken = Take(text, index, Suffixes);
                if (taken == 0)
                {
                    break;
                }

                index += taken;
                guard++;
            }

            return index;
        }

        static bool LookaheadWall(string text, int index)
        {
            int cursor = index;
            while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
            {
                cursor++;
            }

            return Begins(text, cursor, "벽");
        }

        static int SkipWall(string text, int index)
        {
            int cursor = index;
            while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
            {
                cursor++;
            }

            if (Begins(text, cursor, "벽"))
            {
                cursor += 1;
            }

            return ConsumeSuffix(text, cursor);
        }

        static bool StartsWithAny(string text, int index, string[] words)
        {
            return Take(text, index, words) > 0;
        }

        static bool Begins(string text, int index, string word)
        {
            if (word == null || index < 0 || index + word.Length > text.Length)
            {
                return false;
            }

            for (int i = 0; i < word.Length; i++)
            {
                if (text[index + i] != word[i])
                {
                    return false;
                }
            }

            return true;
        }

        static int Take(string text, int index, string[] words)
        {
            for (int i = 0; i < words.Length; i++)
            {
                if (Begins(text, index, words[i]))
                {
                    return words[i].Length;
                }
            }

            return 0;
        }

        static Lexeme[] BuildLexicon()
        {
            var list = new List<Lexeme>
            {
                Word("떨어지기 직전", Tok.Edge, 0),
                Word("떨어지기 전", Tok.Edge, 0),
                Word("떨어질 직전", Tok.Edge, 0),
                Word("낭떠러지", Tok.Edge, 0),
                Word("가장자리", Tok.Edge, 0),
                Word("직전까지", Tok.Edge, 0),
                Word("직전", Tok.Edge, 0),
                Word("막힐 때까지", Tok.Blocked, 0),
                Word("막히기 직전", Tok.Blocked, 0),
                Word("부딪히기 전", Tok.Blocked, 0),
                Word("갈 수 있는 곳까지", Tok.Blocked, 0),
                Word("갈 수 있는 데까지", Tok.Blocked, 0),
                Word("왼쪽으로 돌아", Tok.RotLeft, 0),
                Word("오른쪽으로 돌아", Tok.RotRight, 0),
                Word("뒤로 돌아", Tok.RotBack, 0),
                Word("반대로 돌아", Tok.RotBack, 0),
                Word("180도 회전", Tok.RotBack, 0),
                Word("180도", Tok.RotBack, 0),
                Word("뒤돌아", Tok.RotBack, 0),
                Word("좌회전", Tok.RotLeft, 0),
                Word("우회전", Tok.RotRight, 0),
                Word("하지 말고", Tok.Negate, 0),
                Word("가지 말고", Tok.Negate, 0),
                Word("하지 마", Tok.Stop, 0),
                Word("가만히", Tok.Stop, 0),
                Word("멈춰", Tok.Stop, 0),
                Word("멈추", Tok.Stop, 0),
                Word("정지", Tok.Stop, 0),
                Word("그만", Tok.Stop, 0),
                Word("말고", Tok.Negate, 0),
                Word("동시에", Tok.Parallel, 0),
                Word("함께", Tok.Parallel, 0),
                Word("같이", Tok.Parallel, 0),
                Word("그리고", Tok.Sequential, 0),
                Word("그러고", Tok.Sequential, 0),
                Word("갔다가", Tok.Sequential, 0),
                Word("한 뒤에", Tok.Sequential, 0),
                Word("한 다음", Tok.Sequential, 0),
                Word("이후에", Tok.Sequential, 0),
                Word("이후", Tok.Sequential, 0),
                Word("다음에", Tok.Sequential, 0),
                Word("다음 스테이지", Tok.Advance, 0),
                Word("다음 맵", Tok.Advance, 0),
                Word("다음 판", Tok.Advance, 0),
                Word("이어하기", Tok.Continue, 0),
                Word("이어 하기", Tok.Continue, 0),
                Word("계속하기", Tok.Continue, 0),
                Word("다시 시작", Tok.Reset, 0),
                Word("재시작", Tok.Reset, 0),
                Word("리셋", Tok.Reset, 0),
                Word("게임 종료", Tok.Exit, 0),
                Word("종료", Tok.Exit, 0),
                Word("튜토리얼", Tok.Tutorial, 0),
                Word("사용법", Tok.Tutorial, 0),
                Word("게임 시작", Tok.Start, 0),
                Word("시작해", Tok.Start, 0),
                Word("시작", Tok.Start, 0),
                Word("턴 종료", Tok.EndTurn, 0),
                Word("되돌려", Tok.Undo, 0),
                Word("언두", Tok.Undo, 0),
                Word("명령 취소", Tok.Clear, 0),
                Word("대기열", Tok.Clear, 0),
                Word("배속", Tok.Speed, 0),
                Word("속도", Tok.Speed, 0),
                Word("기다려", Tok.Wait, 0),
                Word("기다림", Tok.Wait, 0),
                Word("대기", Tok.Wait, 0),
                Word("이동", Tok.Move, 0),
                Word("움직", Tok.Move, 0),
                Word("공격", Tok.Attack, 0),
                Word("부숴", Tok.Attack, 0),
                Word("부수", Tok.Attack, 0),
                Word("깨뜨", Tok.Attack, 0),
                Word("빨간색", Tok.Color, (int)RobotColor.Red),
                Word("빨강이", Tok.Color, (int)RobotColor.Red),
                Word("빨강", Tok.Color, (int)RobotColor.Red),
                Word("빨간", Tok.Color, (int)RobotColor.Red),
                Word("적색", Tok.Color, (int)RobotColor.Red),
                Word("레드", Tok.Color, (int)RobotColor.Red),
                Word("초록색", Tok.Color, (int)RobotColor.Green),
                Word("초록이", Tok.Color, (int)RobotColor.Green),
                Word("초록", Tok.Color, (int)RobotColor.Green),
                Word("녹색", Tok.Color, (int)RobotColor.Green),
                Word("그린", Tok.Color, (int)RobotColor.Green),
                Word("파란색", Tok.Color, (int)RobotColor.Blue),
                Word("파랑이", Tok.Color, (int)RobotColor.Blue),
                Word("파랑", Tok.Color, (int)RobotColor.Blue),
                Word("파란", Tok.Color, (int)RobotColor.Blue),
                Word("청색", Tok.Color, (int)RobotColor.Blue),
                Word("블루", Tok.Color, (int)RobotColor.Blue),
                Word("앞으로", Tok.Direction, (int)RelativeDirection.Front),
                Word("앞쪽", Tok.Direction, (int)RelativeDirection.Front),
                Word("뒤로", Tok.Direction, (int)RelativeDirection.Back),
                Word("뒤쪽", Tok.Direction, (int)RelativeDirection.Back),
                Word("왼쪽으로", Tok.Direction, (int)RelativeDirection.Left),
                Word("왼쪽", Tok.Direction, (int)RelativeDirection.Left),
                Word("오른쪽으로", Tok.Direction, (int)RelativeDirection.Right),
                Word("오른쪽", Tok.Direction, (int)RelativeDirection.Right),
                Word("앞", Tok.Direction, (int)RelativeDirection.Front),
                Word("뒤", Tok.Direction, (int)RelativeDirection.Back),
                NumberWord("열", 10),
                NumberWord("아홉", 9),
                NumberWord("여덟", 8),
                NumberWord("일곱", 7),
                NumberWord("여섯", 6),
                NumberWord("다섯", 5),
                NumberWord("하나", 1),
                NumberWord("넷", 4),
                NumberWord("네", 4),
                NumberWord("셋", 3),
                NumberWord("세", 3),
                NumberWord("둘", 2),
                NumberWord("두", 2),
                NumberWord("한", 1),
                NumberWord("영", 0),
                Word("미터", Tok.Meter, 0),
                Word("칸", Tok.Cell, 0),
                Word("초", Tok.Second, 0),
                Word("배", Tok.Times, 0),
                Word("m", Tok.Meter, 0),
                Word("가", Tok.Move, 0)
            };

            list.Sort((left, right) => right.Text.Length.CompareTo(left.Text.Length));
            return list.ToArray();
        }

        static Lexeme Word(string text, Tok kind, int data)
        {
            return new Lexeme(text, kind, data, false);
        }

        static Lexeme NumberWord(string text, int value)
        {
            return new Lexeme(text, Tok.Number, value, true);
        }

        static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string form = text.Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant();
            form = form.Replace("오버", " ").Replace("over", " ");
            var builder = new System.Text.StringBuilder(form.Length);
            bool space = false;
            for (int i = 0; i < form.Length; i++)
            {
                char character = form[i];
                if (character == '\n' || character == '\r' || character == '\t'
                    || character == '.' || character == ',' || character == '!' || character == '?'
                    || character == '~' || character == '…' || character == '。' || character == '、')
                {
                    space = builder.Length > 0;
                    continue;
                }

                if (char.IsWhiteSpace(character))
                {
                    space = builder.Length > 0;
                    continue;
                }

                if (space)
                {
                    builder.Append(' ');
                    space = false;
                }

                builder.Append(character);
            }

            return builder.ToString();
        }
    }

    public static class HybridCommandParser
    {
        public static HybridParseResult Parse(string text, ModelTranscript model)
        {
            RuleParseResult rules = RuleBasedCommandParser.Parse(text);
            if (rules.PreferRules)
            {
                if (!rules.Success)
                {
                    return Reject(string.IsNullOrEmpty(rules.Error) ? "실행 유지" : rules.Error);
                }

                return Accept(rules.Commands, CommandOrigin.Rule);
            }

            if (model != null && model.Usable && model.Calls != null && model.Calls.Length > 0)
            {
                if (!TryConvert(model.Calls, out List<GameCommand> converted))
                {
                    if (rules.Success)
                    {
                        return Accept(rules.Commands, CommandOrigin.Rule);
                    }

                    return Reject("모델 명령을 변환하지 못했습니다");
                }

                return Accept(converted, CommandOrigin.Model);
            }

            if (model != null && model.LowConfidence && !rules.PreferRules)
            {
                return Reject("확신도 낮음");
            }

            if (model != null && model.Truncated && !rules.Success)
            {
                return Reject("명령 잘림");
            }

            if (model != null && !string.IsNullOrEmpty(model.Error) && !rules.Success)
            {
                return Reject("파싱 실패");
            }

            if (rules.Success)
            {
                return Accept(rules.Commands, CommandOrigin.Rule);
            }

            return Reject(string.IsNullOrEmpty(rules.Error) ? "실행 유지" : rules.Error);
        }

        public static bool TryConvert(ModelCall[] calls, out List<GameCommand> commands)
        {
            commands = new List<GameCommand>();
            if (calls == null || calls.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < calls.Length; i++)
            {
                ModelCall call = calls[i];
                switch (call.Name)
                {
                    case "Select":
                        if (!GameCommandText.TryParseColor(call.Id, out RobotColor color))
                        {
                            return false;
                        }

                        commands.Add(GameCommand.Select(color).WithOrigin(CommandOrigin.Model));
                        break;
                    case "Move":
                        if (!GameCommandText.TryParseDirection(call.Direction, out RelativeDirection moveDirection))
                        {
                            return false;
                        }

                        float seconds = call.Amount < 0 ? CommandUnits.DefaultMoveSeconds : call.Amount;
                        commands.Add(GameCommand.Move(moveDirection, seconds).WithOrigin(CommandOrigin.Model));
                        break;
                    case "Rotate":
                        if (!GameCommandText.TryParseDirection(call.Direction, out RelativeDirection rotateDirection))
                        {
                            return false;
                        }

                        if (rotateDirection == RelativeDirection.Front || rotateDirection == RelativeDirection.Back)
                        {
                            commands.Add(GameCommand.IgnoredRotate().WithOrigin(CommandOrigin.Model));
                            break;
                        }

                        float degrees = call.Amount < 0 ? CommandUnits.DefaultRotateDegrees : call.Amount;
                        commands.Add(GameCommand.Rotate(rotateDirection, degrees).WithOrigin(CommandOrigin.Model));
                        break;
                    case "Interact":
                        commands.Add(GameCommand.Interact().WithOrigin(CommandOrigin.Model));
                        break;
                    case "ResetGame":
                        commands.Add(GameCommand.ResetGame().WithOrigin(CommandOrigin.Model));
                        break;
                    case "ExitGame":
                        commands.Add(GameCommand.ExitGame().WithOrigin(CommandOrigin.Model));
                        break;
                    default:
                        return false;
                }
            }

            return commands.Count > 0;
        }

        static HybridParseResult Accept(List<GameCommand> commands, CommandOrigin origin)
        {
            return new HybridParseResult
            {
                Accepted = true,
                Origin = origin,
                Status = "실행 중",
                Commands = commands
            };
        }

        static HybridParseResult Reject(string status)
        {
            return new HybridParseResult
            {
                Accepted = false,
                Status = status,
                Commands = new List<GameCommand>()
            };
        }
    }
}

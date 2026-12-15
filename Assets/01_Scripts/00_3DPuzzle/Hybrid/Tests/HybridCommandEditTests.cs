using System.Collections.Generic;
using NUnit.Framework;

namespace Puzzle3D.Tests
{
    public sealed class HybridCommandEditTests
    {
        static readonly RobotColor[] All =
        {
            RobotColor.Red,
            RobotColor.Green,
            RobotColor.Blue
        };

        [Test]
        public void SpeedPhrasesBecomeSetSpeed()
        {
            ExpectRule("게임 진행 속도를 두 배로 변경해.", "SetSpeed(2)");
            ExpectRule("속도를 4배로 변경", "SetSpeed(4)");
            ExpectRule("2배속", "SetSpeed(2)");
            ExpectRule("네 배속", "SetSpeed(4)");
        }

        [Test]
        public void ConditionalMovesUseTheSpokenDirection()
        {
            ExpectRule("초록색 로봇은 앞으로 떨어지기 직전까지 이동해.", "Select(green) MoveUntilEdge(Front)");
            ExpectRule("그린은 앞으로 가장자리까지 가", "Select(green) MoveUntilEdge(Front)");
            ExpectRule("파란 로봇 왼쪽으로 막힐 때까지 이동", "Select(blue) MoveUntilBlocked(Left)");
            ExpectRule("빨강 뒤로 갈 수 있는 데까지 가", "Select(red) MoveUntilBlocked(Back)");
        }

        [Test]
        public void AttackWhileMovingKeepsDistanceInCells()
        {
            ExpectRule(
                "빨간색 로봇은 앞으로 여섯 칸 이동하면서 빨간 벽이 나오면 부숴.",
                "Select(red) MoveWithAttack(Front,6)");
            ExpectRule("레드 오른쪽으로 두 칸 가면서 공격해", "Select(red) MoveWithAttack(Right,2)");
        }

        [Test]
        public void ParallelSentenceBuildsOneGroupPerRobot()
        {
            const string text = "파랑이랑 빨강이 동시에 움직여. 파랑은 왼쪽으로 돌아서 앞으로 두 칸 이동하고, 빨강은 뒤돌아서 앞으로 세 칸 이동해.";
            ExpectRule(
                text,
                "ParallelBegin() Select(blue) Rotate(Left,90) Move(Front,2) Select(red) Rotate(Left,180) Move(Front,3) ParallelEnd()");
        }

        [Test]
        public void TurnsAndStopsFollowTheSubject()
        {
            ExpectRule("파랑 좌회전", "Select(blue) Rotate(Left,90)");
            ExpectRule("빨강 우회전해서 앞으로 한 칸 가", "Select(red) Rotate(Right,90) Move(Front,1)");
            ExpectRule("초록 180도 회전", "Select(green) Rotate(Left,180)");
            ExpectRule("파랑 가만히 있어", "Select(blue) Stop(blue)");
            ExpectRule("빨강 앞으로 가지 말고 멈춰", "Select(red) Stop(red)");
        }

        [Test]
        public void UnitsStayDistinctWhenTheTuningIsNotIdentity()
        {
            Assert.AreEqual(3f, CommandUnits.CellsToSeconds(3f));
            Assert.AreEqual(2f, CommandUnits.MetersToSeconds(4f));
            Assert.AreEqual(2f, CommandUnits.MetersToCells(4f));
            RuleParseResult cells = RuleBasedCommandParser.Parse("빨강 앞으로 두 칸 가");
            Assert.AreEqual("Select(red) Move(Front,2)", GameCommandText.FormatSequence(cells.Commands));
            RuleParseResult meters = RuleBasedCommandParser.Parse("빨강 앞으로 4미터 가");
            Assert.AreEqual("Select(red) Move(Front,2)", GameCommandText.FormatSequence(meters.Commands));
            RuleParseResult seconds = RuleBasedCommandParser.Parse("빨강 앞으로 2초 이동");
            Assert.AreEqual("Select(red) Move(Front,2)", GameCommandText.FormatSequence(seconds.Commands));
        }

        [Test]
        public void UndoLastRemovesThePreviousQueuedCommand()
        {
            var spoken = new List<GameCommand>
            {
                GameCommand.Select(RobotColor.Red),
                GameCommand.Move(RelativeDirection.Front, 2f),
                GameCommand.UndoLast(),
                GameCommand.EndTurn()
            };
            List<GameCommand> folded = CommandIntake.Fold(spoken, out int runningUndos, out bool endTurn);
            Assert.AreEqual(0, runningUndos);
            Assert.IsTrue(endTurn);
            Assert.AreEqual("Select(red)", GameCommandText.FormatSequence(folded));

            List<GameCommand> onlyUndo = CommandIntake.Fold(new[] { GameCommand.UndoLast() }, out runningUndos, out endTurn);
            Assert.AreEqual(1, runningUndos);
            Assert.IsFalse(endTurn);
            Assert.AreEqual(0, onlyUndo.Count);
        }

        [Test]
        public void ModelMoveAmountKeepsFractionalSeconds()
        {
            var calls = new[]
            {
                new ModelCall
                {
                    Name = "Move",
                    Direction = "Front",
                    Amount = 1.5f
                }
            };
            Assert.IsTrue(HybridCommandParser.TryConvert(calls, out List<GameCommand> commands));
            Assert.AreEqual(1.5f, commands[0].Amount, 0.001f);
            Assert.AreEqual(CommandOrigin.Model, commands[0].Origin);
        }

        [Test]
        public void SystemPhrasesDoNotBecomeRobotMotion()
        {
            ExpectRule("게임 시작해", "StartGame()");
            ExpectRule("이어하기", "ContinueGame()");
            ExpectRule("다시 시작해", "ResetGame()");
            ExpectRule("게임 종료해", "ExitGame()");
            ExpectRule("튜토리얼", "Tutorial()");
            ExpectRule("다음 스테이지", "AdvanceStage()");
            ExpectRule("2초 기다려", "Wait(2)");
        }

        [Test]
        public void UnknownAndBareOverDoNotInventCommands()
        {
            RuleParseResult chat = RuleBasedCommandParser.Parse("안녕하세요");
            Assert.IsFalse(chat.Success);
            RuleParseResult over = RuleBasedCommandParser.Parse("오버");
            Assert.IsFalse(over.Success);
            RuleParseResult missing = RuleBasedCommandParser.Parse("배속 변경해");
            Assert.IsFalse(missing.Success);
        }

        [Test]
        public void ModelWinsBasicCommandsAndRulesWinExtendedMeaning()
        {
            var model = new ModelTranscript
            {
                Usable = true,
                Calls = new[]
                {
                    Call("Select", "red", null, -1),
                    Call("Move", null, "Front", 2)
                }
            };
            HybridParseResult basic = HybridCommandParser.Parse("빨강 앞으로 2미터 가", model);
            Assert.IsTrue(basic.Accepted);
            Assert.AreEqual(CommandOrigin.Model, basic.Origin);
            Assert.AreEqual("Select(red) Move(Front,2)", GameCommandText.FormatSequence(basic.Commands));

            HybridParseResult extended = HybridCommandParser.Parse("초록색 로봇은 앞으로 떨어지기 직전까지 이동해.", model);
            Assert.IsTrue(extended.Accepted);
            Assert.AreEqual(CommandOrigin.Rule, extended.Origin);
            Assert.AreEqual("Select(green) MoveUntilEdge(Front)", GameCommandText.FormatSequence(extended.Commands));
        }

        [Test]
        public void LowConfidenceBasicCommandIsNotExecutedFromRules()
        {
            var model = new ModelTranscript
            {
                Usable = false,
                LowConfidence = true,
                Calls = new[] { Call("Move", null, "Front", 1) }
            };
            HybridParseResult result = HybridCommandParser.Parse("빨강 앞으로 한 칸 가", model);
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual("확신도 낮음", result.Status);
        }

        [Test]
        public void EmptyModelFallsBackToRulesForBasicSpeech()
        {
            var model = new ModelTranscript { Usable = false, Calls = System.Array.Empty<ModelCall>() };
            HybridParseResult result = HybridCommandParser.Parse("초록 앞으로 한 칸 이동", model);
            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(CommandOrigin.Rule, result.Origin);
            Assert.AreEqual("Select(green) Move(Front,1)", GameCommandText.FormatSequence(result.Commands));
        }

        [Test]
        public void CanonicalTextRoundTrips()
        {
            const string text = "Select(blue) Move(Front,2) Rotate(Left,90) Interact() SetSpeed(2) Stop(red) MoveUntilEdge(Front) ParallelBegin() ParallelEnd() Wait(1) ResetGame()";
            Assert.IsTrue(GameCommandText.TryParse("Select(blue) Move(Front,2) Rotate(Left,90) Interact() SetSpeed(2) Stop(red) MoveUntilEdge(Front) Wait(1) ResetGame()", out List<GameCommand> commands));
            Assert.AreEqual("Select(blue) Move(Front,2) Rotate(Left,90) Interact() SetSpeed(2) Stop(red) MoveUntilEdge(Front) Wait(1) ResetGame()", GameCommandText.FormatSequence(commands));
            Assert.IsFalse(GameCommandText.TryParse("Hop(Front)", out _));
            Assert.IsFalse(string.IsNullOrEmpty(text));
        }

        [Test]
        public void ValidatorRejectsBadBatchesWithoutPartialMeaning()
        {
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.SetSpeed(float.NaN)).Valid);
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.SetSpeed(0f)).Valid);
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.SetSpeed(100f)).Valid);
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.Move(RelativeDirection.Front, 1f)).Valid);
            Assert.IsFalse(Validate(SessionPhase.MainLobby, GameCommand.Select(RobotColor.Red), GameCommand.Move(RelativeDirection.Front, 1f)).Valid);
            Assert.IsTrue(Validate(SessionPhase.MainLobby, GameCommand.StartGame()).Valid);
            Assert.IsTrue(Validate(SessionPhase.StageFailed, GameCommand.ResetGame()).Valid);
            Assert.IsFalse(Validate(SessionPhase.StageFailed, GameCommand.Select(RobotColor.Red), GameCommand.Move(RelativeDirection.Front, 1f)).Valid);
            Assert.IsTrue(Validate(SessionPhase.StageCleared, GameCommand.AdvanceStage()).Valid);
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.ParallelBegin(), GameCommand.ParallelEnd()).Valid);
            Assert.IsFalse(Validate(SessionPhase.Playing, GameCommand.ParallelBegin(), GameCommand.Select(RobotColor.Red)).Valid);
            Assert.IsTrue(Validate(
                SessionPhase.Playing,
                GameCommand.ParallelBegin(),
                GameCommand.Select(RobotColor.Red),
                GameCommand.Move(RelativeDirection.Front, 1f),
                GameCommand.Select(RobotColor.Blue),
                GameCommand.Move(RelativeDirection.Left, 1f),
                GameCommand.ParallelEnd()).Valid);
        }

        [Test]
        public void RotateFrontFromTheModelStaysIgnored()
        {
            var calls = new[] { Call("Rotate", null, "Front", 90), Call("Rotate", null, "Back", 90) };
            Assert.IsTrue(HybridCommandParser.TryConvert(calls, out List<GameCommand> commands));
            Assert.AreEqual(GameCommandKind.IgnoredRotate, commands[0].Kind);
            Assert.AreEqual(GameCommandKind.IgnoredRotate, commands[1].Kind);
            Assert.AreEqual(CommandOrigin.Model, commands[0].Origin);
        }

        static void ExpectRule(string text, string api)
        {
            RuleParseResult result = RuleBasedCommandParser.Parse(text);
            Assert.IsTrue(result.Success, result.Error + " / " + text);
            Assert.AreEqual(api, GameCommandText.FormatSequence(result.Commands), text);
        }

        static ValidationResult Validate(SessionPhase phase, params GameCommand[] commands)
        {
            bool selected = false;
            return CommandValidator.Validate(commands, phase, All, selected);
        }

        static ModelCall Call(string name, string id, string direction, int amount)
        {
            return new ModelCall
            {
                Name = name,
                Id = id,
                Direction = direction,
                Amount = amount
            };
        }
    }
}

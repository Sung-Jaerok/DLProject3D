using System;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleStageController
    {
        private readonly SPuzzleGameState state;

        public SPuzzleStageController(SPuzzleGameState gameState)
        {
            state = gameState;
            CurrentStageNumber = state.Map.StageNumber;
        }

        public event Action StageChanged;

        public int CurrentStageNumber { get; private set; }

        public int StageCount => SPuzzleMapDefinition.StageCount;

        public bool IsFinalStage => CurrentStageNumber >= StageCount;

        public bool TryAdvanceStage()
        {
            if (IsFinalStage)
            {
                return false;
            }

            CurrentStageNumber++;
            state.LoadMap(
                SPuzzleMapDefinition.CreateStage(CurrentStageNumber));
            StageChanged?.Invoke();
            return true;
        }

        public void ResetAll()
        {
            CurrentStageNumber = 1;
            state.LoadMap(SPuzzleMapDefinition.CreateStage(1));
            StageChanged?.Invoke();
        }
    }
}

namespace Puzzle3D
{
    /// <summary>
    /// 규칙 해석기가 쓰는 단위 환산. 칸 2m, 이동 2m/s는 PuzzleTuning과 같은 값이다.
    /// 기존 모델의 Move 수량은 미터가 아니라 초로 실행되므로 여기서 바꾸지 않는다.
    /// </summary>
    public static class CommandUnits
    {
        public const float CellSize = 2f;
        public const float MoveSpeed = 2f;
        public const float DefaultMoveSeconds = 1f;
        public const float DefaultRotateDegrees = 90f;
        public const float MaxMoveSeconds = 30f;
        public const float MaxCells = 48f;
        public const float MinSpeed = 0.25f;
        public const float MaxSpeed = 8f;
        public const float MaxWaitSeconds = 30f;
        public const float MaxRotateDegrees = 360f;

        public static float CellsToSeconds(float cells)
        {
            return cells * CellSize / MoveSpeed;
        }

        public static float MetersToSeconds(float meters)
        {
            return meters / MoveSpeed;
        }

        public static float MetersToCells(float meters)
        {
            return meters / CellSize;
        }

        public static float SecondsToCells(float seconds)
        {
            return seconds * MoveSpeed / CellSize;
        }
    }
}

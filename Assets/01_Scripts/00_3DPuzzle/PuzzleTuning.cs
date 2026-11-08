namespace Puzzle3D
{
    public enum RobotColor
    {
        Red = 0,
        Green = 1,
        Blue = 2
    }

    public enum RelativeDirection
    {
        Front = 0,
        Back = 1,
        Left = 2,
        Right = 3
    }

    public static class PuzzleTuning
    {
        public const float CellSize = 2f;
        public const float MoveSpeed = 2f;
        public const float RotateSpeedDegreesPerSecond = 180f;
        public const float DefaultMoveSeconds = 1f;
        public const float DefaultRotateDegrees = 90f;
        public const float AttackLength = 2f;
        public const float AttackCrossSection = 2f;
        public const float AttackVerticalCenterOffset = 0.8f;
        public const float FallDistance = 3f;
        public const int AttackOverlapCapacity = 16;
        public const float FloorCenterHeight = -1f;
        public const float RobotFootHeight = 0f;
        public const float BlockingWallCenterHeight = 1f;
        public const float PlatformMoveSeconds = 1f;
        public const float MissileSpeed = 4f;
        public const float OccupancySkin = 1.2f;
        public const float FailRestartDelay = 2f;
        public const float ClearAdvanceDelay = 3f;
    }

    public enum AcceptedColor
    {
        Red = 0,
        Green = 1,
        Blue = 2,
        White = 3
    }

    public enum RobotFailureKind
    {
        Fall = 0,
        Missile = 1,
        Crushed = 2
    }
}

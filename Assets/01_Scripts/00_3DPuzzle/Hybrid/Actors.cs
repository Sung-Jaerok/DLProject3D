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

    public enum SessionPhase
    {
        MainLobby = 0,
        Playing = 1,
        StageFailed = 2,
        StageCleared = 3,
        SessionEnded = 4
    }

    public enum CommandOrigin
    {
        Unspecified = 0,
        Model = 1,
        Rule = 2
    }
}

using UnityEngine;

namespace Puzzle3D
{
    public static class ColorRules
    {
        public static bool Accepts(AcceptedColor accepted, RobotColor robot)
        {
            switch (accepted)
            {
                case AcceptedColor.Red:
                    return robot == RobotColor.Red;
                case AcceptedColor.Green:
                    return robot == RobotColor.Green;
                case AcceptedColor.Blue:
                    return robot == RobotColor.Blue;
                default:
                    return true;
            }
        }
    }

    public static class PuzzleInteraction
    {
        public static bool SuppressEntry { get; set; }
    }

    public interface IEntryEffect
    {
        void OnEntered(RobotAgent robot);
    }

    public interface IHeldEffect
    {
        void SetHeld(Object source, bool held);
    }

    public interface IPuzzleSnapshot
    {
        void RestoreSnapshot();
    }
}

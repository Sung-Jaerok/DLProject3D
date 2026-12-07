using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class BreakableWall : MonoBehaviour
    {
        [SerializeField] RobotColor _color = RobotColor.Red;

        bool _broken;

        public RobotColor Color => _color;
        public bool IsBroken => _broken;

        public bool CanBeBrokenBy(RobotColor robotColor)
        {
            return !_broken && _color == robotColor;
        }

        public void Break()
        {
            if (_broken)
            {
                return;
            }

            _broken = true;
            WallBreakBurst.Play(transform.position, _color);
            gameObject.SetActive(false);
        }

        public void Restore()
        {
            _broken = false;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }
    }
}

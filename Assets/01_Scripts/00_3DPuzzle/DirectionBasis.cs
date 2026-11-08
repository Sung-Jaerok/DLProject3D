using UnityEngine;

namespace Puzzle3D
{
    public static class DirectionBasis
    {
        // 명령 Left는 로봇의 왼손 방향이다.
        // 전방이 +Z일 때 왼손은 -X이고, 양수 yaw는 오른손(+X)으로 돌아가므로 Left 회전은 음수 yaw다.
        public static Vector3 PlanarVector(Transform body, RelativeDirection direction)
        {
            Vector3 vector;
            switch (direction)
            {
                case RelativeDirection.Front:
                    vector = body.forward;
                    break;
                case RelativeDirection.Back:
                    vector = -body.forward;
                    break;
                case RelativeDirection.Left:
                    vector = -body.right;
                    break;
                default:
                    vector = body.right;
                    break;
            }

            vector.y = 0f;
            return vector.sqrMagnitude < 0.0001f ? Vector3.forward : vector.normalized;
        }

        public static float YawSign(RelativeDirection direction)
        {
            return direction == RelativeDirection.Left ? -1f : 1f;
        }
    }
}

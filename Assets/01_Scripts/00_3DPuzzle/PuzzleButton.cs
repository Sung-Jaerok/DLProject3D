using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class PuzzleButton : MonoBehaviour
    {
        [SerializeField] ColorOccupancy _occupancy;
        [SerializeField] MonoBehaviour[] _entryEffects = System.Array.Empty<MonoBehaviour>();
        [SerializeField] MonoBehaviour[] _heldEffects = System.Array.Empty<MonoBehaviour>();

        void Awake()
        {
            if (_occupancy == null)
            {
                _occupancy = GetComponent<ColorOccupancy>();
            }
        }

        void OnEnable()
        {
            if (_occupancy != null)
            {
                _occupancy.Entered += HandleEntered;
                _occupancy.HeldChanged += HandleHeld;
            }
        }

        void OnDisable()
        {
            if (_occupancy != null)
            {
                _occupancy.Entered -= HandleEntered;
                _occupancy.HeldChanged -= HandleHeld;
            }
        }

        void HandleEntered(RobotAgent robot)
        {
            if (PuzzleInteraction.SuppressEntry || robot == null)
            {
                return;
            }

            for (int i = 0; i < _entryEffects.Length; i++)
            {
                if (_entryEffects[i] is IEntryEffect effect)
                {
                    effect.OnEntered(robot);
                }
            }
        }

        void HandleHeld(bool held)
        {
            for (int i = 0; i < _heldEffects.Length; i++)
            {
                if (_heldEffects[i] is IHeldEffect effect)
                {
                    effect.SetHeld(this, held);
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            DrawLinks(_entryEffects, new Color(1f, 0.85f, 0.2f, 0.95f));
            DrawLinks(_heldEffects, new Color(0.4f, 1f, 0.55f, 0.95f));
        }

        void DrawLinks(MonoBehaviour[] effects, Color color)
        {
            if (effects == null)
            {
                return;
            }

            Gizmos.color = color;
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i] == null)
                {
                    continue;
                }

                Gizmos.DrawLine(transform.position, effects[i].transform.position);
            }
        }
    }
}

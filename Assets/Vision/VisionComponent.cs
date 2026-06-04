using System;
using UnityEngine;

namespace VisionSystem
{
    [Serializable]
    public abstract class VisionComponent
    {
        [SerializeField] private DirectionFlags _directionMask = DirectionFlags.Up;
        [SerializeField] private float _rotationAngle = 0f;
        [SerializeField] private float _range = 5f;
        [SerializeField] private float _angle = 90f;

        public event Action<VisionComponent> OnPlayerDetected;

        public DirectionFlags DirectionMask
        {
            get => _directionMask;
            set => _directionMask = value;
        }

        public float RotationAngle
        {
            get => _rotationAngle;
            set => _rotationAngle = value;
        }

        public float Range => _range;
        public float Angle => _angle;
        public bool IsActive { get; protected set; } = true;

        public void Tick(Transform owner, Transform player)
        {
            if (!IsActive || player == null) return;
            OnTick(owner, player);
            if (CheckVision(owner, player))
            {
                OnPlayerDetected?.Invoke(this);
                // シーン再読み込みは StageManager が OnPlayerDetected を購読して行う
            }
        }

        public virtual void Initialize(VisionInitContext ctx) { }

        protected virtual void OnTick(Transform owner, Transform player) { }

        protected abstract bool CheckVision(Transform owner, Transform player);

        public virtual void Initialize(TilemapController tilemap) { }

        public Vector2 GetPrimaryDirection()
        {
            var dirs = GetDirectionVectors();
            return dirs.Length > 0 ? dirs[0] : Vector2.up;
        }

        public int GetDirectionCount()
        {
            return GetDirectionVectors().Length;
        }

        public Vector2[] GetDirectionVectors()
        {
            var list = new System.Collections.Generic.List<Vector2>();
            if (_directionMask.HasFlag(DirectionFlags.Up)) list.Add(Rotate(Vector2.up));
            if (_directionMask.HasFlag(DirectionFlags.Down)) list.Add(Rotate(Vector2.down));
            if (_directionMask.HasFlag(DirectionFlags.Left)) list.Add(Rotate(Vector2.left));
            if (_directionMask.HasFlag(DirectionFlags.Right)) list.Add(Rotate(Vector2.right));
            return list.ToArray();
        }

        private Vector2 Rotate(Vector2 v)
        {
            float rad = _rotationAngle * Mathf.Deg2Rad;
            return new Vector2(
                v.x * Mathf.Cos(rad) - v.y * Mathf.Sin(rad),
                v.x * Mathf.Sin(rad) + v.y * Mathf.Cos(rad)
            );
        }

        public virtual void OnBeat(int beat, int totalBeat) { }

        public void RotateFacing(int angleDeg)
        {
            int steps = ((angleDeg / 90) % 4 + 4) % 4;
            _directionMask = RotateMask(_directionMask, steps);
        }

        private static DirectionFlags RotateMask(DirectionFlags mask, int steps)
        {
            for (int i = 0; i < steps; i++)
                mask = RotateMaskOnce(mask);
            return mask;
        }

        private static DirectionFlags RotateMaskOnce(DirectionFlags mask)
        {
            DirectionFlags result = 0;
            if (mask.HasFlag(DirectionFlags.Up)) result |= DirectionFlags.Left;
            if (mask.HasFlag(DirectionFlags.Left)) result |= DirectionFlags.Down;
            if (mask.HasFlag(DirectionFlags.Down)) result |= DirectionFlags.Right;
            if (mask.HasFlag(DirectionFlags.Right)) result |= DirectionFlags.Up;
            return result;
        }
    }
}
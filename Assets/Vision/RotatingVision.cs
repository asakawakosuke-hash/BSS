using System;
using UnityEngine;

namespace VisionSystem
{
    [Serializable]
    public class RotatingVision : BasicVision
    {
        [SerializeField] private float _rotateSpeed = 45f;
        [SerializeField] private float _minAngle = -90f;
        [SerializeField] private float _maxAngle = 90f;
        [SerializeField] private bool _pingPong = true;

        private float _current = 0f;
        private int _direction = 1;

        // Tickの前処理として回転を更新
        protected override void OnTick(Transform owner, Transform player)
        {
            _current += _rotateSpeed * _direction * Time.deltaTime;

            if (_pingPong)
            {
                if (_current >= _maxAngle) { _current = _maxAngle; _direction = -1; }
                if (_current <= _minAngle) { _current = _minAngle; _direction = 1; }
            }
            else
            {
                if (_current > 360f) _current -= 360f;
                if (_current < -360f) _current += 360f;
            }

            RotationAngle = _current;
        }
    }
}
using System;
using UnityEngine;

namespace VisionSystem
{
    [Serializable]
    public class BasicVision : VisionComponent
    {
        private TilemapController _tilemapController;

        public override void Initialize(TilemapController tilemap)
        {
            // runnerのGameObjectから探す
            _tilemapController = tilemap;
        }

        protected override bool CheckVision(Transform owner, Transform player)
        {
            foreach (var dir in GetDirectionVectors())
            {
                if (IsPlayerInDirection(dir, owner, player))
                    return true;
            }
            return false;
        }

        private bool IsPlayerInDirection(Vector2 direction, Transform owner, Transform player)
        {
            Vector2 toPlayer = (Vector2)(player.position - owner.position);
            float dist = toPlayer.magnitude;

            if (dist > Range) return false;

            float angleDeg = Vector2.Angle(direction, toPlayer);
            if (angleDeg > Angle * 0.5f) return false;

            if (_tilemapController != null)
            {
                var fromCell = _tilemapController.WorldToCell(owner.position);
                var toCell = _tilemapController.WorldToCell(player.position);
                if (!_tilemapController.HasLineOfSight(fromCell, toCell))
                    return false;
            }

            return true;
        }
    }
}
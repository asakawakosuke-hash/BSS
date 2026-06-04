using UnityEngine;

namespace VisionSystem
{
    public class VisionMeshBuilder
    {
        private readonly ITilemapProvider _tilemap;

        [System.Serializable]
        public struct Settings
        {
            public float range;
            public float fieldOfView;
            public int rayCount;
        }

        // 固定長配列を使い回す
        private Vector3[] _vertices;
        private int[] _triangles;
        private Mesh _mesh;

        public VisionMeshBuilder(ITilemapProvider tilemap)
        {
            _tilemap = tilemap;
        }

        // Settingsが確定したタイミングで配列を確保する
        public void Initialize(Settings settings)
        {
            int vertexCount = settings.rayCount + 2; // 中心 + 各Ray先端 + 1
            int triangleCount = settings.rayCount * 3; // 三角形ごとに3頂点

            _vertices = new Vector3[vertexCount];
            _triangles = new int[triangleCount];
            _mesh = new Mesh();
        }

        public Mesh Build(Vector3 origin, Vector2 forward, Settings settings)
        {
            float halfFov = settings.fieldOfView * 0.5f;
            float angleStep = settings.fieldOfView / settings.rayCount;
            float baseAngle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - halfFov;

            _vertices[0] = Vector3.zero; // 中心点

            for (int i = 0; i <= settings.rayCount; i++)
            {
                float angleDeg = baseAngle + angleStep * i;
                Vector2 dir = AngleToDirection(angleDeg);
                Vector3 hit = CastRay(origin, dir, settings.range);

                _vertices[i + 1] = hit - origin;

                if (i > 0)
                {
                    int t = (i - 1) * 3;

                    // Bの修正: 巻き順を逆にして表面を正しく向ける
                    _triangles[t] = 0;
                    _triangles[t + 1] = i + 1;
                    _triangles[t + 2] = i;
                }
            }

            // Meshを使い回す
            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.triangles = _triangles;
            _mesh.RecalculateNormals();

            return _mesh;
        }

        private Vector3 CastRay(Vector3 origin, Vector2 direction, float range)
        {
            int steps = Mathf.CeilToInt(range * 4);
            for (int s = 1; s <= steps; s++)
            {
                float t = (float)s / steps * range;
                Vector3 pos = origin + new Vector3(direction.x, direction.y, 0) * t;
                var cell = _tilemap.WorldToCell(pos);

                if (!_tilemap.IsWalkable(cell))
                {
                    float prevT = (float)(s - 1) / steps * range;
                    return origin + new Vector3(direction.x, direction.y, 0) * prevT;
                }
            }
            return origin + new Vector3(direction.x, direction.y, 0) * range;
        }

        private static Vector2 AngleToDirection(float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }
    }
}
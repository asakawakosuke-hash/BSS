using UnityEngine;

namespace VisionSystem
{
    public class OverlayVisionRenderer : IVisionRenderer
    {
        private readonly Material _material;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;

        public OverlayVisionRenderer(Material material)
        {
            _material = material;
        }

        public void Initialize(GameObject owner)
        {
            var go = new GameObject("VisionMesh");
            go.transform.SetParent(owner.transform, worldPositionStays: true);

            _meshFilter = go.AddComponent<MeshFilter>();
            _meshRenderer = go.AddComponent<MeshRenderer>();
            _meshRenderer.material = _material;
            go.transform.localPosition = new Vector3(0, 0, -0.1f);
        }

        public void Render(Mesh visionMesh, Vector3 origin)
        {
            _meshFilter.mesh = visionMesh;
            _meshFilter.transform.position = origin;
        }

        public void SetColor(Color color)
        {
            if (_meshRenderer != null)
                _meshRenderer.material.color = color;
        }

        public void SetVisible(bool visible)
        {
            if (_meshRenderer != null)
                _meshRenderer.enabled = visible;
        }

        public void Cleanup()
        {
            if (_meshFilter != null)
                Object.Destroy(_meshFilter.gameObject);
        }
    }
}
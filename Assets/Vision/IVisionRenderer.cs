using UnityEngine;

namespace VisionSystem
{
    public interface IVisionRenderer
    {
        void Initialize(GameObject owner);
        void Render(Mesh visionMesh, Vector3 origin);
        void SetColor(Color color);
        void SetVisible(bool visible);
        void Cleanup();
    }
}
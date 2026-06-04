using UnityEngine;

public interface IPortalInteractable
{
    void WarpTo(Vector2Int newGridPos, Vector3 newWorldPos);
    Vector2Int GetCurrentCell();
}
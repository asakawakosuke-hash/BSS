// MovementComponent.cs
using UnityEngine;

[System.Serializable]
public abstract class MovementComponent
{
    protected ITilemapProvider Provider { get; private set; }
    public Vector2Int CurrentCell { get; protected set; }


    // コンストラクタは引数なしに
    protected MovementComponent() { }

    public void Initialize(ITilemapProvider provider, Vector2Int startCell)
    {
        Provider = provider;
        CurrentCell = startCell;
        OnInitialize(startCell);
    }
    public void ForceSetCell(Vector2Int newCell, Vector3 newWorldPos)
    {
        CurrentCell = newCell;
        OnForcedCellSet(newCell, newWorldPos);
    }

    public void ForceStop()
    {
        OnForcedStop();
    }

    // サブクラスが内部状態をリセットするためのフック
    protected abstract void OnForcedCellSet(Vector2Int newCell, Vector3 newWorldPos);
    protected abstract void OnForcedStop();

    public abstract Vector3 GetNextPosition();
    public abstract void OnReachedCurrentTarget();

    protected abstract void OnInitialize(Vector2Int startCell);
}
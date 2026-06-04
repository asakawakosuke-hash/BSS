// IHittable.cs
/// <summary>
/// 攻撃を受けられるオブジェクトが実装するインターフェース
/// attackerID でフレンドリーファイアを防ぐ
/// </summary>
public interface IHittable
{
    int OwnerID { get; }
    void Hit(int HitObjectID);
}
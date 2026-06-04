using UnityEngine;

/// <summary>
/// ゴール。IScoreReceiver コールバックを外から注入してもらう。
/// ScoreManager を直接知らない。
/// </summary>
public class Goal : MonoBehaviour, IHittable
{
    [SerializeField] private int ownerID;

    private IScoreReceiver _scoreReceiver;

    public void Initialize(IScoreReceiver scoreReceiver)
    {
        _scoreReceiver = scoreReceiver;
    }

    public int OwnerID => ownerID;

    public void Hit(int hitObjectID)
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        _scoreReceiver?.NotifyStageClear();
    }
}
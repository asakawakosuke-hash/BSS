/// <summary>
/// スコアに関する通達を受け取る口。
/// Collectible / Goal はこのインターフェースだけを知っていればよい。
/// </summary>
public interface IScoreReceiver
{
    void NotifyCollectibleCollected();
    void NotifyPlayerDetected();
    void NotifyStageClear();
}

    public interface IBeatable
    {
        // beat      : 0〜15 (現在の拍)
        // totalBeat : ゲーム開始からの通算拍数 (ループ検出などに使える)
        void OnBeat(int beat, int totalBeat);
    }




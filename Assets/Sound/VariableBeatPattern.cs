[System.Serializable]
public class VariableBeatPattern : BeatPattern
{
    private int _localCounter = 0;
    private int _lastBeat16 = -1;

    public override bool IsActive(int beat16, int totalBeat)
    {
        int step = 16 / (int)division;

        // 自分のdivisionのグリッドに乗っていないステップは無視
        if (beat16 % step != 0) return false;

        // グリッドが進んだ瞬間だけカウンターを進める
        if (beat16 == _lastBeat16) return false;
        _lastBeat16 = beat16;

        bool result = beats != null && beats[_localCounter];
        _localCounter = (_localCounter + 1) % beats.Length;
        return result;
    }
}
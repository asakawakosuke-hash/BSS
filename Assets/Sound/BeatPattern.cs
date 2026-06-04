using UnityEditor;
using UnityEngine;


    [System.Serializable]
    public class BeatPattern
    {
        public enum Division { Four = 4, Eight = 8, Sixteen = 16 }
        public Division division;
        public bool[] beats;

        // 派生クラスで書き換えられるように「virtual（仮想関数）」にしておく
        public virtual bool IsActive(int beat16, int totalBeat)
        {
            int step = 16 / (int)division;
            if (beat16 % step != 0) return false;

            // 親クラスは、16固定の絶対時間（beat16）からそのままインデックスを計算
            int myBeat = (totalBeat / step) % beats.Length;
            return beats != null && myBeat < beats.Length && beats[myBeat];
        }

        public float GetBeatDuration(float beatInterval)
        {
            int step = 16 / (int)division;
            return beatInterval * step;
        }
    }








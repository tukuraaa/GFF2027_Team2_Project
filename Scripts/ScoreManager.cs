using UnityEngine;

namespace AtsumareGyogun
{
    public static class ScoreManager
    {
        private const int TotalStages = 3;

        // ▼ カンスト値の設定（ゲームに合わせて変更してください）
        private const int MaxStageScore = 99999999;   // 1ステージあたりの上限
        private const int MaxTotalScore = 99999999;  // 全ステージ合計の上限

        // 各ステージのスコアを保存する（ハイスコア更新時）
        public static void SaveStageScore(int stageIndex, int newScore)
        {
            // 1. 保存する前にステージ上限で丸める（カンスト処理）
            int clampedScore = Mathf.Clamp(newScore, 0, MaxStageScore);

            string key = "StageScore_" + stageIndex;
            int currentBest = PlayerPrefs.GetInt(key, 0);

            if (clampedScore > currentBest)
            {
                PlayerPrefs.SetInt(key, clampedScore);
                PlayerPrefs.Save();
            }
        }

        // ※もし「プレイするたび累積加算」方式にしている場合はこちらを使用
        public static void AddStageScore(int stageIndex, int addScore)
        {
            string key = "StageScore_" + stageIndex;
            int currentScore = PlayerPrefs.GetInt(key, 0);

            // 現在のスコアに足した上で、ステージ上限を超えないようにする
            int nextScore = Mathf.Clamp(currentScore + addScore, 0, MaxStageScore);

            PlayerPrefs.SetInt(key, nextScore);
            PlayerPrefs.Save();
        }

        // 特定のステージのスコアを取得
        public static int GetStageScore(int stageIndex)
        {
            return PlayerPrefs.GetInt("StageScore_" + stageIndex, 0);
        }

        // 全ステージの合計スコアを計算して取得
        public static int GetTotalScore()
        {
            // オーバーフロー（桁あふれ）防止のため long で一時計算する
            long total = 0;
            for (int i = 1; i <= TotalStages; i++)
            {
                total += GetStageScore(i);
            }

            // 2. 合計値が上限を超えていたらカンスト値に抑える
            if (total > MaxTotalScore)
            {
                return MaxTotalScore;
            }

            return (int)total;
        }

        // 【デバッグ用】リセット
        public static void ResetAllScores()
        {
            for (int i = 1; i <= TotalStages; i++)
            {
                PlayerPrefs.DeleteKey("StageScore_" + i);
            }
            PlayerPrefs.Save();
        }
    }
}
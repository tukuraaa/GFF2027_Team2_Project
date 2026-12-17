using UnityEngine;
using UnityEngine.SceneManagement;

namespace AtsumareGyogun
{
    public class StageClearHandler : MonoBehaviour
    {
        [SerializeField] private int stageNumber = 1; // インスペクターでステージ番号(1, 2, 3...)を設定

        // ステージクリア時に呼ぶメソッド
        public void OnStageClear()
        {
            // 現在のスコアを累積
            ScoreManager.AddStageScore(stageNumber, FishGroupManager.Instance.CurrentGroupFishAmount);
            // 現在のステージ番号とスコアを渡して保存
            ScoreManager.SaveStageScore(stageNumber,FishGroupManager.Instance.CurrentGroupFishAmount);

            // ステージセレクト画面へ戻る
            SceneManager.LoadScene("StageSelectScene");
        }
    }
}
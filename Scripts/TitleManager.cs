using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// タイトルシーンの機能を管理するクラス
    /// </summary>
    public class TitleManager : MonoBehaviour
    {
        /// <summary>
        /// タイトルBGMのID名
        /// </summary>
        private string _titleBGMID = "Title";

        /// <summary>
        /// シーン開始時に最初の処理を行う関数
        /// </summary>
        private void Start()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            // 他のBGMをあらかじめ停止してから再生
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.PlayBGM(_titleBGMID);
        }

        /// <summary>
        /// プレイデータをリセットするメソッド
        /// </summary>
        public void ResetData()
        {
            ScoreManager.ResetAllScores(); // スコアをリセット
            SelectSceneButton._hasVisitedTutorial = false; // チュートリアル訪問フラグをリセット
            AudioManager.Instance.PlaySE("UIConfirm");
        }
    }
}
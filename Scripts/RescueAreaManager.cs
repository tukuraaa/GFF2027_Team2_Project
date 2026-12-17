using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// レスキューエリア機能を管理するクラス
    /// </summary>
    public class RescueManager : MonoBehaviour
    {
        /// <summary>
        /// プレイヤーのタグを参照する変数
        /// </summary>
        private string _playerTag = "Player";

        /// <summary>
        /// レスキューエリアにプレイヤーが入った時の処理を行う関数
        /// </summary>
        /// <param name="enterCollider">触れたコライダーを参照する変数</param>
        private void OnTriggerEnter(Collider enterCollider)
        {
            if (enterCollider.CompareTag(_playerTag))
            {
                // 救出結果を表示する関数を呼び出す
                StageManager.Instance.ShowResult();
            }
        }
    }
}
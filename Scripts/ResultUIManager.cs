using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// 結果UIの機能を管理するクラス
    /// </summary>
    public class ResultUIManager : MonoBehaviour
    {
        /// <summary>
        /// ResultUIManagerのインスタンスを参照する変数
        /// </summary>
        public static ResultUIManager Instance { get; private set; }

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            // 最初は邪魔なので隠す
            ShowHide(false);
        }

        /// <summary>
        /// 子オブジェクトのアクティブ状態を設定する関数
        /// </summary>
        /// <param name="isActive">アクティブかどうか判別するフラグを参照する変数</param>
        public void ShowHide(bool isActive)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(isActive);
            }
        }
    }
}
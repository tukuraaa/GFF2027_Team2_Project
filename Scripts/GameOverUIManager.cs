using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems; // キーボード・十字キー操作（選択状態の制御）に必要

namespace AtsumareGyogun
{
    /// <summary>
    /// ゲームオーバーUIの機能を管理するクラス
    /// </summary>
    public class GameOverUIManager : MonoBehaviour
    {
        /// <summary>
        /// GameOverUIManagerのインスタンスを参照する変数
        /// </summary>
        public static GameOverUIManager Instance { get; private set; }

        [Header("フェード設定")]
        /// <summary>
        /// 画面を暗くするための黒いImageを参照する変数
        /// </summary>
        [SerializeField, Tooltip("画面を暗くするための黒いImage")]
        private Image _fadePanel;

        /// <summary>
        /// 暗くなるまでにかかる時間（秒）を参照する変数
        /// </summary>
        [SerializeField, Tooltip("暗くなるまでにかかる時間（秒）")]
        private float _fadeDuration = 1.0f;

        /// <summary>
        /// 最終的な暗さ（0で透明、1で真っ黒）を参照する変数
        /// </summary>
        [SerializeField, Tooltip("最終的な暗さ（0で透明、1で真っ黒）"), Range(0f, 1f)]
        private float _targetAlpha = 0.6f;

        [Header("UI操作設定")]
        /// <summary>
        /// ゲームオーバー時に最初に選択状態にするボタンを参照する変数
        /// </summary>
        [SerializeField, Tooltip("最初に選択状態にするボタン（リトライボタンなど）")]
        private GameObject _firstSelectedButton;

        [Header("シーン遷移設定")]
        /// <summary>
        /// タイトル画面のシーン名を参照する変数
        /// </summary>
        [SerializeField, Tooltip("タイトル画面のシーン名")]
        private string titleSceneName = "TitleScene";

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

        /// <summary>
        /// 画面を薄暗くしてからボタンなどを出現させる演出を開始する関数
        /// </summary>
        public void StartGameOverSequence()
        {
            StartCoroutine(FadeAndShowButtonsCoroutine());
        }

        /// <summary>
        /// フェードとUI表示を行うコルーチン
        /// </summary>
        /// <returns></returns>
        private IEnumerator FadeAndShowButtonsCoroutine()
        {
            // 1. 先輩のスライドアニメーションと合わせるため、最初にすべての子オブジェクトを表示する
            ShowHide(true);

            // 一部必要な要素を追加、勝手に追加しちゃってるごめん_(._.)_（中山より）
            PlayerController.Instance.IsCanMove = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            // 十字キーで操作できるように、最初のボタンを選択状態にする
            if (_firstSelectedButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(_firstSelectedButton);
            }

            // 2. 黒いパネルを透明（アルファ0）から少しずつ薄暗くする
            if (_fadePanel != null)
            {
                Color color = _fadePanel.color;
                color.a = 0f;
                _fadePanel.color = color;

                float elapsedTime = 0f;
                while (elapsedTime < _fadeDuration)
                {
                    elapsedTime += Time.unscaledDeltaTime;
                    color.a = Mathf.Lerp(0f, _targetAlpha, elapsedTime / _fadeDuration);
                    _fadePanel.color = color;
                    yield return null;
                }

                // 最後にきっちり目標の暗さにする
                color.a = _targetAlpha;
                _fadePanel.color = color;
            }
        }

        /// <summary>
        /// 現在のシーンを再読み込みしてリトライする関数
        /// </summary>
        public void RetryGame()
        {
            // ポーズ（Time.timeScale = 0）にしていた場合に備えて時間を元に戻す
            Time.timeScale = 1f;

            // 現在開いているシーンの名前を取得して再読み込み
            string currentSceneName = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(currentSceneName);
        }

        /// <summary>
        /// タイトルシーンへ戻る関数
        /// </summary>
        public void ReturnToTitle()
        {
            // ポーズ（Time.timeScale = 0）にしていた場合に備えて時間を元に戻す
            Time.timeScale = 1f;

            // タイトル画面でマウス操作ができるようにカーソルを表示・ロック解除する
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            SceneManager.LoadScene(titleSceneName);
        }
    }
}

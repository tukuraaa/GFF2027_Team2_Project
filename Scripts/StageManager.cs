using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AtsumareGyogun
{
    /// <summary>
    /// ステージの機能を管理するクラス
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        [SerializeField]
        private EnemySpawner[] _enemySpawner = new EnemySpawner[1];

        [SerializeField]
        private StageClearHandler _stageClearHandler;

        [SerializeField]
        private int _stageNumber = 1;

        /// <summary>
        /// StageManagerのインスタンスを参照する変数
        /// </summary>
        public static StageManager Instance { get; private set; }

        /// <summary>
        /// Animatorコンポーネントを参照する変数
        /// </summary>
        private Animator _animator;

        /// <summary>
        /// ゲームクリアのトリガーを参照する変数
        /// </summary>
        private static readonly int _resultTriggerID = Animator.StringToHash("OnRescue");
        /// <summary>
        /// ゲームオーバーのトリガーを参照する変数
        /// </summary>
        private static readonly int _gameOverTriggerID = Animator.StringToHash("OnGameOver");

        /// <summary>
        /// 救出結果を表示する時間を参照する変数
        /// </summary>
        private float _resultDisplayTime = 3.0f;

        /// <summary>
        /// 現在のシーン名を参照する変数
        /// </summary>
        private string _changeSceneName = "Start screen";

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Awake()
        {
            if (Instance == null) { Instance = this; }
            else { Destroy(gameObject); }

            _animator = GetComponent<Animator>();
        }

        /// <summary>
        /// シーン開始時に最初の処理を行う関数
        /// </summary>
        private void Start()
        {
            // 他のBGMをあらかじめ停止
            AudioManager.Instance.StopBGM();

            if(_stageNumber == 1)
            {
                AudioManager.Instance.PlayBGM("MainStage");
            }
            else if (_stageNumber == 2)
            {
                AudioManager.Instance.PlayBGM("Stage2");
            }
            else if (_stageNumber == 3)
            {
                AudioManager.Instance.PlayBGM("Stage3");
            }

            // エネミーをスポーンさせる
            StartCoroutine(DoSpawn());
        }
        
        private IEnumerator DoSpawn()
        {
            foreach(var spawner in _enemySpawner)
            {
                yield return new WaitForSeconds(5.0f);
                spawner.Spawn();
                Debug.Log("SPAWN うるせえ かす");
            }
        }

        /// <summary>
        /// 救出結果を表示する関数
        /// </summary>
        public void ShowResult()
        {
            // 救出結果を表示するコルーチンを開始
            StartCoroutine(ShowResultCoroutine());
        }

        /// <summary>
        /// 救出結果を表示するコルーチン
        /// </summary>
        /// <returns></returns>
        private IEnumerator ShowResultCoroutine()
        {
            // --- 各オブジェクトの動作状態を停止 ---------
            PlayerController.Instance.IsCanMove = false;
            //TimerManager.Instance.StopTimer();
            // --------------------------------------------

            // --- 救出結果の処理 -------------------------------
            ResultUIManager.Instance.ShowHide(true);
            _animator.SetTrigger(_resultTriggerID);
            yield return new WaitForSeconds(_resultDisplayTime);
            _stageClearHandler.OnStageClear();
            SceneManager.LoadScene(_changeSceneName);
            // --------------------------------------------------
        }

        /// <summary>
        /// 発生するイベント管理を行う関数
        /// </summary>
        /*private void InvokeEventManager()
        {
            if (TimerManager.Instance.IsTimeUp)
            {
                //GameOver();
                Debug.Log("ウェーブクリア");
            }
        }*/

        /// <summary>
        /// ゲームオーバー処理を行う関数
        /// </summary>
        public void GameOver()
        {
            StartCoroutine(GameOverCoroutine());
        }

        /// <summary>
        /// ゲームオーバー処理を行うコルーチン
        /// </summary>
        /// <returns></returns>
        private IEnumerator GameOverCoroutine()
        {
            // プレイヤーの操作を無効化
            PlayerController.Instance.IsCanMove = false;

            // --- ゲームオーバー処理 -------------------------------
            GameOverUIManager.Instance.StartGameOverSequence();
            //GameOverUIManager.Instance.ShowHide(true);
            _animator.SetTrigger(_gameOverTriggerID);
            //yield return new WaitForSeconds(_resultDisplayTime);
            //SceneManager.LoadScene(_changeSceneName);
            yield break;
            // ------------------------------------------------------
        }
    }
}
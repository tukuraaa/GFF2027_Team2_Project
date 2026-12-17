using TMPro;
using UnityEngine;

namespace AtsumareGyogun
{
    [Tooltip("敵NPCの数字データをUIに表示する機能を持つクラス")]
    public class EnemyInfoUIManager : MonoBehaviour
    {
        // --- 外部参照 ----------------------------------------------
        [SerializeField, Tooltip("IEnemyFocusSource を持つオブジェクト（EnemyScanner を付けたプレイヤーなど）。コードから Init する場合は空でよい")]
        private GameObject _focusSourceObject;
        [SerializeField, Tooltip("表示・非表示を切り替えるパネル（このクラスをアタッチしたオブジェクトとは別のオブジェクトにする）")]
        private GameObject _infoPanel;

        [SerializeField, Tooltip("撃退に必要な数を表示するテキスト")]
        private TextMeshProUGUI _repelNumText;

        [SerializeField, Tooltip("撃退に必要な数の表示形式（{0} が数字に置き換わる）")]
        private string _repelNumFormat = "{0}";

        // --- 内部状態 -----------------------------------------------------------
        /// <summary>
        /// 敵NPCのフォーカスを通知するインターフェースを参照する変数
        /// </summary>
        private IEnemyFocusSource _focusSource;

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Start()
        {
            // すでにコードから Init されている場合は、何もしない
            if (_focusSource != null) { return; }

            // Inspectorで設定されたオブジェクトから、通知する側のインターフェースを取得する
            if (_focusSourceObject != null) { Init(_focusSourceObject.GetComponent<IEnemyFocusSource>()); }
            else { Debug.LogError("EnemyInfoUIManager: Focus Source Object が設定されていません。EnemyScanner を付けたオブジェクトを設定してください"); }
        }

        /// <summary>
        /// 破棄された時の処理を行う関数
        /// </summary>
        private void OnDestroy()
        {
            UnsubscribeSource();
        }

        /// <summary>
        /// 通知する側を設定し、通知を受け取れるようにする関数
        /// </summary>
        /// <param name="source">敵NPCのフォーカスを通知するインターフェースを参照する変数</param>
        public void Init(IEnemyFocusSource source)
        {
            if (source == null)
            {
                Debug.LogError("EnemyInfoUIManager.Init: IEnemyFocusSource が見つかりません。Focus Source Object に、EnemyScanner を付けたオブジェクトを設定してください");
                return;
            }

            // すでに購読している場合は、二重にならないよう先に解除する
            UnsubscribeSource();

            _focusSource = source;
            _focusSource.OnEnemyFocused += ShowEnemyInfo;
            _focusSource.OnEnemyLost += HideEnemyInfo;

            // 最初は、敵NPCにフォーカスが当たっていないので非表示にしておく
            HideEnemyInfo();
        }

        /// <summary>
        /// 通知の購読を解除する関数
        /// </summary>
        private void UnsubscribeSource()
        {
            if (_focusSource == null) { return; }

            _focusSource.OnEnemyFocused -= ShowEnemyInfo;
            _focusSource.OnEnemyLost -= HideEnemyInfo;
            _focusSource = null;
        }

        /// <summary>
        /// 敵NPCの数字データを表示する関数
        /// </summary>
        /// <param name="info">表示する敵NPCの数字データを参照する変数</param>
        private void ShowEnemyInfo(IMinimumRepelNum info)
        {
            SetText(_repelNumText, _repelNumFormat, info.MinimumRepelNum);

            SetPanelActive(true);
        }

        /// <summary>
        /// 敵NPCの数字データを非表示にする関数
        /// </summary>
        private void HideEnemyInfo()
        {
            SetPanelActive(false);
        }

        /// <summary>
        /// テキストに、表示形式に合わせた数字を設定する関数
        /// </summary>
        /// <param name="text">設定先のテキストを参照する変数（未設定なら何もしない）</param>
        /// <param name="format">表示形式を参照する変数</param>
        /// <param name="value">表示する数字</param>
        private void SetText(TextMeshProUGUI text, string format, float value)
        {
            if (text == null) { return; }

            text.text = string.Format(format, value);
        }

        /// <summary>
        /// パネルを表示・非表示にする関数
        /// </summary>
        /// <param name="isActive">表示・非表示を指定するフラグ変数</param>
        private void SetPanelActive(bool isActive)
        {
            if (_infoPanel == null) { return; }

            _infoPanel.SetActive(isActive);
        }
    }
}

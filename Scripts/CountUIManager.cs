using TMPro;
using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// カウントUIの機能を管理するクラス
    /// </summary>
    public class CountUIManager : MonoBehaviour
    {
        /// <summary>
        /// カウントの数字テキストを参照する変数
        /// </summary>
        [SerializeField]
        private TextMeshProUGUI _timerText;

        /// <summary>
        /// UI表示を行うインターフェースを参照する変数
        /// </summary>
        private IUIViewer _uiViewerSource;

        public void Init(IUIViewer source)
        {
            _uiViewerSource = source;
            _uiViewerSource.OnViewUI += UpdateCountDisplay;
        }

        /// <summary>
        /// カウントの表示を更新する関数
        /// </summary>
        /// <param name="groupCount">表示する魚数を参照する変数</param>
        private void UpdateCountDisplay(int groupCount)
        {
            _timerText.text = groupCount.ToString();
        }
    }
}
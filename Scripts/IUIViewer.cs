using System;

namespace AtsumareGyogun
{
    /// <summary>
    /// UIの機能を管理するクラスのインターフェース
    /// </summary>
    public interface IUIViewer
    {
        /// <summary>
        /// UIを表示するイベントを行う変数
        /// </summary>
        public event Action<int> OnViewUI;
    }
}
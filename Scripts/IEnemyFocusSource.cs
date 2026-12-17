using System;

namespace AtsumareGyogun
{
    /// <summary>
    /// 敵NPCにフォーカス（レイが触れている状態）が当たったことを通知するインターフェース
    /// 通知する側（EnemyScanner など）と、表示する側（EnemyInfoUIManager など）が、お互いの具体的なクラスを知らずに連携するための窓口
    /// </summary>
    public interface IEnemyFocusSource
    {
        /// <summary>
        /// 敵NPCにフォーカスが当たった時（別の敵NPCに切り替わった時も含む）に通知するイベント
        /// </summary>
        event Action<IMinimumRepelNum> OnEnemyFocused;

        /// <summary>
        /// 敵NPCからフォーカスが外れた時に通知するイベント
        /// </summary>
        event Action OnEnemyLost;
    }
}

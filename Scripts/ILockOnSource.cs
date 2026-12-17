using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// ロックオン機能（敵NPCの検知・ロックオン対象の保持）の窓口になるインターフェース
    /// 操作する側（PlayerController など）と、ロックオンを行う側（EnemyScanner など）が、お互いの具体的なクラスを知らずに連携するための窓口
    /// </summary>
    public interface ILockOnSource
    {
        /// <summary>
        /// ロックオン機能（敵NPCの検知とロックオン）をオン・オフする関数
        /// オフにすると、ロックオンも解除される
        /// </summary>
        /// <param name="isActive">オンにするかどうかを指定するフラグ変数</param>
        void SetLockOnActive(bool isActive);

        /// <summary>
        /// ロックオン中の敵NPCの位置（中心）を取得する関数
        /// </summary>
        /// <param name="position">ロックオン中の敵NPCの位置（ロックオンしていない場合は使わない）</param>
        /// <returns>ロックオン中の敵NPCがいるかどうか</returns>
        bool TryGetLockedTargetPosition(out Vector3 position);
    }
}

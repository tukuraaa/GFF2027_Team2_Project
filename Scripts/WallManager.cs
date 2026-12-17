using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// 壁の機能を管理するクラス
    /// </summary>
    public class WallManager : MonoBehaviour
    {
        /// <summary>
        /// 壁の回転量を参照する変数
        /// </summary>
        private float _moveRotateValue = 180f;

        /// <summary>
        /// 壁に衝突した時の処理を行う関数
        /// </summary>
        /// <param name="collisionCollider">衝突したコライダーを参照する変数</param>
        private void OnCollisionEnter(Collision collisionCollider)
        {
            // もし衝突したオブジェクトがNPC管理クラスを持っている場合
            if (collisionCollider.gameObject.TryGetComponent<NPCController>(out NPCController npc))
            {
                npc.IsGroup = false;
                npc.CurrentSpeed = 0f;
                npc.transform.localRotation = Quaternion.Euler(0f, _moveRotateValue, 0f);
            }

            // もし衝突したオブジェクトがプレイヤー管理クラスを持っている場合
            if (collisionCollider.gameObject.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.CurrentSpeed = 0f;
                player.transform.localRotation = Quaternion.Euler(0f, _moveRotateValue, 0f);
            }
        }
    }
}
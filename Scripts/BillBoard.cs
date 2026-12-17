using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// ビルボードを行うクラス
    /// </summary>
    public class BillBoard : MonoBehaviour
    {
        /// <summary>
        /// カメラの位置を参照する変数
        /// </summary>
        private Transform _mainCameraTransform;

        /// <summary>
        /// カメラを見る際の目標座標を参照する変数
        /// </summary>
        private Vector3 _lookTargetPosition;

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Start()
        {
            _mainCameraTransform = Camera.main.transform;
        }

        /// <summary>
        /// 毎フレーム処理を行う関数
        /// </summary>
        private void Update()
        {
            // カメラの方に向く関数を呼び出す
            LookCamera();
        }

        /// <summary>
        /// カメラの方に向く関数
        /// </summary>
        private void LookCamera()
        {
            _lookTargetPosition = _mainCameraTransform.position;
            // 常にカメラに背を向けるように座標を設定
            transform.forward = transform.position - _lookTargetPosition;
        }
    }
}
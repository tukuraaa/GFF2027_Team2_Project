using PESDISASTER;
using UnityEngine;

namespace AtsumareGyogun
{
    [Tooltip("敵NPCをロックオンする機能を持つクラス")]
    public class LockOnEnemy : MonoBehaviour
    {
        // --- 外部参照 -------------------------------------------------------------------------------------------------------------------------
        // --- ロックオン関係 ------------------------------------------------------------------------------------------------------------------
        [SerializeField, Tooltip("ロックオン機能（ILockOnSource）を持つオブジェクト。未設定なら、このコンポーネントと同じオブジェクトから探す")]
        private GameObject _lockOnSourceObject;

        [SerializeField, Tooltip("検知状態を視覚的に伝えるためのUI")]
        private Transform _scanUI;

        [SerializeField, Min(0f), Tooltip("ロックオンの入力中に、狭める視野角（度）")]
        private float _lockOnFovReduction = 10f;
        [SerializeField, Min(0.01f), Tooltip("視野角が変わるまでの時間（秒）")]
        private float _lockOnFovSmoothTime = 0.2f;
        [SerializeField, Min(0.01f), Tooltip("通常のカメラから、敵NPCを中央に映すカメラへ切り替わる（戻る）までの時間（秒）")]
        private float _lockOnTransitionTime = 0.4f;
        [SerializeField, Min(0f), Tooltip("ロックオン中に、プレイヤーが敵NPCの方へ向く速さ（度/秒）。0なら、プレイヤーは向きを変えない")]
        private float _lockOnPlayerTurnSpeed = 360f;

        [Tooltip("ロックオン中の敵NPCを画面中央に映すカメラ回転を保持する変数")]
        public Quaternion LockCameraRotation = Quaternion.identity;
        [Tooltip("カメラの目標回転を保持する変数")]
        public Quaternion CameraTargetRotation;

        [Tooltip("カメラの注視位置の目標を保持する変数")]
        public Vector3 CameraPivotTarget;

        [SerializeField, Tooltip("ロックオン中に、カメラを持ち上げる高さ。プレイヤーが、画面中央の敵NPCに重ならないようにする")]
        public float LockOnCameraHeight = 1.0f;
        [Tooltip("通常のカメラ（0）と、敵NPCを映すカメラ（1）の切り替え具合を保持する変数")]
        public float LockBlend = 0f;
        [Tooltip("ロックオンしていない時の、通常の視野角を保持する変数")]
        public float DefaultFieldOfView;
        [Tooltip("イージング中の現在の視野角を保持する変数")]
        public float CurrentFieldOfView;

        [Tooltip("ロックオン中の敵NPCがいるかどうかを示すフラグ")]
        public bool IsLockTarget = false;

        // --- 内部データ -------------------------------------------------------------------------------------------------------------------------
        // --- ロックオン関係 -------------------------------------------------------------------------
        [Tooltip("ロックオン機能（敵NPCの検知・ロックオン対象の保持）を参照するインターフェース")]
        private ILockOnSource _lockOnSource;

        [Tooltip("ロックオン中の敵NPCの位置を保持する変数")]
        private Vector3 _lockTargetPosition;
        [Tooltip("プレイヤーから敵NPCへの方向を保持する変数")]
        private Vector3 _playerToTargetDirection;
        [Tooltip("カメラの注視位置から敵NPCへの方向を保持する変数")]
        private Vector3 _pivotToTargetDirection;
        [Tooltip("敵NPCを向く回転のオイラー角度を保持する変数")]
        private Vector3 _lockEuler;

        [Tooltip("ロックオンの入力が続いているかどうかを示すフラグ")]
        private bool _isLockOnInput = false;

        [Tooltip("切り替え具合の速度キャッシュを保持する変数")]
        private float _lockBlendVelocity = 0f;
        [Tooltip("視野角の速度キャッシュを保持する変数")]
        private float _fieldOfViewVelocity = 0f;
        [Tooltip("目標の視野角を保持する変数")]
        private float _targetFieldOfView;
        [Tooltip("敵NPCを向くための、左右の角度を保持する変数")]
        private float _lockYaw;
        [Tooltip("敵NPCを向くための、上下の角度を保持する変数")]
        private float _lockPitch;

        // --- 定数 -----------------------------------------------------------------------------------------------------------------------------------------------
        // --- ロックオン関係 ---------------------------------------------------
        [Tooltip("ロックオン中に狭めた後の、視野角の下限値（度）")]
        private const float MinFieldOfView = 2f;

        /// <summary>
        /// 初期設定を行うメソッド
        /// </summary>
        private void Start()
        {
            // すでにコードから InitLockOn されている場合は、何もしない
            if (_lockOnSource != null) { return; }

            // ロックオン機能を持つオブジェクトから、インターフェースを取得する
            // 未設定の場合は、自分と同じオブジェクトから探す
            if (_lockOnSourceObject == null) { _lockOnSourceObject = gameObject; }
            InitLockOn(_lockOnSourceObject.GetComponent<ILockOnSource>());

            // 最初は非表示
            UIGeneralManager.Instance.SetActiveChildUI(false, _scanUI);
        }

        /// <summary>
        /// ロックオン機能を設定する関数
        /// </summary>
        /// <param name="source">ロックオン機能を参照するインターフェースを参照する変数</param>
        public void InitLockOn(ILockOnSource source)
        {
            if (source == null)
            {
                Debug.LogWarning("PlayerController.InitLockOn: ILockOnSource が見つかりません。ロックオンは使えません");
                return;
            }

            _lockOnSource = source;
        }

        /// <summary>
        /// ロックオンの入力状態を設定し、ロックオン機能をオン・オフする関数
        /// </summary>
        /// <param name="isOn">ロックオンの入力が続いているかどうかを指定するフラグ変数</param>
        public void SetLockOnInput(bool isOn)
        {
            _isLockOnInput = isOn;

            UIGeneralManager.Instance.SetActiveChildUI(isOn, _scanUI);

            // スキャン（敵NPCの検知とロックオン）を、オン・オフする
            if (_lockOnSource != null) { _lockOnSource.SetLockOnActive(isOn); }
        }

        /// <summary>
        /// ロックオン中の敵NPCがいるかを確認し、いれば位置を取得する関数
        /// </summary>
        public void UpdateLockOnTarget()
        {
            // 入力が続いていて、ロックオン中の敵NPCがいる場合だけ、位置を取得する
            IsLockTarget = _isLockOnInput && _lockOnSource != null && _lockOnSource.TryGetLockedTargetPosition(out _lockTargetPosition);
        }

        /// <summary>
        /// ロックオン中の敵NPCの方へプレイヤーの向きを近づけるメソッド
        /// </summary>
        /// <param name="rigidbody">対象のRigidBody</param>
        /// <param name="cameraPitch">対象のカメラピッチ度</param>
        /// <param name="targetRotation">対象の向き</param>
        /// <param name="rotationX">対象のX軸回転</param>
        /// <param name="rotationY">対象のY軸回転</param>
        /// <param name=""></param>
        public void TurnToLockTarget(Rigidbody rigidbody, Vector2 cameraPitch, Quaternion targetRotation, float rotationX, float rotationY)
        {
            // プレイヤーから敵NPCへの方向を求める
            _playerToTargetDirection = _lockTargetPosition - rigidbody.position;

            // 敵NPCがほぼ重なっていて、方向を決められない場合は、向きを変えない
            if (_playerToTargetDirection.sqrMagnitude < 0) { return; }

            // 敵NPCを向く回転から、左右・上下の角度を求める
            _lockEuler = Quaternion.LookRotation(_playerToTargetDirection).eulerAngles;
            _lockYaw = _lockEuler.y;
            // オイラー角は0〜360で返るため、-180〜180に変換する
            _lockPitch = Mathf.DeltaAngle(0f, _lockEuler.x);

            // 旋回速度ぶんだけ、敵NPCの向きへ近づける
            rotationY = Mathf.MoveTowardsAngle(rotationY, _lockYaw, _lockOnPlayerTurnSpeed * Time.deltaTime);
            rotationX = Mathf.MoveTowardsAngle(rotationX, _lockPitch, _lockOnPlayerTurnSpeed * Time.deltaTime);

            // 上下の角度を、指定の角度に制限
            rotationX = Mathf.Clamp(rotationX, cameraPitch.x, cameraPitch.y);

            // 対象のプレイヤー回転を設定
            targetRotation = Quaternion.Euler(rotationX, rotationY, 0f);
        }

        /// <summary>
        /// 通常のカメラと敵NPCを映すカメラの切り替え具合を更新するメソッド
        /// </summary>
        /// <param name="cameraPivot">対象のカメラ注視位置</param>
        public void UpdateLockBlend(Vector3 cameraPivot)
        {
            if (IsLockTarget)
            {
                // 注視位置から敵NPCへの方向を向く回転を求める
                _pivotToTargetDirection = _lockTargetPosition - cameraPivot;

                // 方向を決められないほど近い場合は、前回の回転のままにする
                if (_pivotToTargetDirection.sqrMagnitude >= 0) { LockCameraRotation = Quaternion.LookRotation(_pivotToTargetDirection); }
            }

            // ロックオン中は1、そうでなければ0へ、滑らかに近づける（切り替わる時も、戻る時も、滑らかに遷移する）
            LockBlend = Mathf.SmoothDamp(LockBlend, IsLockTarget ? 1f : 0f, ref _lockBlendVelocity, _lockOnTransitionTime);
        }

        /// <summary>
        /// 視野角を目標の視野角へ滑らかに追従させるメソッド
        /// </summary>
        /// <param name="mainCamera">対象のメインカメラ</param>
        public void SmoothFieldOfView(Camera mainCamera)
        {
            _targetFieldOfView = _isLockOnInput ? Mathf.Max(DefaultFieldOfView - _lockOnFovReduction, MinFieldOfView) : DefaultFieldOfView;
            CurrentFieldOfView = Mathf.SmoothDamp(CurrentFieldOfView, _targetFieldOfView, ref _fieldOfViewVelocity, _lockOnFovSmoothTime);

            // 変わっていない間は、カメラの設定を更新しない（更新すると、投影の再計算が走るため）
            if (Mathf.Approximately(mainCamera.fieldOfView, CurrentFieldOfView)) { return; }

            mainCamera.fieldOfView = CurrentFieldOfView;
        }
    }
}
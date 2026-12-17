using AtsumareGyo;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AtsumareGyogun
{
    [Tooltip("プレイヤーの操作を管理するクラス")]
    public class PlayerController : MonoBehaviour, IDamageable, IGetStunInfo
    {
        // --- 外部参照 -----------------------------------------------------------------------------------------------------------------------------------------------
        // --- クラス登録 -------------------------------------------------------
        [SerializeField, Tooltip("アウトラインをかけるクラス")]
        private OutlineLighter _outlineLighter;
        [SerializeField, Tooltip("ロックオン機能を行うクラス")]
        private LockOnEnemy _lockOnEnemy;

        /// <summary>
        /// 移動速度の滑らかさ（SmoothDampの所要時間・秒）を参照する定数
        /// </summary>
        private const float SpeedSmoothTime = 0.5f;

        /// <summary>
        /// メインカメラを参照する変数
        /// </summary>
        [Header("参照")]
        [SerializeField]
        private Camera _mainCamera;
        /// <summary>
        /// プレイヤー内のメインカメラ注視位置を参照する変数
        /// </summary>
        [SerializeField]
        private Transform _mainCameraTransform;

        /// <summary>
        /// スタン時のエフェクトを参照する変数
        /// </summary>
        [SerializeField]
        private GameObject _stunEffect;

        /// <summary>
        /// タックル時のエフェクトを参照する変数
        /// </summary>
        [SerializeField]
        private ParticleSystem _tackleEffect;

        /// <summary>
        /// プレイヤーのBoxColliderを参照する変数（壁判定に使う）
        /// </summary>
        public BoxCollider PlayerCollider;

        /// <summary>
        /// 敵エネミーのレイヤーを参照する変数
        /// </summary>
        [Header("レイヤー")]
        [SerializeField]
        private LayerMask _enemyLayer;
        /// <summary>
        /// ステージオブジェクトのレイヤーを参照する変数
        /// </summary>
        [SerializeField]
        private LayerMask _stageObjectLayer;

        /// <summary>
        /// プレイヤーの移動速度を参照する変数
        /// </summary>
        [Header("移動")]
        [SerializeField]
        private float _moveSpeed = 8.0f;

        /// <summary>
        /// タックル時の移動速度倍率を参照する変数
        /// </summary>
        [Header("タックル")]
        [SerializeField]
        private float _tackleSpeedMultiplier = 4.0f;
        /// <summary>
        /// タックル動作の持続時間を参照する変数
        /// </summary>
        [SerializeField]
        private float _tackleTime = 0.5f;
        /// <summary>
        /// タックル動作のクールダウン時間を参照する変数
        /// </summary>
        [SerializeField]
        private float _tackleCoolTime = 2.0f;

        /// <summary>
        /// マウスの感度を参照する変数
        /// </summary>
        [Header("視点入力")]
        [SerializeField]
        private float _mouseSensitivity = 15.0f;
        /// <summary>
        /// ゲームパッドの感度を参照する変数
        /// </summary>
        [SerializeField]
        private float _controllerSensitivity = 150.0f;
        /// <summary>
        /// 現在の入力デバイスがゲームパッドかどうかを保持するフラグ
        /// </summary>
        [SerializeField]
        private bool _isGamepad = false;

        /// <summary>
        /// カメラの上下回転の制限角度を参照する変数
        /// </summary>
        [Header("カメラ")]
        [SerializeField]
        private Vector2 _cameraPitchLimit = new Vector2(-80f, 80f);
        /// <summary>
        /// カメラの追従の遅れ具合を参照する変数
        /// </summary>
        [SerializeField]
        private float _cameraSmoothTime = 0.3f;
        /// <summary>
        /// カメラ回転の追従の遅れ具合（時定数・秒）を参照する変数
        /// 値が大きいほど回転がゆっくり追従する
        /// </summary>
        [SerializeField]
        private float _cameraRotationSmoothTime = 0.1f;
        /// <summary>
        /// カメラの距離変化の追従の遅れ具合（秒）を参照する変数
        /// </summary>
        [SerializeField]
        private float _cameraZoomSmoothTime = 1.0f;
        /// <summary>
        /// カメラの距離を参照する変数
        /// </summary>
        public float CameraDistance = 5.0f;

        /// <summary>
        /// プレイヤー管理クラスのシングルトンインスタンスを参照する変数
        /// </summary>
        public static PlayerController Instance
        {
            get;
            private set;
        }

        /// <summary>
        /// プレイヤーの現在の移動速度を保持する変数
        /// </summary>
        public float CurrentSpeed;

        /// <summary>
        /// プレイヤーが操作可能かどうかを示すフラグを参照する変数
        /// falseの間は操作不能状態になる
        /// </summary>
        public bool IsCanMove = true;

        /// <summary>
        /// プレイヤーの移動状態を表す列挙型
        /// </summary>
        private enum MotionState
        {
            Stopping,
            Swimming
        }

        /// <summary>
        /// プレイヤーのRigidbodyコンポーネントを参照する変数
        /// </summary>
        private Rigidbody _rigidbody;

        /// <summary>
        /// プレイヤーの現在の移動状態を保持する変数
        /// </summary>
        private MotionState _motionState = MotionState.Stopping;

        // --- 入力 ---------------------------------------------------------------
        /// <summary>
        /// プレイヤーの視点操作入力を保持する変数
        /// </summary>
        private Vector2 _lookInput = Vector2.zero;
        /// <summary>
        /// プレイヤーの移動操作入力を保持する変数
        /// </summary>
        private Vector2 _moveInput = Vector2.zero;

        // --- 回転 ---------------------------------------------------------------
        /// <summary>
        /// プレイヤーの上下回転角度を保持する変数
        /// </summary>
        private float _rotationX = 0f;
        /// <summary>
        /// プレイヤーの左右回転角度を保持する変数
        /// </summary>
        private float _rotationY = 0f;
        /// <summary>
        /// プレイヤーの目標となる角度を参照する変数
        /// カメラの目標回転としても共用する
        /// </summary>
        private Quaternion _targetPlayerRotation;

        // --- 移動 ---------------------------------------------------------------
        /// <summary>
        /// プレイヤーのワールド空間での移動方向を参照する変数
        /// 入力が無くなった後も、慣性で進む方向として保持し続ける
        /// </summary>
        private Vector3 _worldMoveDirection;
        /// <summary>
        /// 慣性計算用の目標速度を参照する変数
        /// </summary>
        private float _targetSpeed = 0f;
        /// <summary>
        /// SmoothDamp用の速度変化量を参照する変数
        /// </summary>
        private float _speedSmoothVelocity = 10f;

        // --- タックル -----------------------------------------------------------
        /// <summary>
        /// タックルの突進方向（プレイヤーが向いている方向）を参照する変数
        /// </summary>
        private Vector3 _tackleDirection;

        /// <summary>
        /// タックル中かどうかを示すフラグを参照する変数
        /// </summary>
        private bool _isTackling = false;
        /// <summary>
        /// タックル可能かどうかを示すフラグを参照する変数
        /// </summary>
        private bool _isCanTackle = true;
        /// <summary>
        /// タックルの突進方向（長さ1）を参照する変数
        /// タックルを開始した瞬間にプレイヤーが向いていた方向で決まり、タックル中は変更しない
        /// </summary>
        // private Vector3 _tackleDirection;

        // --- スタン -------------------------------------------------------------
        /// <summary>
        /// 現在かかっているスタンの情報を保持する変数
        /// スタン中でなければ、秒数が0のスタン情報（default）になる
        /// </summary>
        private StunInfo _currentStunInfo;

        // --- カメラ -------------------------------------------------------------
        /// <summary>
        /// スムージング済みのカメラ注視位置を保持する変数
        /// </summary>
        private Vector3 _smoothedCameraPivot;
        /// <summary>
        /// SmoothDamp用のカメラ速度キャッシュを参照する変数
        /// </summary>
        private Vector3 _cameraVelocity = Vector3.zero;
        /// <summary>
        /// スムージング済みのカメラ回転を保持する変数
        /// </summary>
        private Quaternion _smoothedCameraRotation;
        /// <summary>
        /// イージング中の現在のカメラ距離を保持する変数
        /// </summary>
        private float _currentCameraDistance;
        /// <summary>
        /// SmoothDamp用のカメラ距離の速度キャッシュを保持する変数
        /// </summary>
        private float _cameraDistanceVelocity = 0f;

        // --- 初期化・入力まわり -------------------------------------------------
        /// <summary>
        /// 現在のオイラー角度を参照する変数
        /// </summary>
        private Vector3 _currentEuler;
        /// <summary>
        /// 最終的な感度を参照する変数
        /// </summary>
        private float _sensitivity;

        // --- 移動まわり ---------------------------------------------------------
        /// <summary>
        /// 操作入力時の方向を参照する変数
        /// </summary>
        private Vector3 _inputDirection;
        /// <summary>
        /// プレイヤーの移動ベクトル（方向 × 速さ）を参照する変数
        /// </summary>
        private Vector3 _moveVector;
        /// <summary>
        /// このステップで進みたい移動量を参照する変数
        /// </summary>
        private Vector3 _desiredMoveDelta;
        /// <summary>
        /// 壁を貫通しないように補正した、移動後の位置を参照する変数
        /// </summary>
        private Vector3 _safePosition;

        // --- カメラまわり -------------------------------------------------------
        /// <summary>
        /// カメラの座標を参照する変数
        /// </summary>
        private Vector3 _cameraPosition;
        /// <summary>
        /// カメラ回転の補間係数を参照する変数
        /// </summary>
        private float _rotationLerp;

        /// <summary>
        /// 移動入力があるかどうかを参照するプロパティ
        /// </summary>
        private bool HasMoveInput => _moveInput.magnitude > 0;

        /// <summary>
        /// カメラ関連の参照が揃っているかどうかを参照するプロパティ
        /// </summary>
        private bool HasCamera => _mainCamera != null && _mainCameraTransform != null;

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Awake()
        {
            if (Instance == null) { Instance = this; }
            else
            {
                // 重複インスタンスは以降の処理を走らせず破棄する
                enabled = false;
                Destroy(gameObject);
                return;
            }

            _rigidbody = GetComponent<Rigidbody>();

            // プレイヤーの角度を初期化する
            InitializeRotation();

            if (HasCamera)
            {
                // カメラをプレイヤーの子から切り離し、ワールド空間で独立して追従させる
                _mainCamera.transform.SetParent(null);
                // カメラ設定の初期化を行う
                InitializeCamera();
            }

            // カーソルを画面中央に固定して非表示にする
            LockCursor();

            // 最初はエフェクトを停止
            _stunEffect.SetActive(false);
            // 最初はエフェクトを停止
            _tackleEffect.Pause();

            // アウトラインをかける
            _outlineLighter.SetActiveHighlight(true);
        }

        /// <summary>
        /// 物理演算ごとの処理を行う関数
        /// </summary>
        private void FixedUpdate()
        {
            if (IsCanMove)
            {
                // --- 状態の更新 ---------------------------------------------------
                // プレイヤーの行動状態を決定する機能を呼び出し
                DetermineCurrentState();
                // プレイヤーの行動状態に応じて速度を更新する機能を呼び出し
                UpdateMotionState();

                // --- 回転・移動の適用 ---------------------------------------------
                // プレイヤーの回転を適用する機能を呼び出し
                ApplyRotation();
                // プレイヤー移動を行う機能を呼び出し
                ApplyMovement();

                // --- 視点・カメラの更新 -------------------------------------------
                // ロックオン中の敵NPCを確認する
                _lockOnEnemy.UpdateLockOnTarget();
                // 視点操作入力から目標角度を更新する
                UpdateLookAngle();
                // カメラの追従を呼び出し
                UpdateCamera();
            }
        }

        /// <summary>
        /// プレイヤーのロックオン入力を処理する関数
        /// ボタンを押している間だけ、ロックオン機能がオンになる
        /// </summary>
        /// <param name="context">Inputの状態を参照する変数</param>
        public void OnLockOn(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                // 操作不能中は、ロックオンを始められない
                if (!IsCanMove) { return; }

                _lockOnEnemy.SetLockOnInput(true);
            }
            // 離した時は、操作不能中でも、必ず解除する
            else if (context.canceled) { _lockOnEnemy.SetLockOnInput(false); }
        }

        /// <summary>
        /// 衝突判定を行う関数
        /// </summary>
        /// <param name="collision">衝突判定を参照する変数</param>
        private void OnCollisionEnter(Collision collision)
        {
            // タックル中に、敵レイヤーのオブジェクトへ衝突した場合のみ、攻撃処理を行う
            if (_isTackling && IsEnemyLayer(collision.gameObject.layer)) { Attack(collision); }
        }

        /// <summary>
        /// プレイヤーの視点操作入力を処理する関数
        /// </summary>
        /// <param name="context">Inputの状態を参照する変数</param>
        public void OnLook(InputAction.CallbackContext context)
        {
            // 入力値は操作不能中も常に更新しておく
            _lookInput = context.ReadValue<Vector2>();
            _isGamepad = context.control.device is Gamepad;
        }

        /// <summary>
        /// プレイヤーの移動操作入力を処理する関数
        /// </summary>
        /// <param name="context">Inputの状態を参照する変数</param>
        public void OnMove(InputAction.CallbackContext context)
        {
            // 入力値は操作不能中も常に更新しておく
            _moveInput = context.ReadValue<Vector2>();
        }

        /// <summary>
        /// プレイヤーのタックル入力を処理する関数
        /// </summary>
        /// <param name="context">Inputの状態を参照する変数</param>
        public void OnTackle(InputAction.CallbackContext context)
        {
            if (!IsCanMove) { return; }

            // もしボタンが入力されれば、タックル処理を発火
            if (context.performed) { InvokeTackle(); }
        }

        /// <summary>
        /// プレイヤーの角度を現在の向きに合わせて初期化する関数
        /// </summary>
        private void InitializeRotation()
        {
            _currentEuler = transform.eulerAngles;
            // オイラー角は0〜360で返るため-180〜180に変換し、Clampで角度が飛ぶのを防ぐ
            _rotationX = Mathf.DeltaAngle(0f, _currentEuler.x);
            _rotationY = _currentEuler.y;
            _targetPlayerRotation = Quaternion.Euler(_rotationX, _rotationY, 0f);
        }

        /// <summary>
        /// カーソルを画面中央に固定して非表示にする関数
        /// </summary>
        private void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>
        /// プレイヤーの現在の移動状態を判定する関数
        /// </summary>
        private void DetermineCurrentState()
        {
            // 移動入力があれば移動状態、無ければ停止状態にする
            if (HasMoveInput) { _motionState = MotionState.Swimming; }
            else { _motionState = MotionState.Stopping; }
        }

        /// <summary>
        /// プレイヤーの移動状態に応じて速度を更新する関数
        /// </summary>
        private void UpdateMotionState()
        {
            // タックル中は速度をタックル用の値に固定するため、更新しない
            if (_isTackling) { return; }

            switch (_motionState)
            {
                case MotionState.Stopping:

                    _targetSpeed = 0f;

                    break;

                case MotionState.Swimming:

                    // 指定の速度を設定
                    _targetSpeed = _moveSpeed * Mathf.Clamp01(_moveInput.magnitude);

                    break;
            }

            // 移動速度を滑らかにする
            CurrentSpeed = Mathf.SmoothDamp(CurrentSpeed, _targetSpeed, ref _speedSmoothVelocity, SpeedSmoothTime);
        }

        /// <summary>
        /// プレイヤーの回転をRigidbodyへ適用する関数
        /// </summary>
        private void ApplyRotation()
        {
            // 自身の角度を直接書き換えず、Rigidbody経由で回転させる
            _rigidbody.MoveRotation(_targetPlayerRotation);
        }

        /// <summary>
        /// プレイヤーの移動を適用する関数
        /// </summary>
        private void ApplyMovement()
        {
            // 入力・速度ともにほぼ無く、タックル中でもなければ、処理をスキップ
            if (!HasMoveInput && CurrentSpeed < 0 && !_isTackling) { return; }

            // 移動方向を更新する
            UpdateWorldMoveDirection();

            // 速度ベクトル（方向 × 速さ）から、このステップで進みたい移動量を求める
            _moveVector = _worldMoveDirection * CurrentSpeed;
            _desiredMoveDelta = _moveVector * Time.fixedDeltaTime;

            // 壁を貫通しないように移動する
            MoveWithWallCollision();
        }

        /// <summary>
        /// 入力と状態に応じて、ワールド空間での移動方向を更新する関数
        /// </summary>
        private void UpdateWorldMoveDirection()
        {
            // タックル中は、移動入力や視点操作に関わらず、開始時に決めた突進方向へ固定する（方向を曲げられない）
            if (_isTackling)
            {
                _worldMoveDirection = _tackleDirection;
                return;
            }

            // 入力がある間だけ、入力方向をもとに移動方向を更新する
            if (HasMoveInput)
            {
                _inputDirection = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
                // transform はまだ前回の物理ステップの姿勢のため、目標回転から方向を求める
                _worldMoveDirection = _targetPlayerRotation * _inputDirection;
            }
        }

        /// <summary>
        /// 壁にめり込まないように、Rigidbodyを移動させる関数
        /// </summary>
        private void MoveWithWallCollision()
        {
            // 壁判定クラスが無い場合は、壁判定をせずにそのまま移動する
            if (PlayerWallChecker.Instance == null)
            {
                _rigidbody.MovePosition(_rigidbody.position + _desiredMoveDelta);
                return;
            }

            // 壁にめり込んでいたら押し出し、壁を貫通しない範囲で進んだ後の位置を求める
            _safePosition = PlayerWallChecker.Instance.ResolvePosition(PlayerCollider, _stageObjectLayer, _rigidbody.position, _targetPlayerRotation, _desiredMoveDelta);

            // 壁を貫通しない位置へ、Rigidbodyを移動させる
            _rigidbody.MovePosition(_safePosition);
        }

        /// <summary>
        /// カメラの位置・回転を現在の目標値に合わせて初期化する関数
        /// </summary>
        private void InitializeCamera()
        {
            // --- イージング設定 ----------------------------------
            _smoothedCameraPivot = _mainCameraTransform.position;
            _smoothedCameraRotation = _targetPlayerRotation;
            _cameraVelocity = Vector3.zero;

            // --- 初期距離はイージングせず、そのまま設定する ---
            _currentCameraDistance = CameraDistance;
            _cameraDistanceVelocity = 0f;
            // -----------------------------------------------------

            // ロックオンしていない時の、通常の視野角を保存する
            _lockOnEnemy.DefaultFieldOfView = _mainCamera.fieldOfView;
            _lockOnEnemy.CurrentFieldOfView = _lockOnEnemy.DefaultFieldOfView;

            // カメラの座標を更新する
            ApplyCameraTransform();
        }

        /// <summary>
        /// 視点操作入力から、プレイヤーの目標角度を更新する関数
        /// </summary>
        private void UpdateLookAngle()
        {
            // タックル中は視点操作を受け付けない（プレイヤーの向きが突進方向からずれないようにする）
            if (_isTackling) { return; }

            // ロックオン中は視点操作を受け付けず、敵NPCの方へ向く
            if (_lockOnEnemy.IsLockTarget)
            {
                _lockOnEnemy.TurnToLockTarget(_rigidbody, _cameraPitchLimit, _targetPlayerRotation, _rotationX, _rotationY);
                return;
            }

            // ゲームパッドは入力が速度なのでdeltaTimeを掛け、マウスは入力が移動量なので掛けない
            _sensitivity = _isGamepad ? _controllerSensitivity * Time.deltaTime : _mouseSensitivity;

            _rotationY += _lookInput.x * _sensitivity;
            _rotationX -= _lookInput.y * _sensitivity;

            // X軸回転を指定の角度に制限
            _rotationX = Mathf.Clamp(_rotationX, _cameraPitchLimit.x, _cameraPitchLimit.y);

            // 対象のプレイヤー回転を設定
            _targetPlayerRotation = Quaternion.Euler(_rotationX, _rotationY, 0f);
        }



        /// <summary>
        /// カメラの回転・注視位置・距離を滑らかに追従させる関数
        /// </summary>
        private void UpdateCamera()
        {
            if (!HasCamera) { return; }

            // 通常のカメラと、敵NPCを映すカメラの切り替え具合を更新
            _lockOnEnemy.UpdateLockBlend(_mainCameraTransform.position);

            // カメラ回転の追従
            SmoothCameraRotation();
            // カメラ注視位置の追従
            SmoothCameraPivot();
            // カメラ距離の追従
            SmoothCameraDistance();
            // 視野角の追従
            _lockOnEnemy.SmoothFieldOfView(_mainCamera);

            // スムージング後の注視位置・回転から、カメラの最終的な姿勢を決定
            ApplyCameraTransform();
        }

        /// <summary>
        /// カメラ回転を目標回転へ滑らかに追従させる関数
        /// </summary>
        private void SmoothCameraRotation()
        {
            // 通常のカメラ回転（プレイヤーの向き）と、敵NPCを映すカメラ回転を、切り替え具合で混ぜて、目標回転にする
            // ロックオンしていない間は、切り替え具合が0なので、プレイヤーの向きそのままになる
            _lockOnEnemy.CameraTargetRotation = Quaternion.Slerp(_targetPlayerRotation, _lockOnEnemy.LockCameraRotation, _lockOnEnemy.LockBlend);

            // 指数減衰による補間係数（1 - e^(-経過時間 / 時定数)）を求める
            _rotationLerp = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(_cameraRotationSmoothTime, 0));
            _smoothedCameraRotation = Quaternion.Slerp(_smoothedCameraRotation, _lockOnEnemy.CameraTargetRotation, _rotationLerp);
        }

        /// <summary>
        /// カメラ注視位置をプレイヤー内の注視位置へ滑らかに追従させる関数
        /// </summary>
        private void SmoothCameraPivot()
        {
            // ロックオン中は、注視位置を持ち上げる
            _lockOnEnemy.CameraPivotTarget = _mainCameraTransform.position + Vector3.up * (_lockOnEnemy.LockOnCameraHeight * _lockOnEnemy.LockBlend);

            _smoothedCameraPivot = Vector3.SmoothDamp
            (
                _smoothedCameraPivot,
                _lockOnEnemy.CameraPivotTarget,
                ref _cameraVelocity,
                _cameraSmoothTime
            );
        }

        /// <summary>
        /// カメラ距離を目標の距離へ滑らかに追従させる関数
        /// </summary>
        private void SmoothCameraDistance()
        {
            _currentCameraDistance = Mathf.SmoothDamp(_currentCameraDistance, CameraDistance, ref _cameraDistanceVelocity, _cameraZoomSmoothTime);
        }

        /// <summary>
        /// スムージング済みの注視位置・回転をカメラへ反映する関数
        /// </summary>
        private void ApplyCameraTransform()
        {
            // 位置もスムージング後の回転から求める
            _cameraPosition = _smoothedCameraPivot - _smoothedCameraRotation * Vector3.forward * _currentCameraDistance;
            // イージング設定をメインカメラに反映
            _mainCamera.transform.SetPositionAndRotation(_cameraPosition, _smoothedCameraRotation);
        }

        /// <summary>
        /// プレイヤータックル動作を発火する関数
        /// </summary>
        private void InvokeTackle()
        {
            if (!_isCanTackle) { return; }

            // タックルの処理・演出を行うコルーチンを呼び出す
            StartCoroutine(TackleCoroutine());
        }

        /// <summary>
        /// プレイヤータックル動作処理を行うコルーチン
        /// </summary>
        /// <returns></returns>
        private IEnumerator TackleCoroutine()
        {
            if (_isTackling || _targetSpeed <= 0f) { yield break; }

            // タックルを開始する
            BeginTackle();

            // タックルの持続時間が経過するまで待つ
            yield return new WaitForSeconds(_tackleTime);

            // タックルを終了する
            EndTackle();
        }

        /// <summary>
        /// タックルの開始処理（突進方向の決定・瞬時加速・NPCへの合図・演出）を行う関数
        /// </summary>
        private void BeginTackle()
        {
            AudioManager.Instance.PlaySE("Tackle");

            // 突進方向を、タックルを開始した瞬間にプレイヤーが向いている方向で決める（以降は変更しない）
            // transform はまだ前回の物理ステップの姿勢のため、目標回転から方向を求める
            _tackleDirection = _targetPlayerRotation * Vector3.forward;

            _isTackling = true;
            // SmoothDampの速度キャッシュが残っていると加減速が乱れるためリセットする
            _speedSmoothVelocity = 0f;
            // 現在の速度を直接一気に跳ね上げて瞬時加速する
            CurrentSpeed = _moveSpeed * _tackleSpeedMultiplier;

            // 群れのNPCにもタックルの開始を伝える
            NotifyTackleToNpcs();

            _tackleEffect.Play();
        }

        /// <summary>
        /// タックルの終了処理（速度のリセット・クールダウンの開始）を行う関数
        /// </summary>
        private void EndTackle()
        {
            // プレイヤー自身の移動速度も通常の速度にリセットする
            CurrentSpeed = _moveSpeed * Mathf.Clamp01(_moveInput.magnitude);
            _speedSmoothVelocity = 0f;

            _isTackling = false;

            _tackleEffect.Stop();

            // クールダウン処理を開始
            InvokeCoolDown();
        }

        private void NotifyTackleToNpcs()
        {
            if (FishGroupManager.Instance == null) { return; }

            // 群れの全NPCに、プレイヤーと同じ突進方向と一緒に『タックル突撃開始』の合図を送り、同じ方向へ一直線に突進させる
            foreach (NPCController npc in FishGroupManager.Instance.GroupNPCList) { npc.StartTackle(_tackleTime, _tackleSpeedMultiplier, _tackleDirection); }
        }

        /// <summary>
        /// タックル動作のクールダウン処理を発火する関数
        /// </summary>
        private void InvokeCoolDown()
        {
            // タックルのクールダウン処理・演出を行うコルーチン呼び出し
            StartCoroutine(TackleCoolDown());
        }

        /// <summary>
        /// タックル動作のクールダウン処理を行うコルーチン
        /// </summary>
        /// <returns></returns>
        private IEnumerator TackleCoolDown()
        {
            _isCanTackle = false;
            yield return new WaitForSeconds(_tackleCoolTime);
            _isCanTackle = true;
        }

        /// <summary>
        /// ダメージを与えられる関数
        /// </summary>
        /// <param name="info">攻撃詳細を参照する変数</param>
        public void TakeDamage(AttackInfo info)
        {
            // 攻撃詳細にはスタン秒数しか無いので、ノックバックの距離は0として、スタンの内容にまとめる
            Stun(info.StunTime);
        }

        /// <summary>
        /// 現在かかっているスタンの情報を返す関数
        /// 敵NPCでは「与えるスタンの情報」を返すが、プレイヤーでは「かかっているスタンの情報」を返す
        /// スタン中でなければ、秒数が0のスタン情報を返す（秒数が0より大きければスタン中）
        /// </summary>
        /// <returns>現在かかっているスタンの情報</returns>
        public StunInfo GetStunInfo()
        {
            return _currentStunInfo;
        }

        /// <summary>
        /// スタンを行う関数
        /// </summary>
        /// <param name="stunInfo">スタンの内容（秒数・ノックバックの距離）を参照する変数</param>
        private void Stun(float stunDuration)
        {
            StartCoroutine(StunCoroutine(stunDuration));
        }

        /// <summary>
        /// スタン状態の処理を行うコルーチン
        /// </summary>
        /// <param name="stunDuration">スタンの持続時間</param>
        /// <returns></returns>
        private IEnumerator StunCoroutine(float stunDuration)
        {
            if (!IsCanMove) { yield break; }

            // --- スタン開始 ---------------------------------------------------
            IsCanMove = false;
            // スタンのエフェクトを再生
            _stunEffect.SetActive(true);

            yield return new WaitForSeconds(stunDuration);

            // --- スタン終了 ---------------------------------------------------
            // スタンのエフェクトを停止
            _stunEffect.SetActive(false);
            IsCanMove = true;
        }

        /// <summary>
        /// 指定したレイヤーが敵エネミーのレイヤーかどうかを判定する関数
        /// </summary>
        /// <param name="layer">判定するレイヤー番号</param>
        /// <returns>敵エネミーのレイヤーかどうか</returns>
        private bool IsEnemyLayer(int layer)
        {
            // LayerMaskはビットマスクなので、レイヤー番号をビットに変換して判定する
            return (_enemyLayer.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// 攻撃を行う関数
        /// </summary>
        /// <param name="collision">衝突判定を参照する変数</param>
        private void Attack(Collision collision)
        {
            // 撃退に必要な魚群数の情報を持たない相手は、攻撃の対象外
            if (!collision.gameObject.TryGetComponent<IMinimumRepelNum>(out var minNum)) { return; }

            // 今の魚群数で撃退可能ならダメージを与え、不可能ならタックル失敗の処理を行う
            if (CanRepel(minNum))
            {
                DamageEnemy(collision);
            }
            else
            {
                HandleRepelFailure(collision);
            }
        }

        /// <summary>
        /// 今の魚群数で、相手を撃退可能かどうかを判定する関数
        /// </summary>
        /// <param name="minNum">撃退に必要な最低魚群数を持つ相手</param>
        /// <returns>撃退可能かどうか</returns>
        private bool CanRepel(IMinimumRepelNum minNum)
        {
            // 今の魚群数が、撃退に必要な最低数以上なら撃退可能
            return FishGroupManager.Instance.CurrentGroupFishAmount - minNum.MinimumRepelNum >= 0;
        }

        /// <summary>
        /// 衝突した相手へ、魚群数分のダメージを与える関数
        /// </summary>
        /// <param name="collision">衝突判定を参照する変数</param>
        private void DamageEnemy(Collision collision)
        {
            // ダメージ処理を行う継承を持たない相手は、何もしない
            if (!collision.gameObject.TryGetComponent<IDamageable>(out var damageable)) { return; }

            // 魚群数分ダメージデータを作成
            var info = new AttackInfo(FishGroupManager.Instance.CurrentGroupFishAmount, 0f);
            // ダメージ処理
            damageable.TakeDamage(info);
        }

        /// <summary>
        /// 撃退に失敗した場合の処理を行う関数（スタン・ノックバック情報の取得）
        /// </summary>
        /// <param name="collision">衝突判定を参照する変数</param>
        private void HandleRepelFailure(Collision collision)
        {
            // スタン情報を持たない相手は、何もしない
            if (!collision.gameObject.TryGetComponent<IGetStunInfo>(out var getStun)) { return; }

            // スタン発生に必要な情報（秒数・ノックバック距離）を取得する
            var stunInfo = getStun.GetStunInfo();

            Stun(stunInfo.Duration);
        }
    }
}
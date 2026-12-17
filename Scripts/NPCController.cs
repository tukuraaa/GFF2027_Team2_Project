using AtsumareGyo;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// NPCの動きを管理するクラス
    /// 通常行動・魚群行動（Boid）・タックル突撃の3つの行動パターンを持つ
    /// </summary>
    public class NPCController : MonoBehaviour, IDamageable
    {
        [SerializeField, Tooltip("アウトラインをかけるクラス")]
        private OutlineLighter _outlineLighter;

        [SerializeField]
        private ParticleSystem _joinEffect;

        // --- 共通 --------------------------------------------------------------
        /// <summary>
        /// 速度・移動量を「ゼロ」とみなす閾値を参照する定数
        /// </summary>
        private const float ZeroThreshold = 0.0001f;
        /// <summary>
        /// NPC移動速度の滑らかさ（SmoothDampの所要時間・秒）を参照する定数
        /// </summary>
        private const float SpeedSmoothTime = 0.2f;
        /// <summary>
        /// NPCの移動力の閾値を参照する定数
        /// </summary>
        private const float MovePowerThreshold = 0.01f;
        /// <summary>
        /// NPCが移動している間の移動力を参照する定数
        /// </summary>
        private const float MovePowerMoving = 1.0f;
        /// <summary>
        /// NPCが停止している間の移動力を参照する定数
        /// </summary>
        private const float MovePowerStopped = 0.0f;
        /// <summary>
        /// NPCの方向転換にかかる時間（秒）を参照する定数
        /// </summary>
        private const float RotateDuration = 1.0f;
        /// <summary>
        /// 壁検知・Boidアルゴリズムの更新間隔（フレーム数）を参照する定数
        /// </summary>
        private const int UpdateInterval = 10;
        /// <summary>
        /// プレイヤータグ名を参照する定数
        /// </summary>
        private const string PlayerTagName = "Player";

        // --- 通常行動（壁回避）-------------------------------------------------
        /// <summary>
        /// 通常行動時の、左右斜め前方のレイを振る角度を参照する定数
        /// </summary>
        private const float NormalSideRayAngle = 30f;
        /// <summary>
        /// 左右斜め前方のレイの検知距離倍率を参照する定数（前方の検知距離に対する割合）
        /// </summary>
        private const float SideRayDistanceMultiplier = 0.8f;
        /// <summary>
        /// 壁を避ける際に、壁から離れる成分（法線）をどれだけ足すかを参照する定数
        /// </summary>
        private const float WallAvoidPush = 1.0f;
        /// <summary>
        /// 壁に当たった後、壁沿いに滑らせる最大回数を参照する定数
        /// </summary>
        private const int MaxSlideIterations = 3;
        /// <summary>
        /// 方向転換の向きを、壁に向かない向きになるまで選び直す最大回数を参照する定数
        /// </summary>
        private const int MaxWanderRetry = 3;

        // --- 魚群行動 ----------------------------------------------------------
        /// <summary>
        /// Boidアルゴリズムで近傍チェックする最大数を参照する定数
        /// </summary>
        private const int MaxCheckCount = 35;
        /// <summary>
        /// 分離の計算対象にする、仲間との距離の二乗値の下限を参照する定数
        /// </summary>
        private const float MinSeparationSqrDist = 0.0001f;
        /// <summary>
        /// 魚群行動時の、左右斜め前方のレイを振る角度を参照する定数
        /// </summary>
        private const float BoidSideRayAngle = 30f;
        /// <summary>
        /// 魚群行動時の、左右斜め前方で壁を検知した際の回避ベクトル倍率を参照する定数
        /// </summary>
        private const float BoidAvoidanceVectorMultiplier = 0.5f;

        /// <summary>
        /// 壁・地面など、障害物として扱うレイヤーマスクを参照する変数
        /// 通常行動・魚群行動の両方で使う
        /// </summary>
        [Header("壁の判定")]
        [SerializeField]
        private LayerMask _obstacleLayer;
        /// <summary>
        /// 壁との間に必ず空けておく距離（NPCの体の半径）を参照する変数
        /// 通常行動時は、NPCの中心がこの距離より壁に近づかない
        /// </summary>
        [SerializeField, Tooltip("壁との間に必ず空ける距離（NPCの体の半径）")]
        private float _bodyRadius = 0.5f;
        /// <summary>
        /// 障害物回避の検知距離を参照する変数
        /// </summary>
        [SerializeField, Tooltip("障害物を検知する距離")]
        private float _avoidanceDistance = 4.0f;

        /// <summary>
        /// NPCの通常時の回転角度を参照する変数
        /// </summary>
        [Header("通常行動")]
        [SerializeField]
        private float _normalMoveRotationRange = 180f;
        /// <summary>
        /// NPC通常行動時の移動速度を参照する変数
        /// </summary>
        [SerializeField, Tooltip("NPC通常行動時の移動速度")]
        private float _normalMoveSpeed = 4.0f;
        /// <summary>
        /// 次の行動までの待機時間を参照する変数
        /// </summary>
        [SerializeField]
        private float _nextMoveTime = 2.0f;
        /// <summary>
        /// 通常行動時に、壁を避けるために旋回する速さ（度/秒）を参照する変数
        /// </summary>
        [SerializeField, Tooltip("壁を避けるときの旋回速度（度/秒）")]
        private float _wallAvoidTurnSpeed = 180f;

        /// <summary>
        /// 障害物回避の速度を参照する変数
        /// </summary>
        [Header("魚群行動")]
        [SerializeField, Tooltip("障害物回避の速度")]
        private float _avoidanceSpeed = 5.0f;
        /// <summary>
        /// NPC魚群行動時の追従速度倍率を参照する変数
        /// </summary>
        [Tooltip("NPC魚群行動時の追従速度倍率")]
        public float CohesionSpeedMultiplier = 1.0f;

        /// <summary>
        /// タックル突撃時の移動速度を参照する変数
        /// </summary>
        [Header("タックル")]
        [SerializeField]
        private float _tackleMoveSpeed = 15.0f;
        /// <summary>
        /// タックル動作の滑らかさを参照する変数
        /// </summary>
        [SerializeField]
        private float _tackleSmoothSpeed = 20.0f;

        /// <summary>
        /// NPCの現在の移動速度を参照する変数
        /// </summary>
        public float CurrentSpeed;
        /// <summary>
        /// NPCが移動可能かどうかを参照する変数
        /// </summary>
        public bool IsCanMove = true;
        /// <summary>
        /// NPCが魚群になったかどうかを参照する変数
        /// </summary>
        public bool IsGroup = false;

        /// <summary>
        /// NPCの移動状態を表す列挙型
        /// </summary>
        private enum MotionState
        {
            Stopping,
            Swimming
        }

        // --- 通常行動 -----------------------------------------------------------
        /// <summary>
        /// NPCの現在の移動状態を参照する変数
        /// </summary>
        private MotionState _motionState = MotionState.Stopping;

        // --- 通常行動 -----------------------------------------------------------
        /// <summary>
        /// NPCの移動を制御するコルーチンを参照する変数
        /// </summary>
        private Coroutine _moveCoroutine;
        /// <summary>
        /// 次の行動までの待機を行うためのキャッシュを参照する変数
        /// </summary>
        private WaitForSeconds _nextMoveWait;
        /// <summary>
        /// 方向転換が終わるまでの待機を行うためのキャッシュを参照する変数
        /// </summary>
        private WaitForSeconds _rotateWait;
        /// <summary>
        /// 通常行動時の、NPCの目標回転を参照する変数
        /// ランダムな方向転換と、壁を避ける旋回の両方がこの値を書き換える
        /// </summary>
        private Quaternion _normalTargetRotation;
        /// <summary>
        /// 通常行動時の、目標回転へ向かう旋回速度（度/秒）を保持する変数
        /// </summary>
        private float _normalTurnSpeed = 0f;
        /// <summary>
        /// NPCの目標移動速度を参照する変数
        /// </summary>
        private float _targetSpeed = 0f;
        /// <summary>
        /// SmoothDamp用の速度変化量を参照する変数
        /// </summary>
        private float _speedSmoothVelocity = 0f;
        /// <summary>
        /// NPCの移動力を参照する変数
        /// </summary>
        private float _movePower = MovePowerStopped;

        // --- 壁検知・魚群行動 ---------------------------------------------------
        /// <summary>
        /// 壁検知・Boidアルゴリズムの更新初期値（個体ごとに更新フレームをずらす値）を参照する変数
        /// </summary>
        private int _updateOffset = 0;
        /// <summary>
        /// NPCのBoidアルゴリズムの回転をキャッシュする変数
        /// </summary>
        private Quaternion _cachedBoidRotation;

        // --- タックル -----------------------------------------------------------
        /// <summary>
        /// NPCがタックル突撃中かどうかを示すフラグを参照する変数
        /// </summary>
        private bool _isTackling = false;
        /// <summary>
        /// タックルの突進方向（長さ1）を参照する変数
        /// タックルを開始した時に決まり、タックル中は変更しない
        /// </summary>
        private Vector3 _tackleDirection;
        /// <summary>
        /// タックル時の対象速度を参照する変数
        /// </summary>
        private float _targetTackleSpeed;
        /// <summary>
        /// タックル時の現在速度を参照する変数
        /// </summary>
        private float _currentTackleSpeed;

        // --- 壁検知（通常行動・魚群行動で共用）----------------------------------
        /// <summary>
        /// 障害物検知用のレイキャストの結果を参照する変数
        /// </summary>
        private RaycastHit _hit;
        /// <summary>
        /// NPCの左斜め前方のレイ方向を参照する変数
        /// </summary>
        private Vector3 _leftRayDir;
        /// <summary>
        /// NPCの右斜め前方のレイ方向を参照する変数
        /// </summary>
        private Vector3 _rightRayDir;

        // --- 通常行動：方向転換 -------------------------------------------------
        /// <summary>
        /// NPCランダム回転角度のピッチ値を参照する変数
        /// </summary>
        private float _randomPitch;
        /// <summary>
        /// NPCランダム回転角度のヨー値を参照する変数
        /// </summary>
        private float _randomYaw;
        /// <summary>
        /// NPCランダム回転角度のオフセットを参照する変数
        /// </summary>
        private Quaternion _randomRotationOffset;
        /// <summary>
        /// ランダムな方向転換の、目標の前方方向を参照する変数
        /// </summary>
        private Vector3 _wanderForward;

        // --- 通常行動：壁を避ける旋回 -------------------------------------------
        /// <summary>
        /// 検知した壁の法線（壁から空間側へ向かう向き）を参照する変数
        /// </summary>
        private Vector3 _wallNormal;
        /// <summary>
        /// 左右斜め前方のレイの検知距離を保持する変数
        /// </summary>
        private float _sideRayDistance;
        /// <summary>
        /// 進行方向から壁にぶつかる成分を取り除いた、壁に沿う方向を参照する変数
        /// </summary>
        private Vector3 _slideDirection;
        /// <summary>
        /// 壁から離れていく向きを参照する変数
        /// </summary>
        private Vector3 _avoidDirection;

        // --- 壁を貫通しない移動（通常行動・タックルで共用）---------------------
        /// <summary>
        /// NPCの移動ベクトル（方向 × 速さ）を参照する変数
        /// </summary>
        private Vector3 _moveVector;
        /// <summary>
        /// このフレームで進みたい移動量を参照する変数
        /// </summary>
        private Vector3 _desiredMoveDelta;
        /// <summary>
        /// 壁を考慮して実際に進める移動量の合計を保持する変数
        /// </summary>
        private Vector3 _resolvedDelta;
        /// <summary>
        /// まだ進めていない残りの移動量を保持する変数
        /// </summary>
        private Vector3 _remainingDelta;
        /// <summary>
        /// 残りの移動量の長さ（距離）を保持する変数
        /// </summary>
        private float _remainingDistance;
        /// <summary>
        /// レイを飛ばす基点の位置を参照する変数
        /// </summary>
        private Vector3 _castOrigin;
        /// <summary>
        /// レイを飛ばす方向（長さ1）を参照する変数
        /// </summary>
        private Vector3 _castDirection;
        /// <summary>
        /// 壁の手前まで進む移動ベクトルを参照する変数
        /// </summary>
        private Vector3 _stepDelta;
        /// <summary>
        /// 壁の手前まで進む距離を保持する変数
        /// </summary>
        private float _stepDistance;

        // --- 魚群行動 -----------------------------------------------------------
        /// <summary>
        /// グループ化されたNPCのリストを参照する変数
        /// </summary>
        private List<NPCController> _fishGroupNPCList;
        /// <summary>
        /// 群内のNPC操作管理クラスを参照する変数
        /// </summary>
        private NPCController _fishGroupNPC;
        /// <summary>
        /// NPCが群から離れようとする力の移動ベクトルを参照する変数
        /// </summary>
        private Vector3 _separationVector;
        /// <summary>
        /// NPCが群に集まろうとする力の移動ベクトルを参照する変数
        /// </summary>
        private Vector3 _cohesionVector;
        /// <summary>
        /// NPCが群と同じ動きをしようとする力の移動ベクトルを参照する変数
        /// </summary>
        private Vector3 _alignmentVector;
        /// <summary>
        /// プレイヤーへの目標ベクトルを参照する変数
        /// </summary>
        private Vector3 _playerTargetVector;
        /// <summary>
        /// 障害物回避用のベクトルを参照する変数
        /// </summary>
        private Vector3 _avoidanceVector;
        /// <summary>
        /// NPCのBoidアルゴリズムに基づく移動ベクトルを参照する変数
        /// </summary>
        private Vector3 _boidVelocity;
        /// <summary>
        /// 魚群行動時の、このフレームの移動量を参照する変数
        /// </summary>
        private Vector3 _boidMoveDelta;
        /// <summary>
        /// 群内の他NPC位置を参照する変数
        /// </summary>
        private Vector3 _otherNPCPosition;
        /// <summary>
        /// 群内の他NPCとの位置の差を参照する変数
        /// </summary>
        private Vector3 _npcDistanceDifference;
        /// <summary>
        /// NPCと仲間の距離の二乗値を参照する変数
        /// </summary>
        private float _sqrDist;
        /// <summary>
        /// NPCの近傍距離の二乗値を参照する変数
        /// </summary>
        private float _neighborSqrDist;
        /// <summary>
        /// NPCの分離距離の二乗値を参照する変数
        /// </summary>
        private float _separationSqrDist;
        /// <summary>
        /// 群内の合計NPC数を参照する変数
        /// </summary>
        private int _totalCount;
        /// <summary>
        /// 近傍にいる仲間の数を参照する変数
        /// </summary>
        private int _groupNPCCount = 0;
        /// <summary>
        /// 近傍チェックを開始するインデックスを参照する変数
        /// </summary>
        private int _startCheckIndex;
        /// <summary>
        /// 近傍チェックした数を参照する変数
        /// </summary>
        private int _checkedCount;
        /// <summary>
        /// 近傍チェックするインデックスを参照する変数
        /// </summary>
        private int _checkIndex;

        // --- タックル -----------------------------------------------------------
        /// <summary>
        /// タックル時の経過時間を参照する変数
        /// </summary>
        private float _tackleElapsedTime;

        // --- タックル -----------------------------------------------------------
        /// <summary>
        /// 個体ごとにずらした一定間隔の、更新フレームかどうかを参照するプロパティ
        /// </summary>
        private bool IsUpdateFrame => (Time.frameCount + _updateOffset) % UpdateInterval == 0;

        protected Transform tf = null;

        /// <summary>
        /// NPCの初期設定を行う関数
        /// </summary>
        private void Start()
        {
            tf = transform;

            // 更新フレームを個体ごとにずらして、処理の負荷を分散する
            _updateOffset = GetInstanceID() % UpdateInterval;

            // 待機用のオブジェクトを使い回して、ガベージの発生を防ぐ
            _nextMoveWait = new WaitForSeconds(_nextMoveTime);
            _rotateWait = new WaitForSeconds(RotateDuration);

            // 通常行動の目標回転を、現在の向きで初期化する
            _normalTargetRotation = tf.rotation;

            if (_joinEffect != null)
            {
                _joinEffect.Pause();
            }

            // 行動パターンを通常行動パターンに設定
            _moveCoroutine = StartCoroutine(NormalMoveCoroutine());

        }

        /// <summary>
        /// NPCの毎フレーム処理を行う関数
        /// </summary>
        private void Update()
        {
            // 通常行動時と魚群行動時を見分けられるように、通常行動時（IsGroupがオフ）だけNPCをハイライトする
            // 移動できない間も、状態の表示だけは正しく保つために、IsCanMove の判定より前に行う
            if (!IsGroup && _outlineLighter != null) { _outlineLighter.SetActiveHighlight(true); }
            else if (_outlineLighter != null) { _outlineLighter.SetActiveHighlight(false); }

            if (!IsCanMove) { return; }

            // もし魚群グループ所属の場合は魚群行動、そうでなければ通常行動を行う
            if (IsGroup) { UpdateGroupMovement(); }
            else { UpdateNormalMovement(); }
        }

        /// <summary>
        /// NPCがプレイヤーに接触した際の処理を行う関数
        /// </summary>
        /// <param name="enterCollider">接触したコライダーを参照する変数</param>
        private void OnTriggerEnter(Collider enterCollider)
        {
            // もし魚群グループではない個体がプレイヤーコライダーに触れた場合、グループに加わる
            if (!IsGroup && enterCollider.CompareTag(PlayerTagName)) { BecomeGroup(); }
        }

        /// <summary>
        /// NPCが群れに加わる処理を行う関数
        /// </summary>
        private void BecomeGroup()
        {
            IsGroup = true;


            _joinEffect.Play();

            // 通常行動を止める
            StopNormalMove();

            // 魚群行動の最初のフレームで、姿勢が乱れないように現在の向きで初期化する
            _cachedBoidRotation = tf.rotation;

            // 魚群グループリストにこのNPCを追加
            FishGroupManager.Instance.AddGroup(this);
        }

        /// <summary>
        /// NPCが群れから抜ける処理を行う関数
        /// </summary>
        private void ExitGroup()
        {
            IsGroup = false;

            StartNormalMove();

            // 魚群行動の最初のフレームで、姿勢が乱れないように現在の向きで初期化する
            _cachedBoidRotation = tf.rotation;

            // 魚群グループリストにこのNPCを追加
            FishGroupManager.Instance.ExitGroup(this);
        }

        /// <summary>
        /// ダメージを与えられる関数
        /// </summary>
        /// <param name="info">攻撃詳細を参照する変数</param>
        public void TakeDamage(AttackInfo info)
        {
            if (IsGroup)
            {
                ExitGroup();
            }
        }

        /// <summary>
        /// NPCの通常行動を始める関数
        /// </summary>
        private void StartNormalMove()
        {
            if (_moveCoroutine != null) { return; }

            _moveCoroutine = StartCoroutine(NormalMoveCoroutine());
        }

        /// <summary>
        /// NPCの通常行動を止める関数
        /// </summary>
        private void StopNormalMove()
        {
            if (_moveCoroutine == null) { return; }

            StopCoroutine(_moveCoroutine);
            _moveCoroutine = null;
        }

        /// <summary>
        /// 通常行動時の、1フレーム分の処理を行う関数
        /// </summary>
        private void UpdateNormalMovement()
        {
            // 現在のモーション状態を決定する関数を呼び出し
            DetermineCurrentState();
            // モーション状態を管理する関数を呼び出し
            UpdateMotionState();
            // 前方に壁があれば、壁から離れる向きへ目標回転を差し替える
            UpdateWallAvoidance();
            // 目標回転へ向けて回転する
            RotateTowardsTarget();
            // 壁を貫通しないように前進する
            ApplyNormalMovement();
        }

        /// <summary>
        /// NPCの現在の移動状態を判定する関数
        /// </summary>
        private void DetermineCurrentState()
        {
            // 現在の移動力が閾値より大きい場合、モーション状態を泳ぎ状態に変更
            if (Mathf.Abs(_movePower) > MovePowerThreshold) { _motionState = MotionState.Swimming; }
            else { _motionState = MotionState.Stopping; }
        }

        /// <summary>
        /// NPCの移動状態に応じた速度を更新する関数
        /// </summary>
        private void UpdateMotionState()
        {
            switch (_motionState)
            {
                case MotionState.Stopping:

                    _targetSpeed = 0f;

                    break;

                case MotionState.Swimming:

                    // 指定の速度を設定
                    _targetSpeed = _normalMoveSpeed * Mathf.Sign(_movePower);

                    break;
            }

            // 滑らかに動かす
            CurrentSpeed = Mathf.SmoothDamp(CurrentSpeed, _targetSpeed, ref _speedSmoothVelocity, SpeedSmoothTime);
        }

        /// <summary>
        /// NPCの通常行動パターンを制御するコルーチン
        /// 「泳ぐ → 方向転換 → 泳ぐ → 停止」を繰り返す
        /// </summary>
        /// <returns></returns>
        private IEnumerator NormalMoveCoroutine()
        {
            while (IsCanMove && !IsGroup)
            {
                // 魚群を動かす
                _movePower = MovePowerMoving;
                yield return _nextMoveWait;

                // ランダムな方向への方向転換を始める（実際の回転は Update で行う）
                StartWanderTurn();
                // 方向転換が終わるまで待つ
                yield return _rotateWait;

                yield return _nextMoveWait;
                // NPCの動きを止める
                _movePower = MovePowerStopped;
                yield return _nextMoveWait;
            }
        }

        /// <summary>
        /// ランダムな向きを選び、その向きへの方向転換を始める関数
        /// </summary>
        private void StartWanderTurn()
        {
            tf.GetPositionAndRotation(out var pos, out var rot);

            for (int i = 0; i < MaxWanderRetry; i++)
            {
                // --- ランダムな方向転換角度を設定 ----------------------------------------------
                _randomPitch = Random.Range(-_normalMoveRotationRange, _normalMoveRotationRange);
                _randomYaw = Random.Range(-_normalMoveRotationRange, _normalMoveRotationRange);
                _randomRotationOffset = Quaternion.Euler(_randomPitch, _randomYaw, 0f);
                // -------------------------------------------------------------------------------

                // 現在の回転にオフセットを乗算して、目標の前方方向を算出
                _wanderForward = rot * _randomRotationOffset * new Vector3(0f,0f,1f);

                // 検知距離の範囲に壁が無い向きなら、その向きに決定する（壁に向かう向きなら選び直す）
                if (!Physics.Raycast(pos, _wanderForward, _avoidanceDistance, _obstacleLayer, QueryTriggerInteraction.Ignore)) { break; }
            }

            // 目標の前方方向を正しく向くように、クォータニオンを再構築して目標回転にする
            _normalTargetRotation = Quaternion.LookRotation(_wanderForward);
            // 方向転換にかかる時間が一定になるように、回転する角度から旋回速度を求める
            _normalTurnSpeed = Quaternion.Angle(rot, _normalTargetRotation) / RotateDuration;
        }

        /// <summary>
        /// 前方に壁があれば、壁から離れる向きへ目標回転を差し替える関数
        /// 壁に近づく前に向きを変えておくための、事前の回避を担当する
        /// </summary>
        private void UpdateWallAvoidance()
        {
            // 泳いでいない間は、壁を避ける必要が無い
            if (_motionState != MotionState.Swimming) { return; }

            // 負荷を抑えるため、個体ごとにずらした更新フレームでのみ調べる
            if (!IsUpdateFrame) { return; }

            // 前方・左右斜め前方に壁が無ければ、何もしない
            if (!TryDetectWall()) { return; }

            // 壁から離れる向きを目標回転にして、素早く旋回する
            _normalTargetRotation = CalculateAvoidRotation(_wallNormal);
            _normalTurnSpeed = _wallAvoidTurnSpeed;
        }

        /// <summary>
        /// 前方・左右斜め前方にレイを飛ばして、壁を検知する関数
        /// 検知した壁の法線は _wallNormal に保持する
        /// </summary>
        /// <returns>壁を検知したかどうか</returns>
        private bool TryDetectWall()
        {
            tf.GetPositionAndRotation(out var pos, out var rot);
            var forward = rot * new Vector3(0f,0f,1f);
            var up = rot * new Vector3(0f,1f,0f);
            // --- 前方 ---------------------------------------------------------
            if (Physics.Raycast(pos, forward, out _hit, _avoidanceDistance, _obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                _wallNormal = _hit.normal;
                return true;
            }

            // --- 左右斜め前方（壁の角などを早めに検知する）--------------------
            // 自身の上方向を軸にして、前方を左右に振ったレイの方向を求める
            _leftRayDir = Quaternion.AngleAxis(-NormalSideRayAngle, up) * forward;
            _rightRayDir = Quaternion.AngleAxis(NormalSideRayAngle, up) * forward;
            // 斜めのレイは、前方より少し短い距離で検知する
            _sideRayDistance = _avoidanceDistance * SideRayDistanceMultiplier;

            if (Physics.Raycast(pos, _leftRayDir, out _hit, _sideRayDistance, _obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                _wallNormal = _hit.normal;
                return true;
            }

            if (Physics.Raycast(pos, _rightRayDir, out _hit, _sideRayDistance, _obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                _wallNormal = _hit.normal;
                return true;
            }

            // どのレイも壁に当たらなかった
            return false;
        }

        /// <summary>
        /// 壁から離れていく向きの回転を求める関数
        /// </summary>
        /// <param name="wallNormal">壁の法線（壁から空間側へ向かう向き）</param>
        /// <returns>壁から離れていく向きの回転</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Quaternion CalculateAvoidRotation(Vector3 wallNormal)
        {
            // 現在の進行方向から、壁にぶつかる成分を取り除いて「壁に沿う方向」を求める
            _slideDirection = Vector3.ProjectOnPlane(tf.rotation * new Vector3(0f,0f,1f), wallNormal);
            // 壁に沿う方向に、壁から離れる方向（法線）を足して、壁から離れていく向きにする
            // 真正面から壁に向かっている場合は壁に沿う成分が無いので、真後ろ（法線）を向く
            _avoidDirection = _slideDirection + wallNormal * WallAvoidPush;

            return Quaternion.LookRotation(_avoidDirection);
        }

        /// <summary>
        /// 目標回転へ向けて、旋回速度ぶんだけ回転する関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RotateTowardsTarget()
        {
            tf.rotation = Quaternion.RotateTowards(tf.rotation, _normalTargetRotation, _normalTurnSpeed * Time.deltaTime);
        }

        

        /// <summary>
        /// NPCの通常移動を適用する関数（壁を貫通しない）
        /// </summary>
        private void ApplyNormalMovement()
        {
            // 速度がほぼ無ければ、移動しない（無駄なレイを飛ばさない）
            if (Mathf.Abs(CurrentSpeed) < ZeroThreshold) { return; }

            // --- 正面に移動する ----------------------------------
            // 速度ベクトル（方向 × 速さ）から、このフレームで進みたい移動量を求める
            //_moveVector = tf.rotation * new Vector3(0f,0f,1f) * CurrentSpeed;
            _moveVector = transform.forward * CurrentSpeed;
            _desiredMoveDelta = _moveVector * Time.deltaTime;

            // 壁を貫通しない範囲の移動量に補正してから、位置を更新する
            transform.position += ResolveWallMovement(_desiredMoveDelta);
            // -----------------------------------------------------
        }

        /// <summary>
        /// 壁との衝突を考慮して、実際に移動できる移動量を求める関数（通常行動・タックルで共用）
        /// 移動する前に、進行方向へレイを飛ばして壁を調べるので、移動量が大きくても壁を貫通しない
        /// </summary>
        /// <param name="delta">本来進みたい移動量</param>
        /// <returns>壁を貫通しないように補正した移動量</returns>
        private Vector3 ResolveWallMovement(Vector3 delta)
        {
            // 実際に進める移動量の合計（最初は0）
            _resolvedDelta = new Vector3(0f,0f,0f);
            // まだ進めていない残りの移動量（最初は本来進みたい全量）
            _remainingDelta = delta;
            // レイを飛ばす基点の位置（最初は現在位置）
            _castOrigin = tf.position;

            // 壁に当たって滑る処理を、最大回数まで繰り返す
            for (int i = 0; i < MaxSlideIterations; i++)
            {
                // 残りの移動量の長さ（距離）を求める
                _remainingDistance = _remainingDelta.magnitude;
                // 残りがほぼ無ければ、これ以上進む必要は無いので終了する
                if (_remainingDistance < ZeroThreshold) { break; }

                // 残りの移動量を、長さ1の方向ベクトルにする
                _castDirection = _remainingDelta / _remainingDistance;

                // 移動方向へレイを飛ばし、壁に当たるか調べる
                // 移動量に体の半径を足した距離まで調べるので、壁の手前で止まるための余白も確認できる
                if (!Physics.Raycast(_castOrigin, _castDirection, out _hit, _remainingDistance + _bodyRadius, _obstacleLayer, QueryTriggerInteraction.Ignore))
                {
                    // 壁に当たらないので、残りの移動量を全て進めて良い
                    _resolvedDelta += _remainingDelta;
                    // 全て進めたので、繰り返しを終了する
                    break;
                }

                // ここに来たら壁に当たっている
                // 壁までの距離から体の半径を引いて、壁の手前で止まる距離にする
                // 引いた結果がマイナスにならないよう、0を下限にする
                _stepDistance = Mathf.Max(0f, _hit.distance - _bodyRadius);
                // 壁の手前まで進む移動ベクトルを作る
                _stepDelta = _castDirection * _stepDistance;
                // 進めた分を合計に加える
                _resolvedDelta += _stepDelta;
                // 次のレイの基点を、進んだ後の位置に更新する
                _castOrigin += _stepDelta;

                // 進めなかった分（_remainingDelta - _stepDelta）から、壁にぶつかる方向の成分を取り除く
                // 壁に沿う成分だけが残るので、次のループでは壁を滑るように進む
                _remainingDelta = Vector3.ProjectOnPlane(_remainingDelta - _stepDelta, _hit.normal);
            }

            // 壁を貫通しない、実際に進める移動量を返す
            return _resolvedDelta;
        }

        /// <summary>
        /// 魚群行動時の、1フレーム分の処理を行う関数
        /// </summary>
        private void UpdateGroupMovement()
        {
            // タックル突撃中は、タックル用のコルーチンが動かすので、Boidの処理は行わない
            if (_isTackling) { return; }

            // Boidアルゴリズムに基づいた魚群行動パターンを呼び出し
            ApplyBoidMovementWithAvoidance();
        }

        /// <summary>
        /// Boidアルゴリズムによる群れ行動（結合・整列・分離・プレイヤー追従）と、
        /// レイキャストを用いたGround障害物回避を統合して計算・適用する関数
        /// </summary>
        private void ApplyBoidMovementWithAvoidance()
        {
            // もし指定された更新間隔に至ったら、重いBoid計算を行って目標回転を更新する
            if (IsUpdateFrame) { UpdateBoidTargetRotation(); }

            // キャッシュした目標回転へ向けてスムーズに姿勢を補間
            RotateBoid();
            // 進行方向と速度に基づいて位置を更新
            MoveBoid();
        }

        /// <summary>
        /// Boidアルゴリズムの各ベクトルを計算し、目標回転をキャッシュする関数
        /// </summary>
        private void UpdateBoidTargetRotation()
        {
            // --- 各力学ベクトルの初期化 ---
            _separationVector = new Vector3(0f, 0f, 0f);
            _cohesionVector = new Vector3(0f, 0f, 0f);
            _alignmentVector = new Vector3(0f, 0f, 0f);
            _avoidanceVector = new Vector3(0f, 0f, 0f);
            // ------------------------------

            _groupNPCCount = 0;
            CurrentSpeed = PlayerController.Instance.CurrentSpeed;

            // 判定用の二乗距離と、群れのリストをキャッシュする
            CacheBoidParameters();
            // 近傍の仲間を調べて、結合・整列・分離のベクトルを集計する
            CollectNeighborVectors();
            // 集計したベクトルを平均化・正規化する
            AverageBoidVectors();

            // プレイヤーへ向かう目標ベクトルを算出
            _playerTargetVector = (PlayerController.Instance.transform.position - tf.position);
            _playerTargetVector.Normalize();

            // レイでGroundを検知して、障害物回避ベクトルを求める
            DetectGroundForBoid();

            // 各要素の力を重み付けして最終的なBoid速度ベクトルを合成
            _boidVelocity =
                (_separationVector * FishGroupManager.Instance.SeparationWeight) +
                (_cohesionVector * FishGroupManager.Instance.CohesionWeight) +
                (_alignmentVector * FishGroupManager.Instance.AlignmentWeight) +
                (_playerTargetVector * FishGroupManager.Instance.TargetWeight) +
                (_avoidanceVector * _avoidanceSpeed);

            // もしBoidの進行方向が有効な場合、その方向を向くための目標回転を保持しておく
            if (_boidVelocity != new Vector3(0f,0f,0f)) { _cachedBoidRotation = Quaternion.LookRotation(_boidVelocity); }
        }

        /// <summary>
        /// 判定用の二乗距離と、群れのリストをキャッシュする関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CacheBoidParameters()
        {
            _neighborSqrDist = FishGroupManager.Instance.NeighborSqrDistance;
            _separationSqrDist = FishGroupManager.Instance.SeparationSqrDistance;
            _fishGroupNPCList = FishGroupManager.Instance.GroupNPCList;
        }

        /// <summary>
        /// 近傍の仲間を調べて、結合・整列・分離のベクトルを集計する関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CollectNeighborVectors()
        {
            _totalCount = _fishGroupNPCList.Count;

            // 総数が最大チェック数以下なら全件探索、それ以上ならランダムサンプリングを行う
            if (_totalCount <= MaxCheckCount) { CheckAllNeighbors(); }
            else { CheckSampledNeighbors(); }
        }

        /// <summary>
        /// 群れの全NPCを調べる関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckAllNeighbors()
        {
            foreach (NPCController npc in _fishGroupNPCList)
            {
                if (npc == this) { continue; }

                ProcessNeighbor(npc.tf);
            }
        }

        /// <summary>
        /// 群れの中からランダムな位置を起点に、最大チェック数までのNPCを調べる関数
        /// </summary>
        private void CheckSampledNeighbors()
        {
            _startCheckIndex = Random.Range(0, _totalCount);
            _checkedCount = 0;

            for (int i = 0; i < _totalCount && _checkedCount < MaxCheckCount; i++)
            {
                _checkIndex = (_startCheckIndex + i) % _totalCount;
                _fishGroupNPC = _fishGroupNPCList[_checkIndex];

                if (_fishGroupNPC == this) { continue; }

                ProcessNeighbor(_fishGroupNPC.tf);
                _checkedCount++;
            }
        }

        /// <summary>
        /// 特定の仲間NPCとの距離を検証し、結合・整列・分離の各ベクトルに反映する関数
        /// </summary>
        /// <param name="npc">対象のNPCを参照する変数</param>
        private void ProcessNeighbor(Transform transform)
        {
            _otherNPCPosition = transform.position;
            _npcDistanceDifference = tf.position - _otherNPCPosition;
            _sqrDist = _npcDistanceDifference.sqrMagnitude;

            // 近傍範囲の外にいる仲間は、対象外
            if (_sqrDist >= _neighborSqrDist) { return; }

            // --- 集合（Cohesion）および整列（Alignment）の要素を加算 ---
            _cohesionVector += _otherNPCPosition;
            _alignmentVector += transform.rotation * new Vector3(0f,0f,1f);
            // -----------------------------------------------------------

            // もしさらに近接している場合、押し出し合う分離（Separation）の要素を加算
            if (_sqrDist < _separationSqrDist && _sqrDist > MinSeparationSqrDist) { _separationVector += _npcDistanceDifference / _sqrDist; }

            _groupNPCCount++;
        }

        /// <summary>
        /// 集計した各Boidベクトルを、平均化・正規化する関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void AverageBoidVectors()
        {
            // 有効な近傍の仲間が存在しなければ、何もしない
            if (_groupNPCCount <= 0) { return; }

            float invGroupCount = 1f / _groupNPCCount;

            // 結合は「仲間の平均位置へ向かう方向」、整列・分離は「平均の向き」にする
            _cohesionVector = (_cohesionVector * invGroupCount) - tf.position;
            _cohesionVector.Normalize();
            _alignmentVector = _alignmentVector * invGroupCount;
            _alignmentVector.Normalize();
            _separationVector = _separationVector * invGroupCount;
            _separationVector.Normalize();
        }

        /// <summary>
        /// 前方および左右斜め前方にレイを飛ばしてGroundを検知し、回避ベクトルを求める関数
        /// </summary>
        private void DetectGroundForBoid()
        {
            tf.GetPositionAndRotation(out var pos, out var rot);
            var forward = rot * new Vector3(0f,0f,1f);
            // もし前方にGroundがあれば、その法線方向へ避ける
            if (Physics.Raycast(pos, forward, out _hit, _avoidanceDistance, _obstacleLayer))
            {
                _avoidanceVector = _hit.normal;
                return;
            }

            // 左右斜め前方のレイの方向を求める
            _leftRayDir = Quaternion.Euler(-BoidSideRayAngle, -BoidSideRayAngle, -BoidSideRayAngle) * forward;
            _rightRayDir = Quaternion.Euler(BoidSideRayAngle, BoidSideRayAngle, BoidSideRayAngle) * forward;
            // 斜めのレイは、前方より少し短い距離で検知する
            _sideRayDistance = _avoidanceDistance * SideRayDistanceMultiplier;

            var right = rot * new Vector3(1f, 0f, 0f) * BoidAvoidanceVectorMultiplier;
            // 左にGroundがあれば、法線に加えて右へ避ける
            if (Physics.Raycast(pos, _leftRayDir, out _hit, _sideRayDistance, _obstacleLayer))
            {
                _avoidanceVector = _hit.normal - right;
            }
            // 右にGroundがあれば、法線に加えて左へ避ける
            else if (Physics.Raycast(pos, _rightRayDir, out _hit, _sideRayDistance, _obstacleLayer))
            {
                _avoidanceVector = _hit.normal + right;
            }
        }

        /// <summary>
        /// キャッシュしたBoidの目標回転へ向けて、姿勢を滑らかに補間する関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RotateBoid()
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, _cachedBoidRotation, FishGroupManager.Instance.RotationSpeed * Time.deltaTime);
        }

        /// <summary>
        /// 魚群行動時の移動を適用する関数
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void MoveBoid()
        {
            // --- 進行方向と速度に基づいて位置を更新 ---------------------------------------------------------------------------------
            _boidMoveDelta = FishGroupManager.Instance.CohesionSpeed * CohesionSpeedMultiplier * Time.deltaTime * (tf.rotation * new Vector3(0f,0f,1f));
            tf.position += _boidMoveDelta;
            // ------------------------------------------------------------------------------------------------------------------------
        }

        /// <summary>
        /// プレイヤーのタックルに合わせて突撃行動を開始する関数
        /// </summary>
        /// <param name="tackleTime">タックルの持続時間を参照する変数</param>
        /// <param name="speedMultiplier">速度の倍率を参照する変数</param>
        /// <param name="tackleDirection">突進する方向（プレイヤーのタックル方向）を参照する変数</param>
        public void StartTackle(float tackleTime, float speedMultiplier, Vector3 tackleDirection)
        {
            if (!IsGroup) { return; }

            // 方向の長さがほぼ0だと向きを決められないので、突進しない
            if (tackleDirection.sqrMagnitude < ZeroThreshold) { return; }

            // タックル突撃を行う（方向は長さ1にそろえて渡す）
            StartCoroutine(TackleMoveCoroutine(tackleTime, speedMultiplier, tackleDirection.normalized));
        }

        /// <summary>
        /// 魚群行動時の移動を適用する関数
        /// </summary>
        /// <param name="tackleTime">持続時間を参照する変数</param>
        /// <param name="speedMultiplier">速度倍率を参照する変数</param>
        /// <param name="tackleDirection">突進する方向（長さ1）を参照する変数</param>
        /// <returns></returns>
        private IEnumerator TackleMoveCoroutine(float tackleTime, float speedMultiplier, Vector3 tackleDirection)
        {
            _isTackling = true;
            _tackleElapsedTime = 0f;

            // --- 突進方向を固定する ------------------------------------------------
            // 突進方向を、タックルが終わるまで変更しない値として保持する
            _tackleDirection = tackleDirection;
            // 開始の瞬間に突進方向へ向きを揃える（以降は向きを変えない）
            tf.rotation = Quaternion.LookRotation(_tackleDirection);
            // -----------------------------------------------------------------------

            // 突撃時の最高速度を計算
            _targetTackleSpeed = _tackleMoveSpeed * speedMultiplier;
            // 前回のタックルの速度が残っていると、開始直後から最高速度になってしまうのでリセットする
            _currentTackleSpeed = 0f;

            // 持続時間が経過するまで、毎フレーム突撃する
            while (_tackleElapsedTime < tackleTime)
            {
                _tackleElapsedTime += Time.deltaTime;

                ApplyTackleStep();

                yield return null;
            }

            // 魚群行動が、突撃前の古い向きへ戻ろうとしないよう、今の向きを目標回転にする
            _cachedBoidRotation = tf.rotation;

            _isTackling = false;
        }

        /// <summary>
        /// タックル突撃の1フレーム分（加速・移動）を適用する関数
        /// 向きは変えず、開始時に決めた方向へ一直線に進む。ただし壁は貫通しない
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ApplyTackleStep()
        {
            // タックル開始直後にイージングをかける //Mathf.lerpの展開
            _currentTackleSpeed = _currentTackleSpeed + (_targetTackleSpeed - _currentTackleSpeed) * Mathf.Clamp01(_tackleSmoothSpeed * Time.deltaTime);

            // 開始時に決めた方向へ、このフレームで進みたい移動量を求める
            // （transform.forward ではなく固定した方向を使うので、曲がらない）
            _desiredMoveDelta = _currentTackleSpeed * Time.deltaTime * _tackleDirection;

            // 壁を貫通しない範囲の移動量に補正してから、位置を更新する
            // 高速でもレイの長さが移動量に合わせて伸びるので、1フレームで壁を飛び越えない
            tf.position += ResolveWallMovement(_desiredMoveDelta);
        }
    }
}
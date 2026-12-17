using System;
using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// プレイヤーの正面へ太さのあるレイ（SphereCast）を飛ばして、敵NPCを検知するクラス
    /// 敵NPCにレイが触れている間は、そのNPCの数字データを IEnemyFocusSource のイベントで通知する
    /// 通知先（UIなど）の具体的なクラスは知らない
    /// スタン中は、既存の IGetStunInfo から「かかっているスタンの情報」を確認して、自分でスキャンを止める（プレイヤーの具体的なクラスは知らない）
    /// プレイヤーにアタッチして使う
    /// </summary>
    public class EnemyScanner : MonoBehaviour, IEnemyFocusSource, ILockOnSource
    {
        // --- 定数 ---------------------------------------------------------------
        /// <summary>
        /// レイの太さ（球の半径）の下限値を参照する定数
        /// </summary>
        private const float MinScanRadius = 0.01f;

        // --- Inspectorで設定する値 ----------------------------------------------
        [SerializeField, Tooltip("検知する敵NPCのレイヤー")]
        private LayerMask _enemyLayer;
        [SerializeField, Tooltip("レイを遮るステージオブジェクト（壁など）のレイヤー。敵NPCとの間にあると、壁の向こうの敵は検知しない")]
        private LayerMask _obstacleLayer;

        [SerializeField, Min(MinScanRadius), Tooltip("レイの太さ（球の半径）")]
        private float _scanRadius = 1.0f;
        [SerializeField, Min(0f), Tooltip("レイの長さ（プレイヤーの位置から、先端の球の中心まで）")]
        private float _scanDistance = 20.0f;

        // --- 通知 ---------------------------------------------------------------
        /// <summary>
        /// レイが敵NPCに触れた時（別の敵NPCに切り替わった時も含む）に、敵NPCの数字データを通知するイベント
        /// </summary>
        public event Action<IMinimumRepelNum> OnEnemyFocused;

        /// <summary>
        /// レイが敵NPCから外れた時（敵NPCが倒された時、このクラスが無効になった時も含む）に通知するイベント
        /// </summary>
        public event Action OnEnemyLost;

        /// <summary>
        /// 現在レイが触れている敵NPCを参照する変数
        /// 触れていない間はnull
        /// </summary>
        public GameObject FocusedEnemy
        {
            get;
            private set;
        }

        /// <summary>
        /// 敵NPCにレイが触れているかどうかを参照するプロパティ
        /// </summary>
        public bool HasFocus => _hasFocus;

        // --- 内部状態 -----------------------------------------------------------
        /// <summary>
        /// 敵NPCにレイが触れているかどうかを示すフラグを参照する変数
        /// 触れている敵NPCが破棄された場合も判定できるように、null判定ではなくフラグで管理する
        /// </summary>
        private bool _hasFocus = false;
        /// <summary>
        /// 自分（プレイヤー）にかかっているスタンの情報を返すインターフェースを参照する変数
        /// 敵NPCから取得するスタン情報とは別のもの
        /// </summary>
        private IGetStunInfo _selfStunInfoSource;

        // --- 作業用変数 ---------------------------------------------------------
        /// <summary>
        /// レイキャストの結果を参照する変数
        /// </summary>
        private RaycastHit _hit;
        /// <summary>
        /// レイを飛ばす方向（プレイヤーの正面）を参照する変数
        /// </summary>
        private Vector3 _scanDirection;
        /// <summary>
        /// レイの始点を参照する変数
        /// </summary>
        private Vector3 _scanOrigin;
        /// <summary>
        /// レイの終点（先端の球の中心）を参照する変数
        /// </summary>
        private Vector3 _scanEnd;
        /// <summary>
        /// 検知対象（敵NPCと障害物）のレイヤーマスクを保持する変数
        /// </summary>
        private int _scanMask;
        /// <summary>
        /// レイが最初に当たったオブジェクトを参照する変数
        /// </summary>
        private GameObject _hitObject;
        /// <summary>
        /// 敵NPCから取得した、撃退に必要な数の情報を参照する変数
        /// </summary>
        private IMinimumRepelNum _repelNumSource;
        /// <summary>
        /// 敵NPCから取得した、スタン情報（敵が与えるスタン）を参照する変数
        /// </summary>
        private IGetStunInfo _enemyStunInfoSource;

        // --- ロックオン関係 ------------------------------------------------------
        [Tooltip("ロックオン中の敵NPCのコライダー")]
        private Collider _lockedCollider;

        [Tooltip("ロックオン中の敵NPCの範囲")]
        private Bounds _lockedBounds;
        [Tooltip("ロックオン中の敵NPCの範囲の中で、プレイヤーに最も近い点")]
        private Vector3 _lockClosestPoint;

        [Tooltip("ロックオン機能が有効かどうかのフラグ")]
        private bool _isLockOnActive = false;

        [Tooltip("ロックオンを解除する距離")]
        private float _lockReach;

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Start()
        {
            // 敵NPCのレイヤーが未設定だと、何も検知できないので警告する
            if (_enemyLayer.value == 0) { Debug.LogWarning("EnemyScanner: 敵NPCのレイヤー(Enemy Layer)が設定されていません。敵NPCを検知できません"); }
        }

        /// <summary>
        /// スタン情報の取得元を設定し、スタン中はスキャンを止められるようにする関数
        /// </summary>
        /// <param name="source">自分（プレイヤー）にかかっているスタンの情報を返すインターフェースを参照する変数</param>
        public void Init(IGetStunInfo source)
        {
            if (source == null)
            {
                Debug.LogWarning("EnemyScanner.Init: IGetStunInfo が見つかりません。スタン中もスキャンを続けます");
                return;
            }

            _selfStunInfoSource = source;
        }

        /// <summary>
        /// 毎フレーム処理を行う関数
        /// </summary>
        private void Update()
        {
            // ロックオン機能がオフの間や、スタン中は、スキャンもロックオンもしない
            if (!_isLockOnActive || IsStunned())
            {
                ReleaseLock();
                ClearFocus();
                return;
            }

            // ロックオン中は、対象が有効で、検知範囲内にいる間だけ、ロックオンを続ける
            if (_lockedCollider != null)
            {
                if (IsLockTargetAvailable())
                {
                    // 表示は、レイに触れているかではなく、ロックオン中の敵NPCに固定する（レイは飛ばさない）
                    FocusEnemy(_lockedCollider.gameObject);
                    return;
                }

                // 検知範囲の外に出た、または無効になったので、ロックオンを解除する
                ReleaseLock();
                ClearFocus();
            }

            // ロックオンしていない間（待機状態）は、レイで敵NPCを探す。検知範囲に入って触れたら、ロックオンする
            ScanEnemy();
        }

        /// <summary>
        /// ロックオン機能（スキャンとロックオン）をオン・オフする関数
        /// オフにすると、ロックオンも、UIへの表示も解除される
        /// </summary>
        /// <param name="isActive">オンにするかどうかを指定するフラグ変数</param>
        public void SetLockOnActive(bool isActive)
        {
            _isLockOnActive = isActive;

            if (isActive) { return; }

            // オフにした時は、すぐにロックオンと表示を解除する
            ReleaseLock();
            ClearFocus();
        }

        /// <summary>
        /// ロックオン中の敵NPCの位置（中心）を取得する関数
        /// </summary>
        /// <param name="position">ロックオン中の敵NPCの位置（ロックオンしていない場合は使わない）</param>
        /// <returns>ロックオン中の敵NPCがいるかどうか</returns>
        public bool TryGetLockedTargetPosition(out Vector3 position)
        {
            if (!IsLockTargetValid())
            {
                position = Vector3.zero;
                return false;
            }

            position = _lockedCollider.bounds.center;
            return true;
        }

        /// <summary>
        /// ロックオン中の敵NPCが、まだ有効かどうかを判定する関数
        /// </summary>
        /// <returns>有効かどうか</returns>
        private bool IsLockTargetValid()
        {
            // 倒されて破棄された、または無効になった敵NPCは、ロックオンできない
            return _lockedCollider != null && _lockedCollider.enabled && _lockedCollider.gameObject.activeInHierarchy;
        }

        /// <summary>
        /// ロックオン中の敵NPCが、有効で、かつ検知範囲内にいるかどうかを判定する関数
        /// </summary>
        /// <returns>ロックオンを続けてよいかどうか</returns>
        private bool IsLockTargetAvailable()
        {
            if (!IsLockTargetValid()) { return false; }

            // 敵NPCの範囲の中で、プレイヤーに最も近い点までの距離を、レイの届く距離と比べる
            _lockedBounds = _lockedCollider.bounds;
            _lockClosestPoint = _lockedBounds.ClosestPoint(transform.position);
            _lockReach = _scanDistance + _scanRadius;

            return (_lockClosestPoint - transform.position).sqrMagnitude <= _lockReach * _lockReach;
        }

        /// <summary>
        /// ロックオンを解除する関数
        /// </summary>
        private void ReleaseLock()
        {
            _lockedCollider = null;
        }

        /// <summary>
        /// 自分（プレイヤー）がスタン中かどうかを判定する関数
        /// enabled とは別に判定するので、他の理由でこのコンポーネントを無効にしていても、影響しない
        /// </summary>
        /// <returns>スタン中かどうか</returns>
        private bool IsStunned()
        {
            // スタン情報の取得元が無ければ、スタン中ではないものとして扱う
            if (_selfStunInfoSource == null) { return false; }

            // かかっているスタンの秒数が0より大きければ、スタン中
            // （スタン中でなければ、秒数が0のスタン情報が返る）
            return _selfStunInfoSource.GetStunInfo().Duration > 0f;
        }

        /// <summary>
        /// 無効になった時の処理を行う関数
        /// </summary>
        private void OnDisable()
        {
            // 表示しっぱなしにならないよう、ロックオンを解除し、敵NPCから外れたことを通知する
            ReleaseLock();
            ClearFocus();
        }

        /// <summary>
        /// プレイヤーの正面へレイを飛ばして、敵NPCに触れているかを調べる関数
        /// </summary>
        private void ScanEnemy()
        {
            _scanDirection = transform.forward;
            // 敵NPCが接触するほど近くにいても検知できるように、レイの始点を半径ぶん後ろへずらす
            // （レイの始点の球と重なっているコライダーは、検知されないため）
            _scanOrigin = transform.position - _scanDirection * _scanRadius;
            // 敵NPCと障害物を、検知の対象にする
            _scanMask = _enemyLayer.value | _obstacleLayer.value;

            // 太さのあるレイを飛ばして、最初に当たったものを調べる（トリガーのコライダーは無視する）
            // 始点を半径ぶん後ろへずらしたので、飛ばす距離も半径ぶん足す
            if (Physics.SphereCast(_scanOrigin, _scanRadius, _scanDirection, out _hit, _scanDistance + _scanRadius, _scanMask, QueryTriggerInteraction.Ignore))
            {
                _hitObject = _hit.collider.gameObject;

                // 最初に当たったものが敵NPCなら、触れているとみなして、ロックオンする
                if (IsEnemyLayer(_hitObject.layer) && FocusEnemy(_hitObject))
                {
                    // 以降は、レイから外れても、検知範囲内にいる間はロックオンを続ける
                    _lockedCollider = _hit.collider;
                    return;
                }
            }

            // 何にも当たらない、または敵NPCの手前に壁がある場合は、敵NPCから外れている
            ClearFocus();
        }

        /// <summary>
        /// 指定したレイヤーが敵NPCのレイヤーかどうかを判定する関数
        /// </summary>
        /// <param name="layer">判定するレイヤー番号</param>
        /// <returns>敵NPCのレイヤーかどうか</returns>
        private bool IsEnemyLayer(int layer)
        {
            // LayerMaskはビットマスクなので、レイヤー番号をビットに変換して判定する
            return (_enemyLayer.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// レイが触れている敵NPCを設定し、切り替わった時だけ通知する関数
        /// </summary>
        /// <param name="enemy">レイが触れている敵NPCを参照する変数</param>
        /// <returns>敵NPCに触れている状態にできたかどうか（表示する数字データを持たない敵NPCは、できない）</returns>
        private bool FocusEnemy(GameObject enemy)
        {
            // すでに同じ敵NPCに触れている間は、毎フレーム通知しない
            if (_hasFocus && FocusedEnemy == enemy) { return true; }

            // 表示する数字データを持たない敵NPCは、通知の対象外（触れていないものとして扱う）
            if (!TryCreateEnemyInfo(enemy, out _repelNumSource))
            {
                ClearFocus();
                return false;
            }

            _hasFocus = true;
            FocusedEnemy = enemy;

            // 新しい敵NPCに触れたことを、数字データと一緒に通知する
            OnEnemyFocused?.Invoke(_repelNumSource);
            return true;
        }

        /// <summary>
        /// 敵NPCから、UIに表示する数字データを作成する関数
        /// 敵NPCの具体的なクラスではなく、インターフェース（IMinimumRepelNum・IGetStunInfo）だけを通して取得する
        /// </summary>
        /// <param name="enemy">数字データを取得する敵NPCを参照する変数</param>
        /// <param name="info">作成した数字データ</param>
        /// <returns>数字データを作成できたかどうか</returns>
        private bool TryCreateEnemyInfo(GameObject enemy, out IMinimumRepelNum info)
        {
            // 撃退に必要な数の情報を持たない敵NPCは、表示するものが無い
            // コライダーが子オブジェクトにある場合も取得できるよう、親も含めて探す
            _repelNumSource = enemy.GetComponentInParent<IMinimumRepelNum>();
            if (_repelNumSource == null)
            {
                info = default;
                return false;
            }

            info = _repelNumSource;
            return true;
        }

        /// <summary>
        /// 敵NPCから外れた状態にして、外れた時だけ通知する関数
        /// </summary>
        private void ClearFocus()
        {
            // もともと触れていなければ、通知しない
            if (!_hasFocus) { return; }

            _hasFocus = false;
            FocusedEnemy = null;

            // 敵NPCから外れたことを通知する
            OnEnemyLost?.Invoke();
        }

        /// <summary>
        /// このオブジェクトを選択している間、シーンビューにレイの大きさを表示する関数
        /// Inspectorで太さ・長さを調整するときの目安にする
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            _scanDirection = transform.forward;
            _scanOrigin = transform.position - _scanDirection * _scanRadius;
            _scanEnd = transform.position + _scanDirection * _scanDistance;

            // 敵NPCに触れている間は赤、触れていない間は緑で表示する
            Gizmos.color = _hasFocus ? Color.red : Color.green;

            // レイの始点と終点の球を描く
            Gizmos.DrawWireSphere(_scanOrigin, _scanRadius);
            Gizmos.DrawWireSphere(_scanEnd, _scanRadius);

            // 太さが分かるように、上下左右の4本の線で2つの球をつなぐ
            Gizmos.DrawLine(_scanOrigin + transform.up * _scanRadius, _scanEnd + transform.up * _scanRadius);
            Gizmos.DrawLine(_scanOrigin - transform.up * _scanRadius, _scanEnd - transform.up * _scanRadius);
            Gizmos.DrawLine(_scanOrigin + transform.right * _scanRadius, _scanEnd + transform.right * _scanRadius);
            Gizmos.DrawLine(_scanOrigin - transform.right * _scanRadius, _scanEnd - transform.right * _scanRadius);
        }
    }
}
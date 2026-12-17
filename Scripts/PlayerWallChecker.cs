using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// プレイヤーが壁（ステージオブジェクト）を貫通しないように、移動後の位置を補正するクラス
    /// プレイヤーのBoxColliderと同じ形のBoxを使って、「壁へのめり込みの解消」と「壁との衝突判定」を行う
    /// </summary>
    public class PlayerWallChecker : MonoBehaviour
    {
        // --- 汎用定数 ----------------------------------------------------------
        /// <summary>
        /// 移動量を「ゼロ」とみなす閾値を参照する定数
        /// </summary>
        private const float ZeroThreshold = 0.0001f;
        /// <summary>
        /// サイズを半分（ハーフサイズ）にするための係数を参照する定数
        /// </summary>
        private const float HalfSizeRatio = 0.5f;

        // --- 壁貫通対策の定数 --------------------------------------------------
        /// <summary>
        /// 壁判定用のBoxを本来の大きさより縮める量（m）を参照する定数
        /// 開始時に壁へ軽く接触していても、壁を見逃さないための余白
        /// </summary>
        private const float CastBoxShrink = 0.05f;
        /// <summary>
        /// 壁判定用Boxのハーフサイズの下限値を参照する定数（縮めすぎて0以下になるのを防ぐ）
        /// </summary>
        private const float MinBoxHalfExtent = 0.0001f;
        /// <summary>
        /// 壁から押し出す際に、食い込んだ距離へ上乗せする余裕（m）を参照する定数
        /// </summary>
        private const float DepenetrationMargin = 0.0001f;
        /// <summary>
        /// 壁に当たった後、壁沿いに滑らせる最大回数を参照する定数
        /// </summary>
        private const int MaxSlideIterations = 3;
        /// <summary>
        /// めり込み解消を繰り返す最大回数を参照する定数
        /// </summary>
        private const int MaxDepenetrationIterations = 4;
        /// <summary>
        /// 重なっているコライダーを受け取るバッファの大きさを参照する定数
        /// </summary>
        private const int OverlapBufferSize = 8;

        // --- クラス情報 --------------------------------------------------------
        /// <summary>
        /// プレイヤー壁チェッククラスのシングルトンインスタンスを参照する変数
        /// </summary>
        public static PlayerWallChecker Instance
        {
            get;
            private set;
        }

        // --- 今回の補正で使う情報（ResolvePosition の最初に受け取って保持する）---
        /// <summary>
        /// プレイヤーのBoxColliderを参照する変数
        /// </summary>
        private BoxCollider _playerCollider;
        /// <summary>
        /// ステージオブジェクトのレイヤーを参照する変数
        /// </summary>
        private LayerMask _stageObjectLayer;
        /// <summary>
        /// 壁判定用のBoxに使う、プレイヤーの回転を参照する変数
        /// </summary>
        private Quaternion _boxRotation;

        // --- 作業用変数：全体の流れ ---------------------------------------------
        /// <summary>
        /// 壁へのめり込みを解消した後の、移動の出発位置を参照する変数
        /// </summary>
        private Vector3 _depenetratedPosition;
        /// <summary>
        /// 壁にめり込まずに実際に進める移動量を参照する変数
        /// </summary>
        private Vector3 _safeDelta;

        // --- 作業用変数：Boxの形 ------------------------------------------------
        /// <summary>
        /// コライダーのオブジェクトのワールド空間での拡大率を参照する変数
        /// </summary>
        private Vector3 _colliderScale;
        /// <summary>
        /// 拡大率の各成分を絶対値にした値を参照する変数
        /// </summary>
        private Vector3 _colliderAbsScale;

        // --- 作業用変数：めり込みの解消 -----------------------------------------
        /// <summary>
        /// 重なっているコライダーを受け取るバッファを参照する変数
        /// </summary>
        private readonly Collider[] _overlapBuffer = new Collider[OverlapBufferSize];
        /// <summary>
        /// 重なっているコライダーのうち、処理対象のコライダーを参照する変数
        /// </summary>
        private Collider _overlappedCollider;
        /// <summary>
        /// 重なっているコライダーの数を保持する変数
        /// </summary>
        private int _overlapCount;
        /// <summary>
        /// 押し出し処理を実際に行ったかどうかを示すフラグを参照する変数
        /// </summary>
        private bool _isPushed;

        // --- 作業用変数：壁沿いの移動 -------------------------------------------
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
        /// Boxを飛ばす基点の位置を参照する変数
        /// </summary>
        private Vector3 _castOrigin;
        /// <summary>
        /// Boxを飛ばす方向（長さ1）を参照する変数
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
        }

        /// <summary>
        /// 壁を貫通しないように補正した、移動後の位置を求める関数
        /// 「壁へのめり込みを解消 → 壁の手前まで移動」の順に処理する
        /// </summary>
        /// <param name="playerCollider">プレイヤーのBoxColliderを参照する変数</param>
        /// <param name="stageObjectLayer">ステージオブジェクトのレイヤーを参照する変数</param>
        /// <param name="position">現在のRigidbody位置</param>
        /// <param name="rotation">このステップで適用するプレイヤーの回転</param>
        /// <param name="desiredDelta">本来進みたい移動量</param>
        /// <returns>壁を貫通しないように補正した、移動後のRigidbody位置</returns>
        public Vector3 ResolvePosition(BoxCollider playerCollider, LayerMask stageObjectLayer, Vector3 position, Quaternion rotation, Vector3 desiredDelta)
        {
            // 今回の補正で使う情報を保持する（以降の関数に何度も渡さなくて済むようにする）
            _playerCollider = playerCollider;
            _stageObjectLayer = stageObjectLayer;
            _boxRotation = rotation;

            // 壁にめり込んでいたら、先に壁の外へ押し出し、その位置を出発点にする
            _depenetratedPosition = DepenetrateFromObstacles(position);
            // 出発点から、壁を貫通しない範囲で実際に進める移動量を求める
            _safeDelta = ResolveMovement(_depenetratedPosition, desiredDelta);

            // 押し出し済みの出発点に、安全な移動量を足した位置を返す
            return _depenetratedPosition + _safeDelta;
        }

        /// <summary>
        /// 壁にめり込んでいる場合に、壁の外へ押し出した位置を返す関数
        /// </summary>
        /// <param name="position">現在のRigidbody位置</param>
        /// <returns>めり込みを解消した位置</returns>
        private Vector3 DepenetrateFromObstacles(Vector3 position)
        {
            // 1回の押し出しで解消しきれない場合に備え、最大回数までやり直す
            for (int iteration = 0; iteration < MaxDepenetrationIterations; iteration++)
            {
                // 現在の位置でのBoxの中心とハーフサイズを求める（shrinkは0なので本来の大きさ）
                GetBoxShape(position, 0f, out Vector3 center, out Vector3 halfExtents);

                // このBoxと重なっているステージオブジェクトを探し、_overlapBufferに入れる（戻り値は見つかった数）
                _overlapCount = Physics.OverlapBoxNonAlloc(
                    center, halfExtents, _overlapBuffer, _boxRotation, _stageObjectLayer, QueryTriggerInteraction.Ignore);
                // 何も重なっていなければめり込みは無いので、繰り返しを終了する
                if (_overlapCount == 0) { break; }

                // 重なっている壁を1つずつ調べて、食い込んでいる分だけ位置を押し戻す
                position = PushOutFromOverlappedColliders(position);

                // 1回も押し出しが起きなかったら、これ以上繰り返す必要は無いので終了する
                if (!_isPushed) { break; }
            }

            // 押し出しを反映した位置を返す
            return position;
        }

        /// <summary>
        /// 重なっている壁（_overlapBuffer内のコライダー）から、食い込んでいる分だけ位置を押し戻す関数
        /// 実際に押し出しを行ったかどうかは _isPushed に保持する
        /// </summary>
        /// <param name="position">現在のRigidbody位置</param>
        /// <returns>押し出しを反映した位置</returns>
        private Vector3 PushOutFromOverlappedColliders(Vector3 position)
        {
            _isPushed = false;

            for (int i = 0; i < _overlapCount; i++)
            {
                // 処理対象の壁のコライダーをバッファから取り出す
                _overlappedCollider = _overlapBuffer[i];

                // OverlapBoxは「触れているだけ」でも検出するので、実際に食い込んでいるかを詳しく調べる
                // 食い込んでいれば、押し戻す方向(pushDirection)とその距離(pushDistance)が得られる
                if (Physics.ComputePenetration(
                    _playerCollider, position, _boxRotation,
                    _overlappedCollider, _overlappedCollider.transform.position, _overlappedCollider.transform.rotation,
                    out Vector3 pushDirection, out float pushDistance))
                {
                    // 押し戻す方向へ、食い込んだ距離に余裕を足した分だけ位置をずらす
                    // 余裕は、ぴったり接触したままの状態を避けるためのもの
                    position += pushDirection * (pushDistance + DepenetrationMargin);
                    // 押し出しを行ったので記録する
                    _isPushed = true;
                }
            }

            return position;
        }

        /// <summary>
        /// 壁との衝突を考慮して、実際に移動できる移動量を求める関数
        /// 壁に当たった場合は、壁に沿って滑る方向へ残りの移動量を振り分ける
        /// </summary>
        /// <param name="startPosition">移動の出発位置（めり込み解消済み）</param>
        /// <param name="delta">本来進みたい移動量</param>
        /// <returns>壁を貫通しないように補正した移動量</returns>
        private Vector3 ResolveMovement(Vector3 startPosition, Vector3 delta)
        {
            // 実際に進める移動量の合計（最初は0）
            _resolvedDelta = Vector3.zero;
            // まだ進めていない残りの移動量（最初は本来進みたい全量）
            _remainingDelta = delta;
            // Boxを飛ばす基点の位置（最初は出発位置）
            _castOrigin = startPosition;

            // 壁に当たって滑る処理を、最大回数まで繰り返す
            for (int i = 0; i < MaxSlideIterations; i++)
            {
                // 残りの移動量の長さ（距離）を求める
                _remainingDistance = _remainingDelta.magnitude;
                // 残りがほぼ無ければ、これ以上進む必要は無いので終了する
                if (_remainingDistance < ZeroThreshold) { break; }

                // 残りの移動量を、長さ1の方向ベクトルにする
                _castDirection = _remainingDelta / _remainingDistance;

                // 小さいBoxを進行方向へ飛ばし、壁に当たるか調べる
                // 小さいBoxは本来のBoxより CastBoxShrink ぶん内側にあるので、その分だけ余計に飛ばす
                if (!CastPlayerBox(_castOrigin, _castDirection, _remainingDistance + CastBoxShrink, out RaycastHit hit))
                {
                    // 壁に当たらないので、残りの移動量を全て進めて良い
                    _resolvedDelta += _remainingDelta;
                    // 全て進めたので、繰り返しを終了する
                    break;
                }

                // ここに来たら壁に当たっている
                // hit.distance は小さいBoxが壁に触れるまでの距離なので、余白を引いて本来のBoxの端が壁に触れる距離にする
                // 引いた結果がマイナスにならないよう、0を下限にする
                _stepDistance = Mathf.Max(0f, hit.distance - CastBoxShrink);
                // 壁の手前まで進む移動ベクトルを作る
                _stepDelta = _castDirection * _stepDistance;
                // 進めた分を合計に加える
                _resolvedDelta += _stepDelta;
                // 次にBoxを飛ばす基点を、進んだ後の位置に更新する
                _castOrigin += _stepDelta;

                // 進めなかった分（_remainingDelta - _stepDelta）から、壁にぶつかる方向の成分を取り除く
                // 壁に沿う成分だけが残るので、次のループでは壁を滑るように進む
                _remainingDelta = Vector3.ProjectOnPlane(_remainingDelta - _stepDelta, hit.normal);
            }

            // 壁を貫通しない、実際に進める移動量を返す
            return _resolvedDelta;
        }

        /// <summary>
        /// 本来より少し小さいプレイヤーBoxを、指定方向へ飛ばして壁を調べる関数
        /// </summary>
        /// <param name="position">Boxを飛ばす基点となるRigidbody位置</param>
        /// <param name="direction">飛ばす方向（長さ1）</param>
        /// <param name="distance">飛ばす距離</param>
        /// <param name="hit">当たった壁の情報（距離・法線など）</param>
        /// <returns>壁に当たったかどうか</returns>
        private bool CastPlayerBox(Vector3 position, Vector3 direction, float distance, out RaycastHit hit)
        {
            // 本来より CastBoxShrink ぶん小さいBoxの中心とハーフサイズを求める
            // 小さくするのは、開始時に壁へ軽く接触していても「重なり」と判定されて壁を見逃すのを防ぐため
            GetBoxShape(position, CastBoxShrink, out Vector3 center, out Vector3 halfExtents);

            // Boxを指定方向へ指定距離だけ飛ばし、ステージオブジェクトに当たったかどうかを返す
            return Physics.BoxCast(
                // Boxの中心
                center,
                // Boxのハーフサイズ
                halfExtents,
                // 飛ばす方向
                direction,
                // 当たった壁の情報（距離・法線など）を受け取る
                out hit,
                // Boxの向き
                _boxRotation,
                // 飛ばす距離
                distance,
                // 判定対象のレイヤー（ステージオブジェクトのみ）
                _stageObjectLayer,
                // トリガーのコライダーは無視する
                QueryTriggerInteraction.Ignore
            );
        }

        /// <summary>
        /// プレイヤーのコライダーと同じ形のBoxについて、中心とハーフサイズを計算する関数
        /// </summary>
        /// <param name="position">Rigidbodyの位置</param>
        /// <param name="shrink">各辺から縮める量</param>
        /// <param name="center">Boxの中心（ワールド座標）</param>
        /// <param name="halfExtents">Boxのハーフサイズ</param>
        private void GetBoxShape(Vector3 position, float shrink, out Vector3 center, out Vector3 halfExtents)
        {
            // コライダーのオブジェクトのワールド空間での拡大率を取得する（親オブジェクトの拡大率も含む）
            _colliderScale = _playerCollider.transform.lossyScale;
            // 拡大率にマイナス（反転）が含まれていても大きさとして扱えるよう、各成分を絶対値にする
            _colliderAbsScale = new Vector3(Mathf.Abs(_colliderScale.x), Mathf.Abs(_colliderScale.y), Mathf.Abs(_colliderScale.z));

            // BoxColliderのsizeに拡大率を掛けて実際の大きさにし、半分にしてハーフサイズにする
            // そこから shrink を全軸から引いて、Boxを一回り小さくする
            halfExtents = Vector3.Scale(_playerCollider.size, _colliderAbsScale) * HalfSizeRatio - Vector3.one * shrink;
            // 小さくしすぎて0以下にならないよう、下限値を保証する
            halfExtents = Vector3.Max(halfExtents, Vector3.one * MinBoxHalfExtent);

            // コライダーのcenter（オブジェクト中心からのずれ）に拡大率を掛けて実際のずれ量にする
            // それをプレイヤーの回転で向きを合わせ、Rigidbody位置に足してBoxの中心座標（ワールド）を求める
            center = position + _boxRotation * Vector3.Scale(_playerCollider.center, _colliderScale);
        }
    }
}
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyogun
{
    [Tooltip("魚群グループを管理するクラス")]
    public class FishGroupManager : MonoBehaviour, IUIViewer
    {
        [SerializeField, Tooltip("魚群数測定UIマネージャー")]
        private CountUIManager _countUIManager;

        [SerializeField, Tooltip("コライダーのサイズが大きくなる倍率")]
        private float _colliderSizeUpMultiplier = 2f;
        [SerializeField, Tooltip("カメラの引き量")]
        private float _cameraZoomOutValue = 8f;

        [SerializeField, Tooltip("コライダーを拡大する最初の区切りの魚数(以降は倍々で次の段階になる)")]
        private int _colliderSizeUpAmount = 100;
        [SerializeField, Tooltip("カメラを引き離す最初の区切りの魚数(以降は倍々で次の段階になる)")]
        private int _cameraDistanceIncreaseAmount = 20;

        [Tooltip("FishGroupManagerのシングルトンインスタンス")]
        public static FishGroupManager Instance { get; private set; }
        [Tooltip("魚群のNPCリスト")]
        public List<NPCController> GroupNPCList { get; private set; } = new List<NPCController>();

        [Tooltip("魚群のNPCリストの数をUIに表示するイベント")]
        public event Action<int> OnViewUI;

        [Tooltip("仲間と離れようとする力の大きさ")]
        public float SeparationWeight = 2.5f;
        [Tooltip("群れの中心に向かう力の大きさ")]
        public float CohesionWeight = 1.0f;
        [Tooltip("仲間と同じ向きに進む力の大きさ")]
        public float AlignmentWeight = 1.0f;
        [Tooltip("プレイヤーに向かう力の大きさ")]
        public float TargetWeight = 2.0f;
        [SerializeField, Tooltip("仲間として認識する距離の大きさ")]
        private float NeighborDistance = 5.0f;
        public float NeighborSqrDistance { get; private set; }
        [SerializeField, Tooltip("一定以上近づいたら離れる距離の大きさ")]
        private float SeparationDistance = 1.5f;
        public float SeparationSqrDistance { get; private set; }
        [Tooltip("群れ追従時の移動速度の大きさ")]
        public float CohesionSpeed = 8.0f;
        [Tooltip("回転の滑らかさ")]
        public float RotationSpeed = 5.0f;

        [Tooltip("現在の魚数")]
        public int CurrentGroupFishAmount = 0;

        // 現在プレイヤーに適用済みのコライダー拡大段階
        private int _appliedColliderLevel = 0;
        // 現在プレイヤーに適用済みのカメラ引き段階
        private int _appliedCameraLevel = 0;

        /// <summary>
        /// 初期設定を行うメソッド
        /// </summary>
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                // 重複インスタンスは以降の初期化を行わない
                return;
            }

            _countUIManager.Init(this);

            CurrentGroupFishAmount = 0;

            // UI表示を行うイベントを発火
            OnViewUI?.Invoke(CurrentGroupFishAmount);

            NeighborSqrDistance = NeighborDistance * NeighborDistance;
            SeparationSqrDistance = SeparationDistance * SeparationDistance;
        }

        /// <summary>
        /// 毎フレーム処理を行うメソッド
        /// </summary>
        private void Update()
        {
            if (CurrentGroupFishAmount != GroupNPCList.Count)
            {
                // UI表示を行うイベントを発火
                OnViewUI?.Invoke(GroupNPCList.Count);
                // 現在の魚数を更新
                CurrentGroupFishAmount = GroupNPCList.Count;
            }
        }

        /// <summary>
        /// NPCを群れに追加するメソッド
        /// </summary>
        /// <param name="npc">NPCのクラスを参照する変数</param>
        public void AddGroup(NPCController npc)
        {
            // すでにリストに追加されている場合は何もしない
            if (GroupNPCList.Contains(npc)) return;

            GroupNPCList.Add(npc);
            AudioManager.Instance.PlaySE("FishJoin");

            // 魚数に応じてコライダーとカメラを更新
            UpdateScaleByFishCount();
        }

        /// <summary>
        /// NPCを群れから外すメソッド
        /// </summary>
        /// <param name="npc">NPCのクラスを参照する変数</param>
        public void ExitGroup(NPCController npc)
        {
            // リストに含まれていなければ何もしない(Removeは削除できた場合のみtrue)
            if (!GroupNPCList.Remove(npc)) return;

            // 魚数に応じてコライダーとカメラを更新
            UpdateScaleByFishCount();
        }

        /// <summary>
        /// 現在の魚数に応じて、コライダーのサイズとカメラの距離を更新するメソッド
        /// 増加・減少のどちらでも「現在の魚数から求めた段階」と「適用済みの段階」の差分だけ反映する
        /// </summary>
        private void UpdateScaleByFishCount()
        {
            PlayerController player = PlayerController.Instance;
            // プレイヤーがまだいない/破棄済みの場合は適用せず、次回の更新時にまとめて反映する
            if (player == null) return;

            int count = GroupNPCList.Count;

            // コライダー
            int colliderLevel = CalcLevel(count, _colliderSizeUpAmount);
            int colliderDiff = colliderLevel - _appliedColliderLevel;
            if (colliderDiff != 0)
            {
                // 段階が上がれば拡大、下がれば縮小(負の累乗は除算になる)
                player.PlayerCollider.size *= Mathf.Pow(_colliderSizeUpMultiplier, colliderDiff);
                _appliedColliderLevel = colliderLevel;
            }

            // カメラ
            int cameraLevel = CalcLevel(count, _cameraDistanceIncreaseAmount);
            int cameraDiff = cameraLevel - _appliedCameraLevel;
            if (cameraDiff != 0)
            {
                // 段階が上がれば引き、下がれば戻す
                player.CameraDistance += _cameraZoomOutValue * cameraDiff;
                _appliedCameraLevel = cameraLevel;
            }
        }

        /// <summary>
        /// 魚数から段階(レベル)を求めるメソッド
        /// 区切りが 20 の場合: 20匹で1、40匹で2、80匹で3 ... (元の実装と同じ倍々の閾値)
        /// </summary>
        /// <param name="count">現在の魚数</param>
        /// <param name="step">最初の区切りの魚数</param>
        /// <returns>現在の段階</returns>
        private static int CalcLevel(int count, int step)
        {
            if (step <= 0) return 0;

            int level = 0;
            long threshold = step;
            while (count >= threshold)
            {
                level++;
                threshold *= 2;
            }
            return level;

            // 「step匹ごと」(20, 40, 60...)にしたい場合は、上のロジックの代わりに下の1行にする
            // return count / step;
        }
    }
}
/*
Author : tosa yuto
Date   : 2026/11/16
*/

using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyogun
{
    //todo 外力をプレイヤー、NPCに与えられるようにする
    public class WhirlPool : MonoBehaviour
    {
        [SerializeField,Tooltip("中心部に入った時に離脱する魚の割合")]
        private float _releaseRate = 0.1f;

        [Header("移動")]
        [SerializeField]
        private Transform[] _routePoints = new Transform[0];

        [SerializeField]
        private float _moveSpeed = 2.0f;

        [Header("引き寄せ")]
        [SerializeField]
        private float _pullRadius = 10.0f;

        [SerializeField,Tooltip("中心部の半径")]
        private float _centerRadius = 2.0f;

        [SerializeField,Tooltip("引き寄せの最大速度。プレイヤーの移動速度より小さくすること")]
        private float _maxPullSpeed = 5.0f;

        private float _pullRadiusSquared = 0f;
        private float _centerRadiusSquared = 0f;
        private int _routeIndex = 0;
        private bool _isPlayerInCenter = false;

        private void Start()
        {
            _pullRadiusSquared = _pullRadius * _pullRadius;
            _centerRadiusSquared = _centerRadius * _centerRadius;
        }

        private void Update()
        {
            MoveAlongRoute();
            PullFish();
        }

        private void FixedUpdate()
        {
            PullPlayer();
        }

        private void MoveAlongRoute()
        {
            Vector3 target = _routePoints[_routeIndex].position;
            transform.position = Vector3.MoveTowards(transform.position, target, _moveSpeed * Time.deltaTime);

            //到着したら次の通過点へ。最後の次は先頭に戻る
            if (transform.position == target) { _routeIndex = (_routeIndex + 1) % _routePoints.Length; }
        }

        private void PullPlayer()
        {
            Vector3 playerPosition = PlayerController.Instance.transform.position;
            //PlayerController.Instance.AddExternalVelocity(CalculatePull(playerPosition));

            bool isInCenter = GetHorizontalSqrDistance(playerPosition) <= _centerRadiusSquared;
            if (isInCenter && !_isPlayerInCenter) { ReleaseFish(); }
            _isPlayerInCenter = isInCenter;
        }

        private void PullFish()
        {
            for (int i = 0; i < FishGroupManager.Instance.GroupNPCList.Count; ++i)
            {
                //FishGroupManager.Instance.GroupNPCList[i].AddExternalVelocity(CalculatePull(npc.transform.position));
            }
        }

        //引き寄せ速度の計算
        private Vector3 CalculatePull(Vector3 position)
        {
            Vector3 toCenter = transform.position - position;
            toCenter.y = 0f;

            float sqrDistance = toCenter.sqrMagnitude;
            if (sqrDistance >= _pullRadiusSquared || sqrDistance < 1e-8) { return Vector3.zero; }

            var distance = Mathf.Sqrt(sqrDistance);

            // 中心に近いほど強く引く
            float strength = _maxPullSpeed * (1f - distance / _pullRadius);
            return toCenter / distance * strength;
        }

        private float GetHorizontalSqrDistance(Vector3 position)
        {
            //渦潮の中心との水平距離を求める
            Vector3 diff = transform.position - position;
            diff.y = 0f;
            return diff.sqrMagnitude;
        }

        private void ReleaseFish()
        {
            if (FishGroupManager.Instance == null) { return; }

            //離脱でリストが書き換わるため、コピーを回す
            var fishList = new List<NPCController>(FishGroupManager.Instance.GroupNPCList);

            //少数の群れでも必ず1匹は離脱する
            int releaseCount = Mathf.CeilToInt(fishList.Count * _releaseRate);

            //魚群から離脱する処理
            //for (int i = 0; i < releaseCount; i++) { fishList[i].ExitGroup(); }
        }
    }
}
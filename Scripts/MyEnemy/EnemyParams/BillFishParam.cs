/*
Author : tosa yuto
Date   : 2026/10/21
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    [CreateAssetMenu(menuName = "Scriptable Object/Enemy/BillFishParam", fileName = "BillFishParam")]
    public class BillFishParam : EnemyParameterBase
    {
        [Header("移動")]
        public float MoveSpeed = 2f;
        [Tooltip("住処にこの距離まで近づいたら予備動作に入る")]
        public float PreparationDistance = 5f;

        [Header("予備動作")]
        public float PreparationTime = 1.0f;
        [Tooltip("予備動作中に後ろへ引く距離（溜めの演出）")]
        public float PullBackDistance = 0.5f;

        [Header("突進")]
        public float TackleSpeed = 12f;
        public float TackleDuration = 0.8f;

        [Header("ダメージ")]
        public int NestDamage = 1;
        [Tooltip("魚群が足りなかった時に離脱する魚群の数")]
        public int LostFishNum = 3;
    }
}
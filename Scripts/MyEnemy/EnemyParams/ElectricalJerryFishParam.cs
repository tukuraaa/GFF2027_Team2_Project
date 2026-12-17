/*
Author : tosa yuto
Date   : 2026/10/14
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    [CreateAssetMenu(menuName = "Scriptable Object/Enemy/ElectricalJerryFish", fileName = "ElectricalJerryFishParam")]
    public class ElectricalJerryFishParam : EnemyParameterBase
    {
        [SerializeField]
        private float _attackInterval = 1f;
        [SerializeField]
        private float _attackRadius = 1f;
        [SerializeField]
        private float _stunTime = 1f;

        public float AttackInterval { get => _attackInterval; }
        public float AttackRadius { get => _attackRadius; }
        public float StunTime { get => _stunTime; }
    }
}
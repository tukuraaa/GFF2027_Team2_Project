/*
Author : tosa yuto
Date   : 2026/10/14
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    [CreateAssetMenu(menuName = "Scriptable Object/Enemy/SmallShark", fileName = "SmallSharkParam")]
    public class SmallSharkParam : EnemyParameterBase
    {
        [SerializeField]
        private float _speed = 5f;
        [SerializeField]
        private float _knockBackDistance = 1f;
        [SerializeField]
        private float _stunTime = 1f;

        public float Speed { get => _speed; }
        public float KnockBackDistance { get => _knockBackDistance; }
        public float StunTime { get => _stunTime; }
    }
}
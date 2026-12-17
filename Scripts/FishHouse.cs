/*
Author : tosa yuto
Date   : 2026/10/21
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class FishHouse : MonoBehaviour, IDamageable
    {
        private HealthPool health = null;

        private ValueGauge _gauge = null;

        public Action OnDamage;

        public void Init(HealthPool shaerdPool, ValueGauge gauge)
        {
            health = shaerdPool;
            _gauge = gauge;
            _gauge.Init(health);
        }

        public void TakeDamage(AttackInfo info)
        {
            health.Damage(info.DamageAmount);
            OnDamage?.Invoke();
        }


        private void OnDestroy()
        {
            OnDamage = null;
        }
    }
}
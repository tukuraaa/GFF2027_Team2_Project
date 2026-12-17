/*
Author : tosa yuto
Date   : 2026/10/21
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    //体力を管理するクラス
    [Serializable]
    public class HealthPool : IValueSource
    {
        public int Max { get; } = 0;
        public int Current { get; private set; } = 0;

        public Action OnDied;
        public event Action<float, float> OnChangeValue; //(Current, Max)として渡す

        public HealthPool(int max)
        {
            Max = max;
            Current = max;
        }

        public void Damage(int amount)
        {
            if (Current <= 0f || amount <= 0) { return; }

            Current = (int)Mathf.Max(0f, Current - amount);
            OnChangeValue?.Invoke(Current, Max);

            if (Current <= 0f) { OnDied?.Invoke(); }
        }

        public void Heal(int amount)
        {
            if (Current >= Max || amount <= 0) { return; }

            Current = (int)Mathf.Min(Max, Current + amount);
            OnChangeValue?.Invoke(Current, Max);
        }

        public void Release()
        {
            OnDied = null;
            OnChangeValue = null;
        }
    }
}
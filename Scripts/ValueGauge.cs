/*
Author : tosa yuto
Date   : 2026/11/04
*/

using System;
using UnityEngine;
using UnityEngine.UI;

namespace AtsumareGyogun
{
    public class ValueGauge : MonoBehaviour
    {
        [SerializeField, Tooltip("hoge")]
        private Image _gauge = null;

        private IValueSource _valueSource;
        private float _inverseMax = 0f;

        public void Init(IValueSource source)
        {
            _valueSource = source;
            _valueSource.OnChangeValue += ApplyGauge;
            _inverseMax = 1f / _valueSource.Max;
        }

        private void ApplyGauge(float current, float max)
        {
            _gauge.fillAmount = Mathf.Max(0f, current * _inverseMax);
        }

        private void OnDestroy()
        {
            if(_valueSource == null) { return; }
            _valueSource.OnChangeValue -= ApplyGauge;
            _valueSource = null;
        }
    }
}
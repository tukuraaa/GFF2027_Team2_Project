/*
Author : tosa yuto
Date   : 2026/11/11
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    //PlayerContollerと同じ位置にアタッチ
    //移動速度にかかわるところにMultiplierを乗算
    public class PlayerSpeedBuff : MonoBehaviour
    {
        public float Multiplier { get; private set; } = 1f;

        public void SetBuff(float multiplier) => Multiplier = multiplier;
        public void ClearBuff() => Multiplier = 1f;
    }
}
/*
Author : tosa yuto
Date   : 2026/10/21
*/

namespace AtsumareGyogun
{
    /// <summary>
    /// スタン時に必要なパラメータを保持する構造体
    /// </summary>
    public readonly struct StunInfo
    {
        public readonly float Duration;
        public readonly float KnockBackDistance;

        public StunInfo(float duration, float knockBackDistance)
        {
            Duration = duration;
            KnockBackDistance = knockBackDistance;
        }
    }
}
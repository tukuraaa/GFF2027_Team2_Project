/*
Author : tosa yuto
Date   : 2026/10/21
*/

//攻撃時の情報を格納する
//intやfloatが4つ以上になるなら in で渡すことを検討

/// <summary>
/// 攻撃時に渡されるパラメータを保持する構造体
/// </summary>
public readonly struct AttackInfo
{
    public readonly int DamageAmount;
    public readonly float StunTime;

    public AttackInfo(int damageAmount, float stunTime)
    {
        DamageAmount = damageAmount;
        StunTime = stunTime;
    }
}
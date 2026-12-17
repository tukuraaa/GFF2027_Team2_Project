/*
Author : tosa yuto
Date   : 2026/10/21
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public interface IGetStunInfo
    {
        /// <summary>
        /// スタン情報を取得する
        /// </summary>
        /// <returns></returns>
        public StunInfo GetStunInfo();
    }
}
/*
Author : tosa yuto
Date   : 2026/10/14
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class EnemyParameterBase : ScriptableObject
    {
        [SerializeField]
        private int _minimumRepelNum = 5;

        public int MinimumRepelNum { get => _minimumRepelNum; }
    }
}
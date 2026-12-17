/*
Author : tosa yuto
Date   : 2026/11/04
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public interface IValueSource
    {
        public int Max { get; }
        public int Current { get;}

        public event Action<float, float> OnChangeValue; //(Current, Max)として渡す
    }
}
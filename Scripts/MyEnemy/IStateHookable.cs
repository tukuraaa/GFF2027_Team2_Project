/*
Author : _tf y
Date   : 2026/12/03
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public interface IStateHookable
    {
        public event Action OnEnter;
        public event Action OnExit;
    }
}
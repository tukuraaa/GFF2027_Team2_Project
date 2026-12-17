/*
Author : _tf y
Date   : 2026/11/25
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public interface IEnemyBehaviour
    {
        public void SetNext(IEnemyBehaviour behaviour);
        public void Enter();
        public void Update(float deltaTime);
        public void FixedUpdate(float fixedDeltaTime);
        public void Exit();
    }
}
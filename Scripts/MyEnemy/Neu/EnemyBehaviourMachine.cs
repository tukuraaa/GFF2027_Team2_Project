/*
Author : _tf y
Date   : 2026/11/25
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class EnemyBehaviourMachine
    {
        public IEnemyBehaviour Current { get; private set; }

        public void ChangeState(IEnemyBehaviour next)
        {
            Current?.Exit();
            Current = next;
            Current.Enter();
        }

        public void Update(float deltaTime) => Current?.Update(deltaTime);
        public void FixedUpdate(float fixedDeltaTime) => Current?.FixedUpdate(fixedDeltaTime);
    }
}
/*
Author : _tf y
Date   : 2026/11/25
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    [Serializable]
    public class EnemyContext
    {
        public readonly Rigidbody RigidBody = null;
        private readonly EnemyBehaviourMachine BehaviourMachine = null;
        public Transform TargetTransform = null;

        public IEnemyBehaviour CurrentBehaviour { get => BehaviourMachine.Current; }

        public EnemyContext(Rigidbody rb, Transform target, EnemyBehaviourMachine machine)
        {
            RigidBody = rb;
            TargetTransform = target;
            BehaviourMachine = machine;
        }

        public void ChangeState(IEnemyBehaviour next) => BehaviourMachine.ChangeState(next);

        public void RotateFace(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) { return; }
            RigidBody.MoveRotation(Quaternion.LookRotation(direction, Vector3.up));
        }
    }
}
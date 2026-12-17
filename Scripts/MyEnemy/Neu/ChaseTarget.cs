/*
Author : _tf y
Date   : 2026/11/26
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class ChaseTarget : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _moveSpeed = 0f;

        private int _updateTimer = 0;
        private Vector3 _targetVector = Vector3.zero;

        public ChaseTarget(EnemyContext context, float moveSpeed)
        {
            _enemyContext = context;
            _moveSpeed = moveSpeed;
        }

        public void Enter()
        {

        }

        public void Exit()
        {

        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            ++_updateTimer;

            //4フレームごとに更新する
            if (_updateTimer >= 4)
            {
                _updateTimer = 0;

                _targetVector = SchwesteriumLibrary.Utility.MathUtility.NormalizedDirection(_enemyContext.RigidBody.position, _enemyContext.TargetTransform.position);
                _enemyContext.RigidBody.linearVelocity = _moveSpeed * _targetVector;
            }

            if (_targetVector.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_targetVector);
                _enemyContext.RigidBody.MoveRotation(Quaternion.RotateTowards(_enemyContext.RigidBody.rotation, targetRot, 300 * fixedDeltaTime));
            }
        }

        public void Update(float deltaTime)
        {

        }

        public void SetNext(IEnemyBehaviour behaviour)
        {
            
        }
    }
}
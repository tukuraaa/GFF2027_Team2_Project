/*
Author : _tf y
Date   : 2026/11/26
*/

using SchwesteriumLibrary.Utility;
using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class RunAway : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _moveSpeed = 0f;

        private float _stateTimer = 0f;
        private Vector3 _targetVector = Vector3.zero;

        public RunAway(EnemyContext context, float moveSpeed)
        {
            _enemyContext = context;
            _moveSpeed = moveSpeed;
        }

        public void Enter()
        {
            _stateTimer = 0f;

            var rb = _enemyContext.RigidBody;
            _targetVector = -MathUtility.NormalizedDirection(rb.position, _enemyContext.TargetTransform.position);
            rb.linearVelocity = 3 * _moveSpeed * _targetVector;
        }

        public void Exit()
        {
            _enemyContext.RigidBody.linearVelocity = Vector3.zero;
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            _stateTimer += fixedDeltaTime;

            Quaternion targetRotB = Quaternion.LookRotation(_targetVector);
            _enemyContext.RigidBody.MoveRotation(Quaternion.RotateTowards(_enemyContext.RigidBody.rotation, targetRotB, 30f));

            if (_stateTimer > 5f)
            {
                _enemyContext.ChangeState(_nextBehaviour);
            }
        }

        public void SetNext(IEnemyBehaviour behaviour)
        {
            _nextBehaviour = behaviour;
        }

        public void Update(float deltaTime)
        {

        }
    }
}
/*
Author : _tf y
Date   : 2026/11/25
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class MoveToNest : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _moveSpeed = 0f;
        private readonly float _arriveSqrDistance = 0f;

        public MoveToNest(EnemyContext context, float moveSpeed, float arriveDistance)
        {
            _enemyContext = context;

            _moveSpeed = moveSpeed;
            _arriveSqrDistance = arriveDistance * arriveDistance;
        }

        public void SetNext(IEnemyBehaviour behaviour)
        {
            _nextBehaviour = behaviour;
        }

        public void Enter()
        {
            _enemyContext.RigidBody.linearVelocity = SchwesteriumLibrary.Utility.MathUtility.NormalizedDirection(
                _enemyContext.RigidBody.position, _enemyContext.TargetTransform.position) * _moveSpeed;
        }

        public void Exit()
        {
            _enemyContext.RigidBody.linearVelocity = Vector3.zero;
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            _enemyContext.RigidBody.linearVelocity = SchwesteriumLibrary.Utility.MathUtility.NormalizedDirection(
                _enemyContext.RigidBody.position, _enemyContext.TargetTransform.position) * _moveSpeed;
            
            Vector3 toNest = _enemyContext.TargetTransform.position - _enemyContext.RigidBody.position;

            if (toNest.sqrMagnitude <= _arriveSqrDistance)
            {
                _enemyContext.ChangeState(_nextBehaviour);

                return;
            }

            _enemyContext.RotateFace(toNest);
        }

        public void Update(float deltaTime)
        {

        }
    }
}
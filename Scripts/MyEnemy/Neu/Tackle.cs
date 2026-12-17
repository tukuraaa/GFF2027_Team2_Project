/*
Author : _tf y
Date   : 2026/11/25
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class Tackle : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _tackleSpeed = 0f;
        private readonly float _tackleDuration = 0f;

        private float _stateTimer = 0f;

        private Vector3 _tackleDirection = Vector3.zero;

        public Tackle(EnemyContext context, float tackleSpeed, float tackleDuration)
        {
            _enemyContext = context;

            _tackleSpeed = tackleSpeed;
            _tackleDuration = tackleDuration;
        }

        public void SetNext(IEnemyBehaviour behaviour)
        {
            _nextBehaviour = behaviour;
        }

        public void Enter()
        {
            _stateTimer = 0f;
            _tackleDirection = SchwesteriumLibrary.Utility.MathUtility.NormalizedDirection(_enemyContext.RigidBody.position, _enemyContext.TargetTransform.position);

            _enemyContext.RigidBody.linearVelocity = _tackleDirection * _tackleSpeed;
            Debug.Log(nameof(Tackle));
        }

        public void Exit()
        {
            _enemyContext.RigidBody.linearVelocity = Vector3.zero;
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            _stateTimer += fixedDeltaTime;


            if (_stateTimer >= _tackleDuration)
            {
                _enemyContext.ChangeState(_nextBehaviour);
            }
        }

        public void Update(float deltaTime)
        {

        }
    }
}
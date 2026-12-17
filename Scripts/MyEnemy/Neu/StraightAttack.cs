/*
Author : _tf y
Date   : 2026/11/26
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class StraightAttack : IEnemyBehaviour, IStateHookable, IDisposable
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _moveSpeed = 0f;

        private float _stateTimer = 0;
        private Vector3 _targetVector = Vector3.zero;

        public event Action OnEnter;
        public event Action OnExit;

        public StraightAttack(EnemyContext context, float moveSpeed, Action onEnter, Action onExit)
        {
            _enemyContext = context;
            _moveSpeed = moveSpeed;

            OnEnter = onEnter;
            OnExit = onExit;
        }

        public void Enter()
        {
            _stateTimer = 0f;

            _targetVector = SchwesteriumLibrary.Utility.MathUtility.NormalizedDirection(_enemyContext.RigidBody.position, _enemyContext.TargetTransform.position);
            _enemyContext.RigidBody.linearVelocity = _moveSpeed * _targetVector;

            OnEnter?.Invoke();
        }

        public void Exit()
        {
            OnExit?.Invoke();
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            _stateTimer += fixedDeltaTime;

            if (_stateTimer > 2f)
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

        public void Dispose()
        {
            OnEnter = null;
            OnExit = null;
        }
    }
}
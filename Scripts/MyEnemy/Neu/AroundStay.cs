/*
Author : _tf y
Date   : 2026/12/03
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class AroundStay : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;

        private readonly float _moveSpeed = 0f;
        private readonly float _radius = 0f;

        private Vector3 _aroundOrigin = Vector3.zero;

        private float _time = 0f;

        public AroundStay(EnemyContext context, float degreePerSecond, float aroundRadius)
        {
            _enemyContext = context;
            _moveSpeed = degreePerSecond;
            _radius = aroundRadius;
        }

        public void Enter()
        {
            _aroundOrigin = _enemyContext.RigidBody.position;
        }

        public void Exit()
        {
            _enemyContext.RigidBody.linearVelocity = Vector3.zero;
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            _time += fixedDeltaTime;

            //等速円運動を行う
            float angulerVelocity = _moveSpeed * Mathf.Deg2Rad;
            float theta = angulerVelocity * _time;
            float cos = -_radius * angulerVelocity * Mathf.Cos(theta);
            float sin = _radius * angulerVelocity * Mathf.Sin(theta);

            Vector3 velocity = new(cos, 0f, sin);
            _enemyContext.RigidBody.linearVelocity = velocity;

            _enemyContext.RotateFace(velocity);
        }

        public void SetNext(IEnemyBehaviour behaviour)
        {

        }

        public void Update(float deltaTime)
        {

        }
    }
}
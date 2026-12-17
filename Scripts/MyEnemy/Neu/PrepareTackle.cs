/*
Author : _tf y
Date   : 2026/11/25
*/

using SchwesteriumLibrary.Utility;
using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class PrepareTackle : IEnemyBehaviour
    {
        private readonly EnemyContext _enemyContext = null;
        private IEnemyBehaviour _nextBehaviour = null;

        private readonly float _preparationTime = 0f;
        private readonly float _invPreparationTime = 0f;
        private readonly float _pullBackDistance = 0f;
        private readonly float _pullSpeed = 0f;

        private float _stateTimer = 0f;

        public PrepareTackle(EnemyContext context, float preparationTime, float pullBackDistance)
        {
            _enemyContext = context;

            _preparationTime = preparationTime;
            _pullBackDistance = pullBackDistance;

            _invPreparationTime = 1 / preparationTime;
            _pullSpeed = _pullBackDistance * _invPreparationTime;
        }

        public void SetNext(IEnemyBehaviour behaviour)
        {
            _nextBehaviour = behaviour;
        }

        public void Enter()
        {
            _stateTimer = 0f;

            // 毎回同じ動きにならないよう、位相をランダム化（左右どちらから振るかも変わる）
            _wigglePhaseOffset = UnityEngine.Random.value < 0.5f ? 0f : Mathf.PI;

            Debug.Log(nameof(PrepareTackle));
        }

        public void Exit()
        {
            _enemyContext.RigidBody.linearVelocity = Vector3.zero;
        }

        private readonly float _wiggleAmplitude = 0.6f;  //横揺れの強さ
        private readonly float _wiggleFrequency = 3f;    //蛇行の往復回数
        private readonly float _faceWiggleAngle = 15f;   //体の向きを振る角度
        private float _wigglePhaseOffset = 0f;

        public void FixedUpdate(float fixedDeltaTime)
        {
            _stateTimer += fixedDeltaTime;
            var up = new Vector3(0f, 1f, 0f);

            float t = Mathf.Clamp01(_stateTimer * _invPreparationTime);

            //進行方向と
            Vector3 dir = MathUtility.NormalizedDirection(_enemyContext.RigidBody.position, _enemyContext.TargetTransform.position);

            //NormalizedCross
            Vector3 side = default;
            side.x = up.y * dir.z - up.z * dir.y;
            side.y = up.z * dir.x - up.x * dir.z;
            side.z = up.x * dir.y - up.y * dir.x;
            side.Normalize();

            float wave = Mathf.Sin(t * _wiggleFrequency * MathUtility.PI2 + _wigglePhaseOffset);

            float speedCurve = Mathf.Lerp(1.5f, 0.5f, t);

            float wiggleFade = 1f - t * 0.5f;

            Vector3 backVelocity = -dir * (_pullSpeed * speedCurve);
            Vector3 sideVelocity = side * (wave * _wiggleAmplitude * _pullSpeed * wiggleFade);

            _enemyContext.RigidBody.linearVelocity = backVelocity + sideVelocity;

            float yawOffset = wave * _faceWiggleAngle * wiggleFade;
            Vector3 wiggleDir = Quaternion.AngleAxis(yawOffset, up) * dir;
            _enemyContext.RotateFace(wiggleDir);

            if (_stateTimer >= _preparationTime)
            {
                _enemyContext.ChangeState(_nextBehaviour);
            }
        }

        public void Update(float deltaTime)
        {
            
        }
    }
}
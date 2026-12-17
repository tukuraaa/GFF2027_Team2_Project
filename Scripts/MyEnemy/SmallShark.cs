/*
Author : tosa yuto
Date   : 2026/10/14
*/

using SchwesteriumLibrary.Collision;
using SchwesteriumLibrary.Utility;
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AtsumareGyogun
{
    //コサメ
    public class SmallShark : EnemyBase, IGetStunInfo, ITargetSettable
    {
        [SerializeField]
        private SmallSharkParam _param = null;

        private EnemyContext _enemyContext = null;
        private EnemyBehaviourMachine _behaviourMachine = null;

        private AroundStay _around = null;
        private StraightAttack _attack = null;
        private RunAway _runaway = null;
        private ChaseTarget _chase = null;

        [SerializeField]
        private TriggerChecker _searchTrigger = null;
        [SerializeField]
        private TriggerChecker _attackAreaTrigger = null;

        public void SetTarget(Transform target)
        {
            _enemyContext.TargetTransform = target;

            _behaviourMachine.ChangeState(_around);
        }

        protected override void OnInit()
        {
            _damageSource.Collider.enabled = false;
            SetMinimumRepelNum(_param);

            SetUpState();

            _searchTrigger.OnEnter += (_) =>
            {
                _behaviourMachine.ChangeState(_chase);
                AudioManager.Instance.PlaySE("SharkFind");
            };
            _searchTrigger.OnExit += (_) =>
            {
                if (_enemyContext.CurrentBehaviour != _runaway)
                {
                    _behaviourMachine.ChangeState(_around);
                }
            };
            _attackAreaTrigger.OnEnter += (_) =>
            {
                _behaviourMachine.ChangeState(_attack);
                AudioManager.Instance.PlaySE("SmallSharkCharge");
            };
        }



        #region InitFunctions
        private void SetUpState()
        {
            _behaviourMachine = new();
            _enemyContext = new(_rb, null, _behaviourMachine);

            //行動設定
            _around = new AroundStay(_enemyContext, 30f, 7f);
            _chase = new ChaseTarget(_enemyContext, _param.Speed);
            _attack = new StraightAttack(_enemyContext, _param.Speed,
                onEnter: () => _damageSource.Collider.enabled = true,
                onExit: () => _damageSource.Collider.enabled = false
            );

            _runaway = new RunAway(_enemyContext, _param.Speed);
            _attack.SetNext(_runaway);
            _runaway.SetNext(_around);
        }
        #endregion

        protected override void OnFixedUpdate()
        {
            _behaviourMachine.FixedUpdate(Time.fixedDeltaTime);
        }

        protected override void OnAttack(Collider other)
        {
            Debug.Log($"ATTAAAACK!!!bombombomb {other.gameObject.name}");

            var info = new AttackInfo();

            if (other.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(info);
            }
        }

        protected override void OnTakeDamage(AttackInfo info)
        {
            if (IsRepelled(_param.MinimumRepelNum, info.DamageAmount))
            {
                Debug.Log("SmallShark >> oh s**_tf help me");
                Defeat();
                Destroy(gameObject);
                return;
            }
        }

        public StunInfo GetStunInfo()
        {
            return new StunInfo(_param.StunTime, _param.KnockBackDistance);
        }

        protected override void OnRelease()
        {
            _attack.Dispose();
        }
    }
}
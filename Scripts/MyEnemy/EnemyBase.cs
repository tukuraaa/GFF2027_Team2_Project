/*
Author : tosa yuto
Date   : 2026/10/07
*/

using SchwesteriumLibrary.Collision;
using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class EnemyBase : MonoBehaviour, IDamageable, IMinimumRepelNum
    {
        protected Rigidbody _rb = null;

        [SerializeField]
        protected TriggerChecker _damageSource = null;

        public int MinimumRepelNum { get; protected set; } = 0;

        [SerializeField]
        private EnemyActionType _actionType = EnemyActionType.AttackPlayer;
        public EnemyActionType ActionType { get { return _actionType; } }

        [SerializeField]
        private bool _isMidBoss = false;
        public bool IsMidBoss { get => _isMidBoss; }
        public event Action<EnemyBase> OnDefeat;

        [SerializeField]
        private ParticleSystem _deadEffect = null;


        [ContextMenu("ManualInit")]
        public void Init()
        {
            _rb = GetComponent<Rigidbody>();
            _damageSource.OnEnter += OnEnterDamageSource;

            FeverManager.Instance.Register(this);

            OnInit();
        }

        private void FixedUpdate()
        {
            OnFixedUpdate();
        }

        private void OnEnterDamageSource(Collider other)
        {
            //相手のダメージ処理呼び出し
            OnAttack(other);
        }

        /// <summary>
        /// 撃退できるかどうかの判定を行う
        /// </summary>
        /// <param name="self">自身が撃退される魚群の最低数</param>
        /// <param name="other">相手の魚群数</param>
        /// <returns></returns>
        protected bool IsRepelled(int self, int other) => self <= other;

        /// <summary>
        /// 撃退可能最低魚群数を設定する
        /// </summary>
        /// <param name="param"></param>
        protected void SetMinimumRepelNum(EnemyParameterBase param) => MinimumRepelNum = param.MinimumRepelNum;

        protected void Defeat()
        {
            Instantiate(_deadEffect, transform.position, Quaternion.identity);
            OnDefeat?.Invoke(this);
        }

        /// <summary>
        /// ダメージを受けたときに呼ばれる関数
        /// </summary>
        public void TakeDamage(AttackInfo info)
        {
            OnTakeDamage(info);
        }

        //=======継承先でoverrideする関数=======
        /// <summary>
        /// Awake後に呼び出される
        /// </summary>
        protected virtual void OnInit() { }
        /// <summary>
        /// FixedUpdate時に呼び出される
        /// </summary>
        protected virtual void OnFixedUpdate() { }
        /// <summary>
        /// 相手に攻撃を与えるときの処理
        /// </summary>
        /// <param name="other"></param>
        protected virtual void OnAttack(Collider other) { }
        /// <summary>
        /// 相手から攻撃をもらうときの処理
        /// </summary>
        /// <param name="info"></param>
        protected virtual void OnTakeDamage(AttackInfo info) { }
        /// <summary>
        /// リソースの解放を行う OnDestroy時に呼び出される
        /// </summary>
        protected virtual void OnRelease() { }
        //===================================

        private void OnDestroy()
        {
            _damageSource.OnEnter -= OnEnterDamageSource;
            OnDefeat = null;
            OnRelease();
        }
    }
}
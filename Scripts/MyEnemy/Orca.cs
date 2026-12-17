/*
Author : tosa yuto
Date   : 2026/11/11
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class Orca : EnemyBase, ITargetSettable
    {
        [SerializeField]
        private OrcaParam _param = null;

        public event Action OnDead;

        private EnemyContext _enemyContext = null;
        private EnemyBehaviourMachine _behaviourMachine = null;

        private PrepareTackle _prepare = null; //攻撃ヒット時の割り込み処理で必須
        private StraightAttack _attack = null;

        //=======初期化=======
        protected override void OnInit()
        {
            _behaviourMachine = new();
            _enemyContext = new(_rb, null, _behaviourMachine);

            SetMinimumRepelNum(_param);
        }

        public void SetTarget(Transform target)
        {
            _enemyContext.TargetTransform = target;

            SetState();
        }

        private void SetState()
        {
            //行動設定
            var move = new MoveToNest(_enemyContext, _param.MoveSpeed, _param.PreparationDistance);
            _prepare = new PrepareTackle(_enemyContext, _param.PreparationTime, _param.PullBackDistance);
            _attack = new StraightAttack(_enemyContext, _param.TackleSpeed,
                onEnter: () => _damageSource.enabled = true,
                onExit: () => _damageSource.enabled = false
            );

            move.SetNext(_prepare);
            _prepare.SetNext(_attack);
            _attack.SetNext(move);

            _behaviourMachine.ChangeState(move);
        }

        protected override void OnFixedUpdate()
        {
            _behaviourMachine.FixedUpdate(Time.deltaTime);
        }

        //=======攻撃（自分 → 相手）=======
        /// <summary>
        /// 突進中にぶつかった相手へのダメージ処理
        /// 住処ならダメージ、のはず（タックル中のみ判定）
        /// </summary>
        protected override void OnAttack(Collider other)
        {
            //if (!_enemyContext.IsAttacking) return;

            // 住処にヒット → 耐久値を減らす
            if (other.TryGetComponent<IDamageable>(out var damageable))
            {
                var info = new AttackInfo(_param.NestDamage, 0f);
                damageable.TakeDamage(info);

                AudioManager.Instance.PlaySE("BaseHit_Orca");

                // 当たったら仕切り直し
                _behaviourMachine.ChangeState(_prepare);
            }
        }

        //=======被ダメージ（相手 → 自分）=======
        /// <summary>
        /// 魚群のタックルを受けたときの処理
        /// info側に魚群数が入っている想定（FishNumは仮の名前）
        /// </summary>
        protected override void OnTakeDamage(AttackInfo info)
        {
            if (IsRepelled(MinimumRepelNum, info.DamageAmount))
            {
                // 魚群が必要数以上 → 撃退成功！
                Defeat();
                Repel();
            }
            else
            {
                //// 魚群が足りない → 押し負けて魚群の一部が離脱
                //if (info.Attacker != null &&
                //    info.Attacker.TryGetComponent<IFishGroupHolder>(out var holder))
                //{
                //    holder.LoseFish(_param.LostFishNum);
                //}
            }
        }

        private void Repel()
        {
            OnDead?.Invoke();

            // リザルト処理を追加、アルファ版間に合わせるためなのでコード設計はお許しを（中山より）
            StageManager.Instance.ShowResult();

            Destroy(gameObject);
        }

        protected override void OnRelease()
        {
            OnDead = null;
            _attack.Dispose();
        }
    }
}
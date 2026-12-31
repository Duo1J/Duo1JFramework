using System;
using System.Collections.Generic;
using UnityEngine;

namespace Duo1JFramework.Gameplay.BattleSystem
{
    /// <summary>
    /// 判定盒形状
    /// </summary>
    public enum EHitBoxShape
    {
        /// <summary>
        /// 球体
        /// </summary>
        Sphere,

        /// <summary>
        /// 盒体
        /// </summary>
        Box,

        /// <summary>
        /// 扇形 (以Owner朝向)
        /// </summary>
        Sector,
    }

    /// <summary>
    /// 判定盒片段, 检测目标并广播命中
    /// </summary>
    [Serializable]
    public class HitBoxSegment : SequenceSegment
    {
        /// <summary>
        /// 形状
        /// </summary>
        public EHitBoxShape Shape = EHitBoxShape.Sphere;

        /// <summary>
        /// 相对Owner的位置偏移 (X, Y, Z)
        /// </summary>
        public Vector3 Offset = new Vector3(0, 1, 1);

        /// <summary>
        /// 尺寸, Sphere使用x作为半径, Box使用全部, Sector使用x作为半径 y作为角度
        /// </summary>
        public Vector3 Size = new Vector3(1, 1, 1);

        /// <summary>
        /// 检测的Layer掩码
        /// </summary>
        public LayerMask HitLayer = ~0;

        /// <summary>
        /// 检测间隔 (0表示每帧)
        /// </summary>
        public float Interval = 0f;

        /// <summary>
        /// 每目标最多命中次数, <=0为不限
        /// </summary>
        public int MaxHitPerTarget = 1;

        /// <summary>
        /// 命中后应用的Effect配置Id列表
        /// </summary>
        public List<string> ApplyEffectIds = new List<string>();

        [NonSerialized]
        private float lastCheckTime;

        [NonSerialized]
        private Dictionary<CombatUnitController, int> hitCountMap;

        [NonSerialized]
        private Collider[] hits;

        public override SequenceSegment CreateRuntime()
        {
            HitBoxSegment segment = (HitBoxSegment)MemberwiseClone();
            segment.hits = null;
            segment.hitCountMap = null;
            segment.Reset();
            return segment;
        }

        public override void Reset()
        {
            base.Reset();
            lastCheckTime = -999f;
            hitCountMap?.Clear();
        }

        public override void OnEnter(SkillContext ctx)
        {
            lastCheckTime = -999f;
            hitCountMap ??= new Dictionary<CombatUnitController, int>();
            hitCountMap.Clear();
            if (IsInstant)
            {
                DoCheck(ctx);
            }
        }

        public override void OnUpdate(SkillContext ctx, float localTime)
        {
            if (Interval > 0f && (localTime - lastCheckTime) < Interval)
            {
                return;
            }
            lastCheckTime = localTime;
            DoCheck(ctx);
        }

        public override void OnExit(SkillContext ctx)
        {
            hitCountMap?.Clear();
        }

        private void DoCheck(SkillContext ctx)
        {
            if (ctx == null || ctx.Owner == null)
            {
                return;
            }

            Transform ownerTf = ctx.Owner.transform;
            Vector3 worldPos = ownerTf.TransformPoint(Offset);

            hits ??= new Collider[16];
            int count;
            while (true)
            {
                switch (Shape)
                {
                    case EHitBoxShape.Sphere:
                    case EHitBoxShape.Sector:
                        count = Physics.OverlapSphereNonAlloc(worldPos, Size.x, hits, HitLayer, QueryTriggerInteraction.Ignore);
                        break;
                    case EHitBoxShape.Box:
                        count = Physics.OverlapBoxNonAlloc(worldPos, Size * 0.5f, hits, ownerTf.rotation, HitLayer, QueryTriggerInteraction.Ignore);
                        break;
                    default:
                        return;
                }

                if (count < hits.Length)
                {
                    break;
                }
                hits = new Collider[hits.Length * 2];
            }

            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i];
                hits[i] = null;
                if (hit == null)
                {
                    continue;
                }

                CombatUnitController target = hit.GetComponentInParent<CombatUnitController>();
                if (target == null || target == ctx.Owner || !target.IsAlive)
                {
                    continue;
                }

                if (Shape == EHitBoxShape.Sector)
                {
                    Vector3 toTarget = target.transform.position - ownerTf.position;
                    toTarget.y = 0;
                    float angle = Vector3.Angle(ownerTf.forward, toTarget);
                    if (angle > Size.y * 0.5f)
                    {
                        continue;
                    }
                }

                if (MaxHitPerTarget > 0)
                {
                    hitCountMap.TryGetValue(target, out int cnt);
                    if (cnt >= MaxHitPerTarget) continue;
                    hitCountMap[target] = cnt + 1;
                }

                ApplyHit(ctx, target);
            }
        }

        private void ApplyHit(SkillContext ctx, CombatUnitController target)
        {
            if (ApplyEffectIds == null || ApplyEffectIds.Count == 0)
            {
                return;
            }

            for (int i = 0; i < ApplyEffectIds.Count; i++)
            {
                EffectConfig effectConfig = ctx.GetEffectConfig(ApplyEffectIds[i]);
                if (effectConfig == null)
                {
                    Log.Warn($"[HitBoxSegment] 未找到Effect配置: {ApplyEffectIds[i]}");
                    continue;
                }

                target.Effects.Apply(effectConfig, ctx.Owner);
            }
        }
    }
}

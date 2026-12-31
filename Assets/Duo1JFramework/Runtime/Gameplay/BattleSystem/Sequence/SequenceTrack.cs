using System;
using System.Collections.Generic;
using UnityEngine;

namespace Duo1JFramework.Gameplay.BattleSystem
{
    /// <summary>
    /// 序列轨道
    /// </summary>
    [Serializable]
    public class SequenceTrack
    {
        /// <summary>
        /// 轨道名
        /// </summary>
        [SerializeField]
        public string Name;

        /// <summary>
        /// 轨道类型
        /// </summary>
        [SerializeField]
        public ESequenceTrackType Type;

        /// <summary>
        /// 是否禁用
        /// </summary>
        [SerializeField]
        public bool Disabled;

        /// <summary>
        /// 片段列表
        /// </summary>
        [SerializeReference]
        public List<SequenceSegment> Segments = new List<SequenceSegment>();

        /// <summary>
        /// 重置
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < Segments.Count; i++)
            {
                Segments[i].Reset();
            }
        }

        /// <summary>
        /// 按当前时间推进
        /// </summary>
        public void Tick(SkillContext ctx, float prevTime, float curTime)
        {
            if (Disabled)
            {
                return;
            }

            for (int i = 0; i < Segments.Count; i++)
            {
                if (ctx?.Ability is SkillAbility ability && ability.Sequence.Finished)
                {
                    break;
                }

                SequenceSegment seg = Segments[i];
                if (seg.IsInstant)
                {
                    if (prevTime < seg.StartTime && curTime >= seg.StartTime)
                    {
                        Enter(seg, ctx);
                        Exit(seg, ctx);
                    }
                    continue;
                }

                bool inRange = curTime >= seg.StartTime && curTime < seg.EndTime;
                bool crossed = prevTime < seg.StartTime && curTime >= seg.EndTime;
                if (!seg.Entered && (inRange || crossed))
                {
                    Enter(seg, ctx);
                }

                if (seg.Entered && curTime >= seg.StartTime && prevTime < seg.EndTime)
                {
                    try
                    {
                        seg.OnUpdate(ctx, Mathf.Min(curTime, seg.EndTime) - seg.StartTime);
                    }
                    catch (Exception e)
                    {
                        Assert.ExceptHandle(e, $"[SequenceTrack] Segment.OnUpdate {seg.Name} 异常");
                    }
                }

                if (!inRange)
                {
                    Exit(seg, ctx);
                }
            }
        }

        /// <summary>
        /// 强制结束所有进入中的片段
        /// </summary>
        public void ForceExit(SkillContext ctx)
        {
            for (int i = 0; i < Segments.Count; i++)
            {
                Exit(Segments[i], ctx);
            }
        }

        private static void Enter(SequenceSegment seg, SkillContext ctx)
        {
            seg.Entered = true;
            try
            {
                seg.OnEnter(ctx);
            }
            catch (Exception e)
            {
                Assert.ExceptHandle(e, $"[SequenceTrack] Segment.OnEnter {seg.Name} 异常");
            }
        }

        private static void Exit(SequenceSegment seg, SkillContext ctx)
        {
            if (!seg.Entered)
            {
                return;
            }

            seg.Entered = false;
            try
            {
                seg.OnExit(ctx);
            }
            catch (Exception e)
            {
                Assert.ExceptHandle(e, $"[SequenceTrack] Segment.OnExit {seg.Name} 异常");
            }
        }
    }
}
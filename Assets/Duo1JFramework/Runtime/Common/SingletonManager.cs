using Duo1JFramework.Scheduling;
using System.Collections.Generic;

namespace Duo1JFramework
{
    /// <summary>
    /// 单例管理器
    /// </summary>
    /// <see cref="Singleton{T}"/>
    /// <see cref="MonoSingleton{T}"/>
    public class SingletonManager
    {
        /// <summary>
        /// 触发内部单例类
        /// </summary>
        public static void TriggerInner()
        {
            Log.Info("触发内部单例");

            Scheduler.Instance.Trigger();
            GameManager.Instance.Trigger();
        }

        #region Singleton Management

        internal static bool Disposing { get; private set; }

        /// <summary>
        /// 单例集合
        /// </summary>
        private static HashSet<ISingleton> singletonSet = new HashSet<ISingleton>();

        /// <summary>
        /// Mono单例集合
        /// </summary>
        private static HashSet<ISingleton> monoSingletonSet = new HashSet<ISingleton>();

        /// <summary>
        /// 集合中添加单例
        /// </summary>
        public static void AddSingleton(ISingleton singleton)
        {
            if (singleton == null)
            {
                return;
            }

            singletonSet.Add(singleton);
        }

        /// <summary>
        /// 集合中移除单例
        /// </summary>
        public static void RemoveSingleton(ISingleton singleton)
        {
            if (singleton == null)
            {
                return;
            }

            singletonSet.Remove(singleton);
        }

        /// <summary>
        /// 集合中添加Mono单例
        /// </summary>
        public static void AddMonoSingleton(ISingleton MonoSingleton)
        {
            if (MonoSingleton == null)
            {
                return;
            }

            monoSingletonSet.Add(MonoSingleton);
        }

        /// <summary>
        /// 集合中移除Mono单例
        /// </summary>
        public static void RemoveMonoSingleton(ISingleton MonoSingleton)
        {
            if (MonoSingleton == null)
            {
                return;
            }

            monoSingletonSet.Remove(MonoSingleton);
        }

        /// <summary>
        /// 停止所有单例类
        /// </summary>
        public static void DisposeAll()
        {
            if (Disposing)
            {
                return;
            }

            Disposing = true;
            try
            {
                Log.Info("停止所有单例");
                DisposeSet(singletonSet);
                DisposeSet(monoSingletonSet);
            }
            finally
            {
                Disposing = false;
            }
        }

        private static void DisposeSet(HashSet<ISingleton> set)
        {
            List<ISingleton> list = new List<ISingleton>(set);
            foreach (ISingleton singleton in list)
            {
                try
                {
                    singleton?.Dispose();
                }
                catch (System.Exception e)
                {
                    Assert.ExceptHandle(e, $"销毁单例异常: {singleton?.GetType().FullName}");
                }
            }

            set.Clear();
        }

        #endregion Singleton Management

        private SingletonManager()
        {
        }
    }
}

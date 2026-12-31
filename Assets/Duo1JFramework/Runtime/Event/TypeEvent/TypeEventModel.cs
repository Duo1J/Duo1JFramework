using System;
using System.Collections.Generic;

namespace Duo1JFramework.Event
{
    /// <summary>
    /// 类型事件模型
    /// </summary>
    public class TypeEventModel : ITypeEventModel
    {
        /// <summary>
        /// 类型事件字典
        /// </summary>
        private Dictionary<Type, EventListeners<BaseTypeEvent>> typeEventDict = null;

        /// <summary>
        /// 订阅类型事件
        /// </summary>
        public void RegisterType<T>(Action<T> callback) where T : BaseTypeEvent
        {
            Assert.NotNullArg(callback, "callback");

            RegisterTypeInternal(typeof(T), callback, (e) => callback((T)e));
        }

        /// <summary>
        /// 订阅类型事件
        /// </summary>
        public void RegisterType(Type t, Action<BaseTypeEvent> callback)
        {
            Assert.NotNullArg(t, "t");
            Assert.NotNullArg(callback, "callback");

            RegisterTypeInternal(t, callback, callback);
        }

        /// <summary>
        /// 订阅类型事件
        /// </summary>
        private void RegisterTypeInternal(Type t, Delegate callback, Action<BaseTypeEvent> action)
        {
            if (!typeEventDict.TryGetValue(t, out EventListeners<BaseTypeEvent> set))
            {
                set = new EventListeners<BaseTypeEvent>();
                typeEventDict.Add(t, set);
            }

            set.Add(callback, action);
        }

        /// <summary>
        /// 取消订阅类型事件
        /// </summary>
        public bool UnRegisterType<T>(Action<T> callback) where T : BaseTypeEvent
        {
            Assert.NotNullArg(callback, "callback");

            return UnRegisterType(typeof(T), (object)callback);
        }

        /// <summary>
        /// 取消订阅类型事件
        /// </summary>
        public bool UnRegisterType(Type t, Action<BaseTypeEvent> callback)
        {
            Assert.NotNullArg(t, "t");
            Assert.NotNullArg(callback, "callback");

            return UnRegisterType(t, (object)callback);
        }

        /// <summary>
        /// 取消订阅类型事件
        /// </summary>
        public bool UnRegisterType(Type t, object callback)
        {
            Assert.NotNullArg(t, "t");
            Assert.NotNullArg(callback, "callback");

            if (!typeEventDict.TryGetValue(t, out EventListeners<BaseTypeEvent> set))
            {
                Log.ErrorForce($"类型事件 `{t.FullName}` 未找到任何订阅，无法取消");
                return false;
            }

            return callback is Delegate action && set.Remove(action);
        }

        /// <summary>
        /// 取消订阅类型事件下所有注册
        /// </summary>
        public bool UnRegisterType<T>() where T : BaseTypeEvent
        {
            return UnRegisterType(typeof(T));
        }

        /// <summary>
        /// 取消订阅类型事件下所有注册
        /// </summary>
        public bool UnRegisterType(Type t)
        {
            Assert.NotNullArg(t, "t");

            return typeEventDict.Remove(t);
        }

        /// <summary>
        /// 取消订阅类型事件下所有注册
        /// </summary>
        public void UnRegisterTypeAll()
        {
            typeEventDict.Clear();
        }

        /// <summary>
        /// 广播类型事件
        /// </summary>
        public void BroadcastType<T>(T e) where T : BaseTypeEvent
        {
            Assert.NotNullArg(e, "e");

            if (typeEventDict.TryGetValue(typeof(T), out EventListeners<BaseTypeEvent> set))
            {
                set.Broadcast(e);
            }
        }

        public TypeEventModel()
        {
            typeEventDict = new Dictionary<Type, EventListeners<BaseTypeEvent>>();
        }
    }
}

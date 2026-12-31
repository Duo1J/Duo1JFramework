using System;
using System.Collections.Generic;

namespace Duo1JFramework.Event
{
    /// <summary>
    /// 事件模型
    /// </summary>
    public class EventModel : IEventModel
    {
        /// <summary>
        /// 事件字典
        /// </summary>
        private Dictionary<object, EventListeners<object>> eventDict = null;

        /// <summary>
        /// 订阅事件
        /// </summary>
        public void Register(object e, Action<object> callback)
        {
            Assert.NotNullArg(e, "e");
            Assert.NotNullArg(callback, "callback");

            if (!eventDict.TryGetValue(e, out EventListeners<object> set))
            {
                set = new EventListeners<object>();
                eventDict.Add(e, set);
            }

            set.Add(callback, callback);
        }

        /// <summary>
        /// 取消订阅事件
        /// </summary>
        public bool UnRegister(object e, Action<object> callback)
        {
            Assert.NotNullArg(e, "e");
            Assert.NotNullArg(callback, "callback");

            if (!eventDict.TryGetValue(e, out EventListeners<object> set))
            {
                Log.ErrorForce($"事件 `{e.ToString()}` 未找到任何订阅，无法取消");
                return false;
            }

            return set.Remove(callback);
        }

        /// <summary>
        /// 取消订阅事件下所有注册
        /// </summary>
        public bool UnRegister(object e)
        {
            Assert.NotNullArg(e, "e");

            return eventDict.Remove(e);
        }

        /// <summary>
        /// 取消订阅所有事件
        /// </summary>
        public void UnRegisterAll()
        {
            eventDict.Clear();
        }

        /// <summary>
        /// 广播事件
        /// </summary>
        public void Broadcast(object e, object args = null)
        {
            Assert.NotNullArg(e, "e");

            if (eventDict.TryGetValue(e, out EventListeners<object> set))
            {
                set.Broadcast(args);
            }
        }

        public EventModel()
        {
            eventDict = new Dictionary<object, EventListeners<object>>();
        }
    }

    internal class EventListeners<T>
    {
        private readonly Dictionary<Delegate, Action<T>> callbacks = new Dictionary<Delegate, Action<T>>();
        private Action<T>[] snapshot;

        public void Add(Delegate key, Action<T> callback)
        {
            if (!callbacks.ContainsKey(key))
            {
                callbacks.Add(key, callback);
                snapshot = null;
            }
        }

        public bool Remove(Delegate key)
        {
            if (!callbacks.Remove(key))
            {
                return false;
            }

            snapshot = null;
            return true;
        }

        public void Broadcast(T args)
        {
            if (callbacks.Count == 0)
            {
                return;
            }

            if (snapshot == null)
            {
                snapshot = new Action<T>[callbacks.Count];
                callbacks.Values.CopyTo(snapshot, 0);
            }

            foreach (Action<T> callback in snapshot)
            {
                try
                {
                    callback(args);
                }
                catch (Exception e)
                {
                    Assert.ExceptHandle(e, "事件回调异常");
                }
            }
        }
    }
}
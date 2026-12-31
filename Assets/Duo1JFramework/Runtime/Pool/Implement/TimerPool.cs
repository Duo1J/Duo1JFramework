using Duo1JFramework.Scheduling;

namespace Duo1JFramework.ObjectPool
{
    /// <summary>
    /// Timer对象池实例
    /// </summary>
    public class TimerPool : BaseObjectPool<Timer>
    {
        public override void OnPushObject(Timer o)
        {
            o.Dispose();
        }
    }
}

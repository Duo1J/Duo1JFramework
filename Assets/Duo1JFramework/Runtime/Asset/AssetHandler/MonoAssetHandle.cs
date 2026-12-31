using System.Collections.Generic;
using UnityEngine;

namespace Duo1JFramework.Asset
{
    /// <summary>
    /// Monobehaviour资源句柄控制
    /// </summary>
    public class MonoAssetHandle : MonoBehaviour
    {
        private readonly HashSet<IDispose> handleSet = new HashSet<IDispose>();

        public void AddHandle(IDispose handle)
        {
            if (handle != null)
            {
                handleSet.Add(handle);
            }
        }

        private void OnDestroy()
        {
            foreach (IDispose handle in handleSet)
            {
                try
                {
                    handle.Dispose();
                }
                catch (System.Exception e)
                {
                    Assert.ExceptHandle(e, "释放资源句柄异常");
                }
            }

            handleSet.Clear();
        }
    }
}
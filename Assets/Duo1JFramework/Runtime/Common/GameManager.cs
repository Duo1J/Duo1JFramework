using Duo1JFramework.Event;
using UnityEngine;

namespace Duo1JFramework
{
    /// <summary>
    /// 游戏管理器
    /// </summary>
    public class GameManager : MonoSingleton<GameManager>
    {
        private void OnApplicationQuit()
        {
            //Log.Info("OnApplicationQuit");

            Game.IsQuit = true;

            try
            {
                if (EventManager.TryGetInstance(out EventManager eventManager))
                {
                    eventManager.Broadcast(eEvent.APP_QUIT);
                }
            }
            finally
            {
                Framework.Shutdown();
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            if (Game.IsQuit || IsDisposed)
            {
                return;
            }

            if (focus)
                EventManager.Instance.Broadcast(eEvent.APP_FOCUS);
            else
                EventManager.Instance.Broadcast(eEvent.APP_UNFOCUS);
        }

        private void OnApplicationPause(bool pause)
        {
            if (Game.IsQuit || IsDisposed)
            {
                return;
            }

            if (pause)
                EventManager.Instance.Broadcast(eEvent.APP_PAUSE);
            else
                EventManager.Instance.Broadcast(eEvent.APP_RESUME);
        }

        private void OnLowMemory()
        {
            Log.Info("LowMemory");
        }

        protected override void OnInit()
        {
            Application.lowMemory += OnLowMemory;
        }

        protected override void OnDispose()
        {
            Application.lowMemory -= OnLowMemory;
        }
    }
}

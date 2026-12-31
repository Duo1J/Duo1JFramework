using UnityEngine;

namespace Duo1JFramework
{
    /// <summary>
    /// 游戏状态静态类
    /// </summary>
    public class Game
    {
        /// <summary>
        /// 是否在编辑器下
        /// </summary>
        public static bool IsEditor => Application.isEditor;

        /// <summary>
        /// 是否游戏准备退出
        /// </summary>
        public static bool IsQuit { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetQuit()
        {
            IsQuit = false;
        }

        /// <summary>
        /// 是否游戏运行中
        /// </summary>
        public static bool IsPlaying => Application.isPlaying;

        /// <summary>
        /// 是否在预制体Stage
        /// </summary>
        public static bool IsPrefabStage
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// 是否处于调试模式
        /// </summary>
        public static bool IsDebug => IsEditor;

        /// <summary>
        /// 内存清理
        /// </summary>
        public static void GC()
        {
            Framework.GC();
        }

        private Game()
        {
        }
    }
}

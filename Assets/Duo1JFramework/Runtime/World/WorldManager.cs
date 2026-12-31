using Duo1JFramework.Asset;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Duo1JFramework.World
{
    /// <summary>
    /// 世界场景管理器
    /// </summary>
    public class WorldManager : MonoSingleton<WorldManager>
    {
        /// <summary>
        /// 世界加载开始事件
        /// </summary>
        public event Action<WorldData> OnWorldLoadStart;

        /// <summary>
        /// 世界加载成功事件
        /// </summary>
        public event Action<BaseWorldController> OnWorldLoaded;

        /// <summary>
        /// 世界加载失败事件
        /// </summary>
        public event Action<WorldLoadResult> OnWorldLoadFailed;

        /// <summary>
        /// 世界销毁前事件
        /// </summary>
        public event Action<BaseWorldController> OnWorldBeforeDestroy;

        /// <summary>
        /// 世界销毁完成事件
        /// </summary>
        public event Action<string> OnWorldDestroyed;

        /// <summary>
        /// 世界场景控制器字典
        /// </summary>
        private Dictionary<string, BaseWorldController> worldDict;

        /// <summary>
        /// 加载中的世界
        /// </summary>
        private Dictionary<string, WorldLoadRequest> loadingDict;

        private class WorldLoadRequest
        {
            public WorldData Data;
            public readonly List<Action<WorldLoadResult>> Callbacks = new List<Action<WorldLoadResult>>();
        }

        /// <summary>
        /// 世界数量
        /// </summary>
        public int WorldCount => worldDict == null ? 0 : worldDict.Count;

        /// <summary>
        /// 加载中世界数量
        /// </summary>
        public int LoadingWorldCount => loadingDict == null ? 0 : loadingDict.Count;

        /// <summary>
        /// 加载世界场景
        /// </summary>
        public void LoadWorld(WorldData worldData, Action<WorldLoadResult> callback)
        {
            Assert.NotNullArg(worldData, "worldData");
            Assert.NotNullArg(callback, "callback");

            if (IsDisposed)
            {
                callback.InvokeSafe(WorldLoadResult.CreateFail(worldData, "世界管理器已释放"));
                return;
            }

            if (worldDict.TryGetValue(worldData.Name, out BaseWorldController controller))
            {
                callback.InvokeSafe(WorldLoadResult.CreateSuccess(controller.WorldData, controller));
                return;
            }

            if (loadingDict.TryGetValue(worldData.Name, out WorldLoadRequest request))
            {
                request.Callbacks.Add(callback);
                return;
            }

            request = new WorldLoadRequest() { Data = worldData };
            request.Callbacks.Add(callback);
            loadingDict.Add(worldData.Name, request);
            OnWorldLoadStart?.InvokeSafe(worldData);
            if (IsLoading(request))
            {
                try
                {
                    LoadWorldAsset(request);
                }
                catch (Exception e)
                {
                    Assert.ExceptHandle(e);
                    CompleteLoad(request, WorldLoadResult.CreateFail(worldData, e.Message));
                }
            }
        }

        /// <summary>
        /// 重载世界场景
        /// </summary>
        public void ReloadWorld(WorldData worldData, Action<WorldLoadResult> callback = null)
        {
            Assert.NotNullArg(worldData, "worldData");
            DestroyWorld(worldData.Name);

            if (callback == null)
            {
                callback = (_result) => { };
            }

            LoadWorld(worldData, callback);
        }

        /// <summary>
        /// 预加载世界场景
        /// </summary>
        public void PreloadWorld(WorldData worldData, Action<WorldLoadResult> callback = null)
        {
            if (callback == null)
            {
                callback = (_result) => { };
            }

            LoadWorld(worldData, callback);
        }

        /// <summary>
        /// 激活世界场景
        /// </summary>
        public bool ActivateWorld(string worldName)
        {
            if (!TryGetWorld(worldName, out BaseWorldController controller))
            {
                return false;
            }

            controller.gameObject.SetActive(true);
            return true;
        }

        /// <summary>
        /// 反激活世界场景
        /// </summary>
        public bool DeactivateWorld(string worldName)
        {
            if (!TryGetWorld(worldName, out BaseWorldController controller))
            {
                return false;
            }

            controller.gameObject.SetActive(false);
            return true;
        }

        /// <summary>
        /// 销毁世界场景
        /// </summary>
        public void DestroyWorld(string worldName)
        {
            if (loadingDict.TryGetValue(worldName, out WorldLoadRequest request))
            {
                loadingDict.Remove(worldName);
                NotifyCallbacks(request, WorldLoadResult.CreateFail(request.Data, $"取消加载世界`{worldName}`"));
                return;
            }

            if (!worldDict.ContainsKey(worldName))
            {
                return;
            }

            BaseWorldController controller = worldDict[worldName];
            worldDict.Remove(worldName);

            OnWorldBeforeDestroy?.InvokeSafe(controller);
            controller.Destroy();
            OnWorldDestroyed?.InvokeSafe(worldName);
        }

        /// <summary>
        /// 卸载所有世界场景
        /// </summary>
        public void UnloadAllWorlds()
        {
            List<string> worldNameList = new List<string>(worldDict.Keys);
            worldNameList.AddRange(loadingDict.Keys);
            foreach (string worldName in worldNameList)
            {
                DestroyWorld(worldName);
            }
        }

        /// <summary>
        /// 获取世界场景控制器
        /// </summary>
        public BaseWorldController GetWorld(string worldName)
        {
            if (!TryGetWorld(worldName, out BaseWorldController controller))
            {
                Log.ErrorForce($"未找到名为`{worldName}`的世界");
                return null;
            }

            return controller;
        }

        /// <summary>
        /// 是否存在世界场景
        /// </summary>
        public bool HasWorld(string worldName)
        {
            return worldDict.ContainsKey(worldName);
        }

        /// <summary>
        /// 是否正在加载世界场景
        /// </summary>
        public bool IsWorldLoading(string worldName)
        {
            return loadingDict.ContainsKey(worldName);
        }

        /// <summary>
        /// 尝试获取世界场景控制器
        /// </summary>
        public bool TryGetWorld(string worldName, out BaseWorldController controller)
        {
            return worldDict.TryGetValue(worldName, out controller);
        }

        #region Inner

        /// <summary>
        /// 加载世界资源
        /// </summary>
        private void LoadWorldAsset(WorldLoadRequest request)
        {
            WorldData worldData = request.Data;
            if (worldData.Sync)
            {
                IAssetHandle<GameObject> handle = AssetManager.Instance.LoadByTypeSync<GameObject>(worldData.Path, worldData.LoadType);
                LoadWorldAssetPostProcess(handle, request);
            }
            else
            {
                AssetManager.Instance.LoadByType<GameObject>(worldData.Path, (handle) =>
                {
                    LoadWorldAssetPostProcess(handle, request);
                }, worldData.LoadType);
            }
        }

        /// <summary>
        /// 加载世界资源后处理
        /// </summary>
        private void LoadWorldAssetPostProcess(IAssetHandle<GameObject> handle, WorldLoadRequest request)
        {
            if (!IsLoading(request))
            {
                handle?.Release();
                return;
            }

            WorldData worldData = request.Data;
            GameObject go = null;
            BaseWorldController controller;
            try
            {
                go = handle.InstantiateAndBind();
                if (go == null)
                {
                    CompleteLoad(request, WorldLoadResult.CreateFail(worldData, $"加载世界`{worldData.Path}`失败"));
                    return;
                }

                go.name = string.IsNullOrEmpty(worldData.InstanceName) ? worldData.Name : worldData.InstanceName;
                go.SetParent(Root.WorldRoot);

                controller = go.GetComponent<BaseWorldController>();
                if (controller == null)
                {
                    Log.Warn($"世界`{worldData.Path}`未挂载`BaseWorldController`的派生组件, 默认挂载`DefaultWorldController`");
                    controller = go.AddComponent<DefaultWorldController>();
                }

                controller.Init(worldData);
                if (!IsLoading(request))
                {
                    controller.Destroy();
                    return;
                }

                worldDict.Add(worldData.Name, controller);
            }
            catch (Exception e)
            {
                go?.DestroySmart();
                Assert.ExceptHandle(e);
                CompleteLoad(request, WorldLoadResult.CreateFail(worldData, e.Message));
                return;
            }

            CompleteLoad(request, WorldLoadResult.CreateSuccess(worldData, controller));
        }

        private bool IsLoading(WorldLoadRequest request)
        {
            return !IsDisposed && loadingDict.TryGetValue(request.Data.Name, out WorldLoadRequest current) && current == request;
        }

        private void CompleteLoad(WorldLoadRequest request, WorldLoadResult result)
        {
            if (!IsLoading(request))
            {
                return;
            }

            loadingDict.Remove(request.Data.Name);
            if (result.Success)
            {
                OnWorldLoaded?.InvokeSafe(result.Controller);
            }
            else
            {
                Log.ErrorForce(result.Error);
                OnWorldLoadFailed?.InvokeSafe(result);
            }

            NotifyCallbacks(request, result);
        }

        private void NotifyCallbacks(WorldLoadRequest request, WorldLoadResult result)
        {
            foreach (Action<WorldLoadResult> callback in request.Callbacks)
            {
                callback.InvokeSafe(result);
            }
            request.Callbacks.Clear();
        }

        protected override void OnDispose()
        {
            foreach (WorldLoadRequest request in loadingDict.Values)
            {
                request.Callbacks.Clear();
            }
            loadingDict.Clear();
            UnloadAllWorlds();
            loadingDict = null;
            worldDict = null;
        }

        protected override void OnInit()
        {
            worldDict = new Dictionary<string, BaseWorldController>();
            loadingDict = new Dictionary<string, WorldLoadRequest>();
        }

#if UNITY_EDITOR
        public void DrawEditorInfo()
        {
            GUILayout.Label($"世界数量: {WorldCount}");
            GUILayout.Label($"加载中世界数量: {LoadingWorldCount}");

            GUILayout.Space(5);

            GUILayout.Label("已加载世界列表");
            foreach (KeyValuePair<string, BaseWorldController> kv in worldDict)
            {
                BaseWorldController controller = kv.Value;
                ED.Vertical(() =>
                {
                    GUILayout.Label($"名称: {kv.Key}");
                    GUILayout.Label($"路径: {controller.WorldData.Path}");
                    GUILayout.Label($"激活: {controller.gameObject.activeSelf}");
                    GUILayout.Label($"暂停: {controller.Paused}");
                    GUILayout.Label($"控制器: {controller.GetType().Name}");
                }, "box");
            }

            GUILayout.Space(5);

            GUILayout.Label("加载中世界列表");
            foreach (string worldName in loadingDict.Keys)
            {
                GUILayout.Label(worldName);
            }
        }
#endif

        #endregion Inner
    }
}

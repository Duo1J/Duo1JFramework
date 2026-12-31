using Duo1JFramework.Asset;
using Duo1JFramework.Pattern.Pipeline;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Duo1JFramework.Build
{
    /// <summary>
    /// App构建器
    /// </summary>
    public class AppBuilder
    {
        /// <summary>
        /// App构建目标文件夹名
        /// </summary>
        public static readonly string BuildTarFolderName = $"{Application.productName}_Out";

        /// <summary>
        /// 以AppBuildStrategy参数构建App
        /// </summary>
        /// <param name="tarPath">目标文件夹, 需要在外层拼接上`/{AppBuilder.BuildTarFolderName}`</param>
        public static bool BuildApp(string tarPath)
        {
            Assert.NotNullArg(tarPath, "tarPath");
            if (!Directory.Exists(tarPath) && !FileUtil.CheckDir(tarPath))
            {
                return false;
            }

            AppBuildStrategy strategy = AppBuildStrategy.Instance;

            if (strategy.buildAsset)
            {
                if (!BuildAsset(strategy.buildTarget, strategy.assetLoaderType))
                {
                    return false;
                }
            }

            if (strategy.assetLoaderType == EAssetLoaderType.AssetBundle && strategy.ABData.copyAsset)
            {
                if (!CopyAsset(strategy.assetLoaderType))
                {
                    return false;
                }

                if (strategy.ABData.deleteManifest && !AssetBundleBuilder.TryDeleteAllManifestCopy())
                {
                    return false;
                }
            }

            return BuildPlayer(strategy, tarPath);
        }

        /// <summary>
        /// 构建Player
        /// </summary>
        private static bool BuildPlayer(AppBuildStrategy strategy, string tarPath)
        {
            try
            {
                Assert.NotNullArg(tarPath, "tarPath");
                string name = Application.productName;
                if (string.IsNullOrWhiteSpace(name) || name == "." || name == ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    Log.EditorError($"Player名称无效: `{name}`");
                    return false;
                }

                string tarPlayerFolder = $"{tarPath}/{name}";
                string tarPlayerPath = GetPlayerPath(tarPlayerFolder, strategy.buildTarget);
                List<EditorBuildSettingsScene> buildSettingSceneList = GetBuildSettingSceneList();

                bool success = BuildWithBackup(tarPlayerFolder, () =>
                {
                    BuildReport report = BuildPipeline.BuildPlayer(buildSettingSceneList.ToArray(), tarPlayerPath, strategy.buildTarget, strategy.buildOptions);
                    if (report == null || report.summary.result != BuildResult.Succeeded)
                    {
                        Log.EditorError($"Player构建未完成: {report?.summary.result}");
                        return false;
                    }

                    return true;
                });
                if (!success)
                {
                    return false;
                }

                ProjectUtil.OpenExplorer(tarPath);
                Log.EditorInfo($"Player构建成功: `{tarPath}`");

                return true;
            }
            catch (Exception e)
            {
                Log.EditorError($"Player构建失败");
                Assert.ExceptHandle(e);
                return false;
            }
        }

        /// <summary>
        /// 根据目标和类型构建资源
        /// </summary>
        public static bool BuildAsset(BuildTarget buildTarget, EAssetLoaderType assetLoaderType)
        {
            try
            {
                switch (assetLoaderType)
                {
                    case EAssetLoaderType.AssetBundle:
                        {
                            return AssetBundleBuilder.BuildAllAssetBundle(buildTarget, ABBuildStrategy.Instance.PipelineType) == EPipelineState.Success;
                        }
                    case EAssetLoaderType.Addressables:
                        {
                            return AddressablesBuilder.BuildAllAddressables();
                        }
                    default:
                        {
                            Log.EditorError($"资源构建时，加载器类型错误: `{assetLoaderType}`");
                            return false;
                        }
                }
            }
            catch (Exception e)
            {
                Log.EditorError($"资源构建时，构建加载器类型`{assetLoaderType.GetName()}`的资源异常");
                Assert.ExceptHandle(e);
                return false;
            }
        }

        /// <summary>
        /// 根据类型拷贝资源到运行时目录
        /// </summary>
        public static bool CopyAsset(EAssetLoaderType assetLoaderType)
        {
            try
            {
                switch (assetLoaderType)
                {
                    case EAssetLoaderType.AssetBundle:
                        {
                            return AssetBundleBuilder.CopyAllAssetBundleBuild();
                        }
                    case EAssetLoaderType.Addressables:
                        {
                            return AddressablesBuilder.CopyAllAddressablesBuild();
                        }
                    default:
                        {
                            Log.EditorError($"资源拷贝时，加载器类型错误: {assetLoaderType}");
                            return false;
                        }
                }
            }
            catch (Exception e)
            {
                Log.EditorError($"资源拷贝时，拷贝加载器类型`{assetLoaderType.GetName()}`的资源异常");
                Assert.ExceptHandle(e);
                return false;
            }
        }

        #region Tool

        private static string GetPlayerPath(string folder, BuildTarget target)
        {
            string path = $"{folder}/{Application.productName}";
            switch (target)
            {
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return path + ".exe";
                case BuildTarget.StandaloneOSX:
                    return path + ".app";
                case BuildTarget.StandaloneLinux64:
                    return path + ".x86_64";
                case BuildTarget.Android:
                    if (EditorUserBuildSettings.exportAsGoogleAndroidProject)
                    {
                        return folder;
                    }
                    return path + (EditorUserBuildSettings.buildAppBundle ? ".aab" : ".apk");
                default:
                    return folder;
            }
        }

        /// <summary>
        /// 构建失败时恢复上次产物
        /// </summary>
        internal static bool BuildWithBackup(string folder, Func<bool> build)
        {
            folder = Path.GetFullPath(folder).TrimEnd('/', '\\');
            string backup = $"{folder}.{Guid.NewGuid():N}~";
            bool hasBackup = Directory.Exists(folder);
            if (hasBackup)
            {
                Directory.Move(folder, backup);
            }

            bool success = false;
            try
            {
                success = build();
                return success;
            }
            finally
            {
                if (!success)
                {
                    if (Directory.Exists(folder))
                    {
                        Directory.Move(folder, $"{folder}.failed.{Guid.NewGuid():N}~");
                    }

                    if (hasBackup)
                    {
                        Directory.Move(backup, folder);
                    }
                }
                else if (hasBackup)
                {
                    FileUtil.DeleteDir(backup);
                }
            }
        }

        /// <summary>
        /// 获取设置中需构建的设置场景列表
        /// </summary>
        public static List<EditorBuildSettingsScene> GetBuildSettingSceneList()
        {
            IEnumerable<EditorBuildSettingsScene> buildSettingSceneList = EditorBuildSettings.scenes.Where(scene => scene.enabled);
            return new List<EditorBuildSettingsScene>(buildSettingSceneList);
        }

        /// <summary>
        /// 获取设置中需构建的场景列表
        /// </summary>
        public static List<Scene> GetBuildSceneList()
        {
            List<EditorBuildSettingsScene> buildSettingSceneList = GetBuildSettingSceneList();
            List<Scene> buildSceneList = new List<Scene>();

            foreach (EditorBuildSettingsScene buildSettingScene in buildSettingSceneList)
            {
                Scene scene = SceneManager.GetSceneByPath(buildSettingScene.path);
                if (scene != null)
                {
                    buildSceneList.Add(scene);
                }
            }

            return buildSceneList;
        }

        #endregion Tool

        private AppBuilder()
        {
        }
    }
}

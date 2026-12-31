using System;
using System.Text;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Duo1JFramework.Build
{
    /// <summary>
    /// Assetbundle映射数据
    /// </summary>
    public class ABMapData
    {
        #region Field

        /// <summary>
        /// 资源数据映射
        /// </summary>
        [JsonProperty]
        private Dictionary<string, ABMapAssetData> assetDataMap;

        /// <summary>
        /// AssetBundle与Hash映射
        /// </summary>
        [JsonProperty]
        private Dictionary<string, string> ab2HashMap;

        /// <summary>
        /// AssetBundle与CRC映射
        /// </summary>
        [JsonProperty]
        private Dictionary<string, uint> ab2CrcMap;

        /// <summary>
        /// AssetBundle与MD5映射
        /// </summary>
        [JsonProperty]
        private Dictionary<string, string> ab2MD5Map;

        /// <summary>
        /// AssetBundle包命名方式
        /// </summary>
        [JsonProperty]
        private EABNameType abNameType = EABNameType.Hash;

        /// <summary>
        /// 是否构建了CRC校验
        /// </summary>
        [JsonProperty]
        private bool buildABCRC;

        #endregion Field

        #region Data Getter

        /// <summary>
        /// 通过资源路径获取对应AssetBunble名
        /// </summary>
        public string GetABNameByAsset(string assetPath)
        {
            if (assetDataMap.TryGetValue(assetPath, out ABMapAssetData assetData))
            {
                return assetData.ABName;
            }

            Log.ErrorForce($"未在assetDataMap中找到资源 `{assetPath}`");
            return null;
        }

        /// <summary>
        /// 通过资源路径获取资源数据
        /// </summary>
        public ABMapAssetData GetAssetData(string assetPath)
        {
            if (assetDataMap.TryGetValue(assetPath, out ABMapAssetData assetData))
            {
                return assetData;
            }

            Log.ErrorForce($"未在assetDataMap中找到资源 `{assetPath}`");
            return null;
        }

        /// <summary>
        /// 通过AssetBundle名获取Hash
        /// </summary>
        public string GetHashByABName(string abName)
        {
            if (ab2HashMap == null)
            {
                return null;
            }

            if (ab2HashMap.TryGetValue(PathUtil.ABNameUnify(abName), out string hash))
            {
                return hash;
            }
            else
            {
                Log.ErrorForce($"无法获取到Hash, abName: `{PathUtil.ABNameUnify(abName)}`");
                return null;
            }
        }

        /// <summary>
        /// 通过AssetBundle名获取CRC
        /// </summary>
        public uint GetCRCByABName(string abName)
        {
            if (!IsBuildABCRC() || ab2CrcMap == null)
            {
                return 0;
            }

            if (ab2CrcMap.TryGetValue(PathUtil.ABNameUnify(abName), out uint crc))
            {
                return crc;
            }
            else
            {
                Log.ErrorForce($"无法获取到CRC, abName: `{PathUtil.ABNameUnify(abName)}`");
                return 0;
            }
        }

        /// <summary>
        /// 通过AssetBundle名获取MD5
        /// </summary>
        public string GetMD5ByABName(string abName)
        {
            if (ab2MD5Map == null)
            {
                return null;
            }

            if (ab2MD5Map.TryGetValue(PathUtil.ABNameUnify(abName), out string md5))
            {
                return md5;
            }
            else
            {
                Log.ErrorForce($"无法获取到MD5, abName: `{PathUtil.ABNameUnify(abName)}`");
                return null;
            }
        }

        /// <summary>
        /// 获取AssetBundle包命名方式
        /// </summary>
        public EABNameType GetABNameType()
        {
            return abNameType;
        }

        /// <summary>
        /// 是否构建了CRC校验
        /// </summary>
        public bool IsBuildABCRC()
        {
            return buildABCRC;
        }

        #endregion Data Getter

        #region Data Setter

        /// <summary>
        /// 创建ABMapData对象
        /// </summary>
        public static ABMapData Create(Dictionary<string, List<ABMapAssetData>> ab2AssetMap)
        {
            ABMapData abMapData = new ABMapData();
            return abMapData.SetAB2AssetMap(ab2AssetMap);
        }

        /// <summary>
        /// 设置资源与AssetBundle映射
        /// </summary>
        public ABMapData SetAB2AssetMap(Dictionary<string, List<ABMapAssetData>> ab2AssetMap)
        {
            Assert.NotNullArg(ab2AssetMap, "ab2AssetMap");

            assetDataMap = new Dictionary<string, ABMapAssetData>();
            foreach (KeyValuePair<string, List<ABMapAssetData>> kv in ab2AssetMap)
            {
                if (kv.Value == null)
                {
                    continue;
                }

                string key = kv.Key;
                foreach (ABMapAssetData assetData in kv.Value)
                {
                    try
                    {
#if UNITY_EDITOR
                        if (assetDataMap.ContainsKey(assetData.AssetPath))
                        {
                            Log.Error($"asset2ABMap中已包含`{assetData.AssetPath}`, 其值为`{assetDataMap[assetData.AssetPath].AssetPath}`");
                            continue;
                        }
#endif

                        assetDataMap.Add(assetData.AssetPath, assetData);
                    }
                    catch (Exception e)
                    {
                        Assert.ExceptHandle(e);
                    }
                }
            }

            return this;
        }

        /// <summary>
        /// 设置AssetBundle与Hash映射
        /// </summary>
        public ABMapData SetAB2HashMap(Dictionary<string, string> ab2HashMap)
        {
            this.ab2HashMap = ab2HashMap;
            return this;
        }

        /// <summary>
        /// 设置AssetBundle与CRC映射
        /// </summary>
        public ABMapData SetAB2CRCMap(Dictionary<string, uint> ab2CrcMap)
        {
            this.ab2CrcMap = ab2CrcMap;
            return this;
        }

        /// <summary>
        /// 设置AssetBundle与MD5映射
        /// </summary>
        public ABMapData SetAB2MD5Map(Dictionary<string, string> ab2MD5Map)
        {
            this.ab2MD5Map = ab2MD5Map;
            return this;
        }

        /// <summary>
        /// 设置AssetBundle包命名方式
        /// </summary>
        public ABMapData SetABNameType(EABNameType abNameType)
        {
            this.abNameType = abNameType;
            return this;
        }

        /// <summary>
        /// 设置是否构建了CRC校验
        /// </summary>
        public ABMapData SetBuildABCRC(bool buildABCRC)
        {
            this.buildABCRC = buildABCRC;
            return this;
        }

        #endregion Data Setter

        #region Json

        /// <summary>
        /// 解析Json为ABMapData对象
        /// </summary>
        public static ABMapData Parse(string jsonStr)
        {
            Assert.NotNullArg(jsonStr, "jsonStr");
            return JsonUtil.ToObject<ABMapData>(jsonStr);
        }

        /// <summary>
        /// 保存ABMapData对象到文件
        /// </summary>
        /// <param name="encrypt">是否加密, {Def.Asset.EncryptABMapData}</param>
        /// <param name="path">文件路径, 默认值 {PathUtil.GetABMapDataPath()}</param>
        public void SaveToFile(bool encrypt, string path = null, Formatting formatting = Formatting.None)
        {
            Assert.GuardEditor("非Editor下不可保存ABMapData");

            if (string.IsNullOrEmpty(path))
            {
                path = PathUtil.GetABMapDataPath();
            }

            string jsonStr = JsonUtil.ToJson(this, formatting);
            byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonStr);
            if (encrypt)
            {
                jsonBytes = CryptoUtil.AesEncrypt(jsonBytes, Def.Asset.ABMapDataAESKeyByte);
            }

            Assert.Guard(jsonBytes != null && jsonBytes.Length > 0, "AB映射数据为空");
            System.IO.File.WriteAllBytes(path, jsonBytes);
        }

        /// <summary>
        /// 从文件读取ABMapData对象
        /// </summary>
        /// <param name="encrypt">是否加密, {Def.Asset.EncryptABMapData}</param>
        /// <param name="path">文件路径, 默认值 {PathUtil.GetABMapDataPath()}</param>
        public static ABMapData LoadFromFile(bool encrypt, string path = null)
        {
            if (string.IsNullOrEmpty(path))
            {
                path = PathUtil.GetABMapDataPath();
            }

            byte[] jsonBytes = null;
            if (encrypt)
            {
                jsonBytes = CryptoUtil.AesDecrypt(path, Def.Asset.ABMapDataAESKeyByte);
            }
            else
            {
                jsonBytes = FileUtil.ReadAllBytes(path);
            }

            string jsonStr = Encoding.UTF8.GetString(jsonBytes);
            return Parse(jsonStr);
        }

        /// <summary>
        /// 解密并保存到文件
        /// </summary>
        public static bool DecodeToFile(string srcPath, string tarPath)
        {
            return Util.TryCatch(() =>
            {
                ABMapData abMapData = LoadFromFile(true, srcPath);
                abMapData.SaveToFile(false, tarPath, Formatting.Indented);
            });
        }

        #endregion Json

        private ABMapData()
        {
        }
    }
}

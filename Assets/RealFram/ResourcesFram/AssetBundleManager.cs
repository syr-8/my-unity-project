using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;





public class AssetBundleManager : Singleton<AssetBundleManager>
{
    protected string m_ABConfigABName = "assetbundleconfig";
   
    //资源关系依赖配表，可以根据crc来找到对应资源块
    protected Dictionary<uint, ResouceItem> m_ResouceItemDic = new Dictionary<uint, ResouceItem>();

    //储存已加载的AB包，key为crc
    protected Dictionary<uint, AssetBundleItem> m_AssetBundleItemDic = new Dictionary<uint, AssetBundleItem>();
   
    //AssetBundleItem类对象池
    protected ClassObjectPool<AssetBundleItem> m_AssetBundleItemPool =new ClassObjectPool<AssetBundleItem>(500);

    private ClassObjectPool<ResouceItem> m_ResItemPool=new ClassObjectPool<ResouceItem>(500);


    public string ABLoadPath
    {
        get
        {
// #if UNITY_ANDROID
//            return Application.persistentDataPath + "/Origin/";
// #endif
            return Application.streamingAssetsPath + "/";

        }
    }
    public string AesKey =  "2502A";

    //public uint crc = 0;
    /// <summary>
    /// 加载ab配置表
    /// </summary>
    /// <returns></returns>
    public bool LoadAssetBundleConfig()
    {
       

        m_ResouceItemDic.Clear();
        string configPath = ABLoadPath + m_ABConfigABName;//获取ab配置文件对应的AB包所在路径
        string hotpath= HotPatchManager.Instance.CommputeABPath(m_ABConfigABName);
        
        configPath=string.IsNullOrEmpty(hotpath) ? configPath : hotpath;
        
      
        byte[] bytes = AES.AESFileByteDecrypt(configPath, AesKey);//解密
        
        if (bytes == null || bytes.Length == 0)
        {
            Debug.LogError("AssetBundleConfig: 解密后的数据为空！路径：" + configPath);
            return false;
        }

        //原AB从文件夹加载，现从加密后的AB加载
        //AssetBundle configAB = AssetBundle.LoadFromFile(configPath);
        AssetBundle configAB = AssetBundle.LoadFromMemory(bytes);
       
        if (configAB == null)
        {
            Debug.LogError("AssetBundleConfig: 无法加载AB包！路径：" + configPath);
            return false;
        }

        //TextAsset textAsset = configAB.LoadAsset<TextAsset>(m_ABConfigABName);
        TextAsset textAsset = configAB.LoadAsset<TextAsset>("AssetBundleConfig.bytes");
        if (textAsset == null)
        {
            Debug.LogError("AssetBundleConfig is no exist!");
            configAB.Unload(false);
            return false;
        }

        if (textAsset.bytes == null || textAsset.bytes.Length == 0)
        {
            Debug.LogError("AssetBundleConfig: TextAsset数据为空！");
            configAB.Unload(false);
            return false;
        }
        
        AssetBundleConfig config = null;
        try
        {
            using (MemoryStream stream = new MemoryStream(textAsset.bytes))
            {
                BinaryFormatter bf = new BinaryFormatter();
                config = (AssetBundleConfig)bf.Deserialize(stream);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("AssetBundleConfig: 反序列化失败！错误信息：" + e.Message + "\n堆栈：" + e.StackTrace);
            configAB.Unload(false);
            return false;
        }

        if (config == null)
        {
            Debug.LogError("AssetBundleConfig: 反序列化后config为空！");
            configAB.Unload(false);
            return false;
        }

        if (config.ABList == null)
        {
            Debug.LogError("AssetBundleConfig: ABList为空！");
            configAB.Unload(false);
            return false;
        }
        
        for (int i = 0; i < config.ABList.Count; i++)
        {
            ABBase abBase = config.ABList[i];
            if (abBase == null)
            {
                Debug.LogWarning("AssetBundleConfig: ABBase[" + i + "]为空，跳过！");
                continue;
            }

            //ResouceItem item = new ResouceItem();
            ResouceItem item = m_ResItemPool.Spawn(true);
            item.m_Crc = abBase.Crc;
            item.m_AssetName = abBase.AssetName;
            item.m_ABName = abBase.ABName;
            item.m_DependAssetBundle = abBase.ABDependce;
            if (m_ResouceItemDic.ContainsKey(item.m_Crc))
            {
                Debug.LogError("重复的Crc 资源名:" + item.m_AssetName + " ab包名：" + item.m_ABName);
            }
            else
            {
               m_ResouceItemDic.Add(item.m_Crc, item);
            }
        }

        configAB.Unload(false);
        return true;
    }

     /// <summary>
    /// 根据路径的crc加载中间类ResoucItem
    /// </summary>
    /// <param name="crc">根据全路径计算出来的</param>
    /// <returns></returns>
    public ResouceItem LoadResouceAssetBundle(uint crc)
    {
        //判断的配置文件中是否有改资源的记录
        if (!m_ResouceItemDic.TryGetValue(crc, out ResouceItem item) || item == null)
        {
            Debug.LogError(string.Format("LoadResourceAssetBundle error: can not find crc {0} in AssetBundleConfig", crc.ToString()));
            return item;
        }
        //加载AB
        item.m_AssetBundle = LoadAssetBundle(item.m_ABName);

        if (item.m_DependAssetBundle != null)
        {
            for (int i = 0; i < item.m_DependAssetBundle.Count; i++)
            {
                LoadAssetBundle(item.m_DependAssetBundle[i]);
            }
        }

        return item;
    }

    /// <summary>
    /// 加载单个assetbundle根据名字
    /// </summary>
    /// <param name="name">AB包名</param>
    /// <returns></returns>
    private AssetBundle LoadAssetBundle(string name)
    {
        uint crc = Crc32.GetCrc32(name);//现在计算的crc 是根据名称计算出来的 AB包的名称
        //判断当前的AB包是否已经加载了
        if (!m_AssetBundleItemDic.TryGetValue(crc, out AssetBundleItem item))
        {
          
            //修改全路径
             string fullPath = ABLoadPath + name;
            
             string hotpath=HotPatchManager.Instance.CommputeABPath(name);
             fullPath=string.IsNullOrEmpty(hotpath)?fullPath:hotpath;
           
           //解密
            byte[] bytes = AES.AESFileByteDecrypt(fullPath, AesKey);
            //加载AB
            AssetBundle assetBundle = AssetBundle.LoadFromMemory(bytes);
       

            if (assetBundle == null)
               Debug.LogError(" Load AssetBundle Error:" + fullPath);
            //实际项目中AB的数量非常多，也经常会卸载AB，那么我们为了解决.NET的GC，从而使用对象池
            item = m_AssetBundleItemPool.Spawn(true);
            item.assetBundle = assetBundle;
            item.RefCount++;
            m_AssetBundleItemDic.Add(crc, item);//crc  当前AB包的CRC  当前加载出来的AB包  ui 第2次加载该AB，直接对计数引用进行++
        }
        else
        {
            item.RefCount++;
        }
        return item.assetBundle;
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    /// <param name="item"></param>
    public void ReleaseAsset(ResouceItem item)
    {
        if (item == null)
            return;

        if (item.m_DependAssetBundle != null && item.m_DependAssetBundle.Count > 0)
        {
            for (int i = 0; i < item.m_DependAssetBundle.Count; i++)
            {
                UnLoadAssetBundle(item.m_DependAssetBundle[i]);
            }
        }
        UnLoadAssetBundle(item.m_ABName);
    }

    private void UnLoadAssetBundle(string name)
    {
        uint crc = Crc32.GetCrc32(name);//根据AB名称计算出来资源的CRC
        if (m_AssetBundleItemDic.TryGetValue(crc, out AssetBundleItem item) && item != null)
        {
            item.RefCount--;
            if (item.RefCount <= 0 && item.assetBundle != null)
            {
                //1.参数为false时，bundle内的序列化数据将被释放，但是任何从这个bundle中实例化的物体都将完好，所以不能从这个bundle中卸载更多物体
                //2.参数为true时，所有从该bundle中加载的物体也将被销毁，如果场景中有物体引用该资源，引用会丢失
                item.assetBundle.Unload(true);
                item.Rest();
                m_AssetBundleItemPool.Recycle(item);
                m_AssetBundleItemDic.Remove(crc);
            }
        }
    }

    /// <summary>
    /// 根据crc查找ResouceItem
    /// </summary>
    /// <param name="crc">路径的CRC</param>
    /// <returns></returns>
    public ResouceItem FindResourceItme(uint crc)
    {
         m_ResouceItemDic.TryGetValue(crc, out ResouceItem item);
        return item;
    }
}
/// <summary>
/// AB包引用
/// </summary>
public class AssetBundleItem
{
    public AssetBundle assetBundle = null;
    public int RefCount;

    public void Rest()
    {
        assetBundle = null;
        RefCount = 0;
    }
}
/// <summary>
/// 资源中间类（过渡）
/// </summary>
public class ResouceItem
{
    //资源路径的CRC
    public uint m_Crc = 0;
    //该资源的文件名
    public string m_AssetName = string.Empty;// 1.prefab
    //该资源所在的AssetBundle
    public string m_ABName = string.Empty;//...../ui/
    //该资源所依赖的AssetBundle
    public List<string> m_DependAssetBundle = null;
    //该资源加载完的AB包
    public AssetBundle m_AssetBundle = null;

    //------------------------以下主要针对资源-----------------------------
    /// <summary>
    /// 加载出来的资源对象,如果是个游戏物体，当前虽然被加载了（当前仅仅加载到了内存中）并没有实例化在场景中
    /// </summary>
    public Object m_Obj = null;
    /// <summary>
    /// 资源唯一标识
    /// </summary>
    public int m_Guid = 0;
    /// <summary>
    /// 资源最后所使用的时间
    /// 我们可以利用这个最后使用的时间来自动的控制当前资源什么时候卸载
    /// </summary>
    public float m_LastUseTime = 0.0f;//LRU 2022年10月14日15：54分   16:54分  自动的清理超时的资源  自定义的超时间 10分
    /// <summary>
    /// 资源引用计数  unity 规定  ab包不能多次加载  1 当前资源的计数为0  框架会自动的清理
    /// </summary>
    protected int m_RefCount = 0;  
    /// <summary>
    /// 是否跳场景清掉
    /// </summary>
    public bool m_Clear = true;
   
    public int RefCount
    {
        get { return m_RefCount; }
        set
        {
            m_RefCount = value;
            if (m_RefCount < 0)
            {
                Debug.LogError("refcount < 0" + m_RefCount + " ," + (m_Obj != null ? m_Obj.name : "name is null"));
            }
        }
    }
}

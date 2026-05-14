using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

/// <summary>
/// 资源的加载优先级
/// </summary>
public enum LoadResPriority
{
    Low,
    Mid,
    High,
    Count
}

/// <summary>
/// 异步加载资源的任务
/// </summary>
public class AsyncLoadResParm
{
    public List<AsyncCallBack> CallBackList = new List<AsyncCallBack>();
    public uint Crc { get; set; }

    /// <summary>
    /// 资源路径
    /// </summary>
    public string Path { get; set; }

    /// <summary>
    /// 资源加载优先级
    /// </summary>
    public LoadResPriority Priority { get; set; } = LoadResPriority.Mid;

    public bool IsSprite { get; set; } = false;

    public void Reset()
    {
        Crc = 0;
        Path = null;
        Priority = LoadResPriority.Mid;
        IsSprite = false;
    }
}

public class AsyncCallBack
{
    //不实例化的资源加载完成的回调
    public OnAsyncResFinish OnFinish { get; set; }

    public object Param1 = null, Param2 = null, Param3 = null;

    public void Reset()
    {
        OnFinish = null;
        Param1 = null;
        Param2 = null;
        Param3 = null;
    }
}

/// <summary>
/// 异步加载资源完成时的回调函数
/// </summary>
public delegate void OnAsyncResFinish(object obj, object param1 = null, object param2 = null, object param3 = null);

/// <summary>
/// 资源加载器
/// 负责加载和管理资源，提供资源缓存和引用计数功能
/// </summary>
public class ResourceLoader : Singleton<ResourceLoader>
{
    /// <summary>
    /// 资源缓存字典，key为资源的CRC值，value为资源项
    /// </summary>
    private Dictionary<uint, ResouceItem> m_ResourceCacheDic = new Dictionary<uint, ResouceItem>();

    /// <summary>
    /// 资源缓存链表，用于LRU缓存管理
    /// </summary>
    private CMapList<ResouceItem> m_ResourceCacheLink = new CMapList<ResouceItem>();

    #region 异步加载相关

    protected ClassObjectPool<AsyncLoadResParm> m_AsyncLoadResParmPool = new ClassObjectPool<AsyncLoadResParm>(500);

    protected ClassObjectPool<AsyncCallBack> m_AsyncCallBackPool = new ClassObjectPool<AsyncCallBack>(500);

    //资源优先级队列
    protected List<AsyncLoadResParm>[] m_LoadingAssetsList = new List<AsyncLoadResParm>[(int)LoadResPriority.Count];
    protected Dictionary<uint, AsyncLoadResParm> m_LoadingAssetsDict = new Dictionary<uint, AsyncLoadResParm>();
    private const int MAXCOUNT = 500;

    #endregion

    public void Init(MonoBehaviour mono)
    {
        for (int i = 0; i < (int)LoadResPriority.Count; i++)
        {
            m_LoadingAssetsList[i] = new List<AsyncLoadResParm>();
        }
        mono.StartCoroutine(LoadResouce());
    }
    
    

    /// <summary>
    /// 异步加载接口
    /// </summary>
    /// <param name="path">资源路径</param>
    /// <param name="dealFinish">加载完成回调函数</param>
    /// <param name="priority">加载优先级</param>
    /// <param name="param1"></param>
    /// <param name="param2"></param>
    /// <param name="param3"></param>
    public void AsyncLoadResources(string path, OnAsyncResFinish dealFinish, LoadResPriority priority,bool isSprite ,
        object param1 = null, object param2 = null, object param3 = null)
    {
        uint crc = Crc32.GetCrc32(path);
        ResouceItem item = GetResourceItem(crc);
        if (item != null) //如果资源不为空，则表示当前资源已经被加载过了
        {
            Debug.LogError(444444444444444444);
            dealFinish?.Invoke(item.m_Obj, param1, param2, param3);
            return;
        }

        if (!m_LoadingAssetsDict.TryGetValue(crc, out AsyncLoadResParm para) || para == null)
        {
            para = m_AsyncLoadResParmPool.Spawn(true);
            para.Crc = crc;
            para.Path = path;
            para.Priority = priority;
            para.IsSprite=isSprite;
            m_LoadingAssetsDict.Add(crc, para);
            m_LoadingAssetsList[(int)priority].Add(para);
        }

        AsyncCallBack callback = m_AsyncCallBackPool.Spawn(true);
        callback.OnFinish = dealFinish; //保存的事玩家的回调
        callback.Param1 = param1;
        callback.Param2 = param2;
        callback.Param3 = param3;
        para.CallBackList.Add(callback);
    }


    /// 声明一个携程
    IEnumerator LoadResouce()
    {
        List<AsyncCallBack> callBackList = null;
        long lastYieldTime = System.DateTime.Now.Ticks;//作用：我们异步加载的时候，如果某个资源加载的时间过长，也就是说加载超时
        while (true)
        {
            bool haveYield = false;
            for (int i = 0; i < (int)LoadResPriority.Count; i++)
            {
                if (m_LoadingAssetsList[(int)LoadResPriority.High].Count > 0)
                {
                    i = (int)LoadResPriority.High;
                }
                else if (m_LoadingAssetsList[(int)LoadResPriority.Mid].Count > 0)
                {
                    i = (int)LoadResPriority.Mid;
                }

                //获取当前优先级的资源列表
                List<AsyncLoadResParm> loadingList = m_LoadingAssetsList[i];
                if (loadingList.Count <= 0)
                {
                    continue;
                }
              
               
                AsyncLoadResParm loadingItem = loadingList[loadingList.Count - 1];
                //AsyncLoadResParm loadingItem = loadingList[^1];
                loadingList.RemoveAt(loadingList.Count - 1);
 
                callBackList = loadingItem.CallBackList;
                Object obj = null; //加载完成的资源对象
                ResouceItem item = null;
       
                if (obj == null)
                {
                    //判断当前资源是否已经被加载过了
                    item = GetResourceItem(loadingItem.Crc);
                    if (item == null)
                    {
                        
                        //加载资源对应的AB包
                        item = AssetBundleManager.Instance.LoadResouceAssetBundle(loadingItem.Crc);
                    }
 
                    if (item != null && item.m_AssetBundle != null)
                    {
                        //从AB包中异步加载资源
                        AssetBundleRequest abRequest = null;
                        //注意异步加载资源，如果是图片必须严格的指定类型，否则加载会失败
                        if (loadingItem.IsSprite)
                            abRequest = item.m_AssetBundle.LoadAssetAsync<Sprite>(item.m_AssetName);
                        else
                            abRequest = item.m_AssetBundle.LoadAssetAsync(item.m_AssetName);
                        yield return abRequest; //等待资源加载完成
                        if (abRequest.isDone) //判断资源是否加载完成
                        {
                            obj = abRequest.asset;
                        }
                    }
                   
                     //缓存加载出来的资源
                     CacheResource( ref item, loadingItem.Crc, obj);
                     for (int j = 0; j < callBackList.Count; j++) //遍历的事同一帧内加载同一个资源
                     {
                         AsyncCallBack callBack = callBackList[j];
                         if (callBack != null && callBack.OnFinish != null)
                         {
                             callBack.OnFinish?.Invoke(obj, callBack.Param1, callBack.Param2, callBack.Param3);
                             callBack.OnFinish = null;
                         }

                         callBack.Reset();
                         m_AsyncCallBackPool.Recycle(callBack);
                     }


                     obj = null;
                     callBackList.Clear();
                     m_LoadingAssetsDict.Remove(loadingItem.Crc);

                     loadingItem.Reset();
                     m_AsyncLoadResParmPool.Recycle(loadingItem);
                      /**/
                }
               
            }
            //如果等待的时间超过30秒，则强制yield
            if (!haveYield||System.DateTime.Now.Ticks - lastYieldTime > 30000000)
            {
               lastYieldTime = System.DateTime.Now.Ticks;
                yield return null;
            }
        }


//首先从优先级列表中获取一个任务
//异步加载任务中记录的资源
//调用回调方法，回调上层逻辑
    }

    public ResouceItem GetResourceItem(uint crc)
    {
        if (m_ResourceCacheDic.TryGetValue(crc, out ResouceItem item))
        {
            item.RefCount++;
            item.m_LastUseTime = Time.realtimeSinceStartup; //从游戏开始到现在的时间
        }

        return item;
    }

    public void CacheResource( ref ResouceItem item, uint crc, Object obj, int addRefCount = 1)
    {
        WashOut();
        if (item == null)
            Debug.LogError("ResourcesItem is null,Path:" + crc);
        if (obj == null)
            Debug.LogError("ResourcesLoad is Fail,Path:" + crc);
        item.m_Obj = obj;
        item.m_Guid = obj.GetInstanceID();
        item.m_LastUseTime = Time.realtimeSinceStartup;
        item.RefCount += addRefCount;
        if (m_ResourceCacheDic.TryGetValue(item.m_Crc, out ResouceItem oldItem))
        {
            m_ResourceCacheDic[item.m_Crc] = item;
        }
        else
        {
            m_ResourceCacheDic.Add(item.m_Crc, item);
        }
    }

    /// <summary>
    /// LRU策略：清除过期资源
    /// </summary>
    protected void WashOut()
    {
        while (m_ResourceCacheLink.Size() > MAXCOUNT)
        {
            for (int i = 0; i < MAXCOUNT / 5; i++)
            {
                ResouceItem item = m_ResourceCacheLink.Back();
                float time = Time.realtimeSinceStartup; //游戏开始到现在的时间单位秒

                if (time - item.m_LastUseTime / 60 > 900)
                {
                    DestoryResourItem(item, true);
                }
            }
        }
    }


    /// <summary>
    /// 加载资源（泛型方法）
    /// </summary>
    /// <typeparam name="T">资源类型（Texture2D, AudioClip等）</typeparam>
    /// <param name="path">资源路径，包含后缀名（如："Prefabs/Player.prefab"）</param>
    /// <returns>加载的资源对象，如果加载失败返回null</returns>
    public T LoadResource<T>(string path) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("ResourceLoader.LoadResource: 资源路径为空！");
            return null;
        }

        // 1. 将路径转换为CRC
        uint crc = Crc32.GetCrc32(path);

        // 2. 判断资源缓存的字典是否存在当前需要加载的资源
        if (m_ResourceCacheDic.TryGetValue(crc, out ResouceItem cachedItem) && cachedItem != null)
        {
            
            // 如果存在：则当前资源的计数引用增加1，并返回当前的资源
            cachedItem.RefCount++;
            cachedItem.m_LastUseTime = Time.realtimeSinceStartup; //从游戏开始到现在的时间

            // 如果资源对象还未加载，尝试从AB包加载
            if (cachedItem.m_Obj == null && cachedItem.m_AssetBundle != null)
            {
                cachedItem.m_Obj = cachedItem.m_AssetBundle.LoadAsset<T>(cachedItem.m_AssetName);
                if (cachedItem.m_Obj == null)
                {
                    Debug.LogError($"ResourceLoader.LoadResource: 从AB包加载资源失败！路径：{path}，资源名：{cachedItem.m_AssetName}");
                }
            }

            return cachedItem.m_Obj as T;
        }

        // 如果不存在，执行以下流程
        // 1. 调用AssetBundleManager进行加载该资源对应的AB包
        ResouceItem resourceItem = AssetBundleManager.Instance.LoadResouceAssetBundle(crc);

        if (resourceItem == null)
        {
            Debug.LogError($"ResourceLoader.LoadResource: 无法加载资源AB包！路径：{path}，CRC：{crc}");
            return null;
        }

        if (resourceItem.m_AssetBundle == null)
        {
            Debug.LogError($"ResourceLoader.LoadResource: AB包为空！路径：{path}，AB包名：{resourceItem.m_ABName}");
            return null;
        }

        // 2. 利用加载出来的AB包进行加载资源
        T asset = resourceItem.m_AssetBundle.LoadAsset<T>(resourceItem.m_AssetName);

        if (asset == null)
        {
            Debug.LogError(
                $"ResourceLoader.LoadResource: 从AB包加载资源失败！路径：{path}，资源名：{resourceItem.m_AssetName}，AB包名：{resourceItem.m_ABName}");
            return null;
        }

        // 设置资源对象
        resourceItem.m_Obj = asset;

        // 将该资源的计数引用增加1
        resourceItem.RefCount++;

        // 更新最后使用时间
        resourceItem.m_LastUseTime = Time.realtimeSinceStartup;

        // 最后，将该资源添加到字典进行缓存 todo 
        m_ResourceCacheDic.Add(crc, resourceItem);

        return asset;
    }

    /// <summary>
    /// 为ObjManager准备
    /// 作用仅仅加载实例化游戏物体的的预制体
    /// </summary>
    /// <param name="crc"></param>
    /// <param name="objItem"></param>
    /// <returns></returns>
    public ResouceItem LoadResource(uint crc, ObjItem objItem)
    {
        if (objItem == null)
            return null;
       ResouceItem resItem= GetResourceItem(crc);
       if (resItem != null)
       {
           objItem.m_ResItem = resItem;
           return resItem;
       }

       Object obj = null;
       resItem= AssetBundleManager.Instance.LoadResouceAssetBundle(crc);
       if (resItem != null&&resItem.m_AssetBundle!=null)
       {
           if (resItem.m_Obj != null)
               obj = resItem.m_Obj;
           else
                obj=resItem.m_AssetBundle.LoadAsset<Object>(resItem.m_AssetName);
           
       }
       //缓存
       CacheResource(ref resItem, crc, obj);
       objItem.m_ResItem = resItem;
       return resItem;
    }

    protected void DestoryResourItem(ResouceItem item, bool destoryCache = false)
    {
        // 1. 判断Item不能为空或者Item.RefCount不能大于0
        if (item == null || item.RefCount > 0)
        {
            return;
        }

        // 2. 判断destoryCache是为假，如果为假则将该资源缓存到链表中，并且return
        if (!destoryCache)
        {
            // 将资源添加到链表头部（LRU策略）
            m_ResourceCacheLink.InsertToHead(item);
            return;
        }

        // 3. 判断资源缓存池是否有该资源，如果没有则退出，否则从缓存池字典中删除记录
        uint itemCrc = item.m_Crc;

        if (!m_ResourceCacheDic.Remove(itemCrc))
        {
            return;
        }

        //从链表中删除对应的节点
        m_ResourceCacheLink.Remove(item);

        // 4. 调用AssetBundleManager中的卸载方法
        AssetBundleManager.Instance.ReleaseAsset(item);

        // 5. 彻底的将资源从内存中卸载
        if (item.m_Obj != null)
        {
            Resources.UnloadAsset(item.m_Obj);
            item.m_Obj = null;
        }

        // 强制垃圾回收未使用的资源
        Resources.UnloadUnusedAssets();
    }

    /// <summary>
    /// 根据ObjItem增加计数引用
    /// </summary>
    /// <param name="item"></param>
    /// <param name="count"></param>
    /// <returns></returns>
    public int InCreaseResouceRef(ObjItem item,int count=1)
    {
        return item!=null? InCreaseResouceRef(item.Crc,count):0;
    }

    public int InCreaseResouceRef(uint crc = 0, int count = 1)
    {
        if(!m_ResourceCacheDic.TryGetValue(crc,out ResouceItem item)||item==null)
        {
            return 0;
        }
        item.RefCount += count;
        item.m_LastUseTime = Time.realtimeSinceStartup;
        return item.RefCount;
    }

    public void ReleaseReource(ObjItem resObj, bool destoryCache)
    {
       if(resObj==null)
       {
         return;
       }

       if (!m_ResourceCacheDic.TryGetValue(resObj.Crc, out ResouceItem resItem))
       {
           Debug.LogError($"ResourceCacheDic字典中不存在该资源{resObj.m_Obj.name} 可能多次释放了");
       }
       GameObject.Destroy(resObj.m_Obj);//删除实例化出来的游戏物体
       resItem.RefCount--;
       DestoryResourItem(resItem, destoryCache);
    }

    /// <summary>
    /// 根据ObjItem减少计数引用
    /// </summary>
    /// <param name="resObj"></param>
    /// <param name="count"></param>
    /// <exception cref="NotImplementedException"></exception>
    public int DecreaseResouceRef(ObjItem resObj,int count=1)
    {
        if (!m_ResourceCacheDic.TryGetValue(resObj.Crc, out ResouceItem resItem))
        {
            return 0;
        }
        resItem.RefCount -= count;
        return resItem.RefCount;
    }
}
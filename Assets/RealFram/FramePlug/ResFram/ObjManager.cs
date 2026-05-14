using System.Collections;
using System.Collections.Generic;
using System.Resources;
using Unity.VisualScripting.Antlr3.Runtime.Tree;
using UnityEngine;


public class ObjItem
{
    public uint Crc;
    public ResouceItem m_ResItem;
    public GameObject m_Obj;
    /// <summary>
    /// 是否已经放回对象池
    /// </summary>
    public bool m_Already = false;
    /// <summary>
    /// 是否放到场景节点下
    /// </summary>
    public bool m_SetSceneParent = false;
    public long m_ObjID;
   //================================================
   public OnAsyncResFinish m_OnAsyncResFinish;
   public object m_Param1 = null, m_Param2 = null, m_Param3 = null;
  
    public void Reset()
    {
        Crc = 0;
        m_ResItem = null;
        m_Obj = null;
        m_Already = false;
        m_SetSceneParent = false;
        m_OnAsyncResFinish = null;
        m_Param1 = m_Param2 = m_Param3 = null;
        m_ObjID = 0;    
    }
}
public class ObjManager : Singleton<ObjManager>
{
    /// <summary>
    /// 对象池节点
    /// </summary>
    public Transform RecylePoolTrs;
/// <summary>
/// 场景节点
/// </summary>
    public Transform ScenesTrs;

/// <summary>
/// 保存的是所有回收回来的游戏物体
/// </summary>
    public Dictionary<uint, List<ObjItem>> m_ObjectPoolDic = new Dictionary<uint, List<ObjItem>>();
/// <summary>
/// 暂存实例化出来的游戏物体
/// </summary>
    public Dictionary<int, ObjItem> m_ResouceObjDic = new Dictionary<int, ObjItem>();

    private ClassObjectPool<ObjItem> m_ObjItemClassPool = new ClassObjectPool<ObjItem>(500);

    /// <summary>
    /// 异步加载任务跟踪字典，key为任务ID，value为ObjItem
    /// </summary>
    private Dictionary<long, ObjItem> m_AsyncLoadingTasks = new Dictionary<long, ObjItem>();

    /// <summary>
    /// 下一个可用的任务ID
    /// </summary>
    private long m_NextTaskId = 1;

    public void Init(Transform recylePool, Transform scenePool)
    {
        RecylePoolTrs=recylePool;
        ScenesTrs=scenePool;
    }

    /// <summary>
    /// 异步实例化GameObject接口
    /// </summary>
    /// <param name="path">资源的路径</param>
    /// <param name="dealFinish">加载完成回调函数</param>
    /// <param name="priority">加载优先级</param>
    /// <param name="setSceneObj">是否放到场景节点下</param>
    /// <param name="param1">回调参数1</param>
    /// <param name="param2">回调参数2</param>
    /// <param name="param3">回调参数3</param>
    public long AsyncInstantiateObject(string path, OnAsyncResFinish dealFinish, LoadResPriority priority = LoadResPriority.Mid, bool setSceneObj = false, object param1 = null, object param2 = null, object param3 = null)
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("AsyncInstantiateObject: 资源路径不能为空！");
            return 0;
        }

        uint crc = Crc32.GetCrc32(path);

        // 检查对象池是否有可用对象
        ObjItem item = GetObjectFromPool(crc);
        if (item != null && item.m_Obj != null)
        {
            // 对象池中有可用对象，直接使用
            item.m_Obj.SetActive(true);
            item.m_Already = false;

            // 设置父节点
            if (setSceneObj)
                item.m_Obj.transform.SetParent(ScenesTrs, false);
            else
                item.m_Obj.transform.parent = null;

            // 缓存到实例化对象字典
            int goID = item.m_Obj.GetInstanceID();
            if (!m_ResouceObjDic.ContainsKey(goID))
                m_ResouceObjDic.Add(goID, item);
            
            // 立即执行回调
            dealFinish?.Invoke(item.m_Obj, param1, param2, param3);
            return item.m_ObjID;
        }

        // 对象池中没有可用对象，通过ResourceLoader异步加载资源
        // 生成任务ID
        long taskId = m_NextTaskId++;

        // 创建ObjItem用于跟踪异步任务
        item = m_ObjItemClassPool.Spawn(true);
        item.Crc = crc;
        item.m_SetSceneParent = setSceneObj;
        item.m_OnAsyncResFinish = dealFinish;
        item.m_Param1 = param1;
        item.m_Param2 = param2;
        item.m_Param3 = param3;
        item.m_ObjID = taskId;

        // 添加到异步任务跟踪字典
        m_AsyncLoadingTasks[taskId] = item;

        // 调用ResourceLoader的异步加载方法
        ResourceLoader.Instance.AsyncLoadResources(path,
            (obj, resParam1, resParam2, resParam3) => OnResourceLoadedComplete(obj as UnityEngine.Object, item),
            priority, false); // GameObject预制体不是Sprite

        return taskId;
    }

    /// <summary>
    /// 资源加载完成的回调处理
    /// </summary>
    private void OnResourceLoadedComplete(Object obj, ObjItem item)
    {
        // 从异步任务跟踪字典中移除
        m_AsyncLoadingTasks.Remove(item.m_ObjID);

        GameObject result = null;

        if (obj != null)
        {
            // 使用已创建的ObjItem
            item.m_ResItem = ResourceLoader.Instance.GetResourceItem(item.Crc);

            // 实例化GameObject
            item.m_Obj = GameObject.Instantiate(obj) as GameObject;

            if (item.m_Obj != null)
            {
                // 设置父节点
                if (item.m_SetSceneParent && ScenesTrs != null)
                    item.m_Obj.transform.SetParent(ScenesTrs, false);
                else
                    item.m_Obj.transform.parent = null;

                // 缓存到实例化对象字典
                int goID = item.m_Obj.GetInstanceID();
                m_ResouceObjDic.TryAdd(goID, item);

                result = item.m_Obj;
            }
            else
            {
                Debug.LogError("AsyncInstantiateObject: GameObject实例化失败！");
            }
        }
        else
        {
            Debug.LogError($"AsyncInstantiateObject: 资源加载失败，CRC: {item.Crc}");
        }

        // 执行用户回调
        item.m_OnAsyncResFinish?.Invoke(result, item.m_Param1, item.m_Param2, item.m_Param3);

        // 注意：这里不回收ObjItem，因为它现在已经在m_ResouceObjDic中被引用了
        // 只有在ReleaseObject时才会回收
    }

    /// <summary>
    /// 实例化的接口
    /// </summary>
    /// <param name="path">资源的路径</param>
    /// <param name="setSceneObj">是否放到场景节点下</param>
    /// <returns></returns>
    public GameObject InstantiateObject(string path,bool setSceneObj=false)
    {
        uint crc = Crc32.GetCrc32(path);
      ObjItem item=  GetObjectFromPool(crc);//判断该游戏物体在资源池中是否存在
      //如果缓存池没有的情况下
      if (item == null)
      {
          item = m_ObjItemClassPool.Spawn(true);
          item.Crc = crc;
          item.m_ResItem = ResourceLoader.Instance.LoadResource(crc, item);

          if (item.m_ResItem != null)
          {
              //实例化
              item.m_Obj = GameObject.Instantiate(item.m_ResItem.m_Obj) as GameObject;
          }
      }
      if(setSceneObj)
          item.m_Obj.transform.SetParent(ScenesTrs,false);
      else
      {
          item.m_Obj.transform.parent = null;
      }

      int goID = item.m_Obj.GetInstanceID();
      //缓存实例化出来的资源
      if(!m_ResouceObjDic.ContainsKey(goID))
          m_ResouceObjDic.Add(goID, item);
          
   
      return item.m_Obj;
    }

    /// <summary>
    /// 从缓存池取一个游戏物体
    /// </summary>
    /// <param name="crc"></param>
    /// <returns></returns>
    private ObjItem GetObjectFromPool(uint crc)
    {
        if(m_ObjectPoolDic.TryGetValue(crc,out List<ObjItem> objList) && objList!=null && objList.Count>0)
        {
            //从资源池中拿一个物体出来，那么这个游戏物体的计数引用也得要增加1个
            ResourceLoader.Instance.InCreaseResouceRef(crc);
            //放回这个游戏物体数据？
            ObjItem resObj= objList[objList.Count - 1];
            return resObj;
            //index
        }
        return null;
    }

    /// <summary>
    /// 回收一个游戏物体
    /// </summary>
    /// <param name="obj"></param>
    /// <param name="MaxCacheCount"></param>
    /// <param name="destoryCache"></param>
    /// <param name="recycleParent"></param>
    public void ReleaseObject(GameObject obj, int MaxCacheCount = -1, bool destoryCache = false,
        bool recycleParent = false)
    {
        if(obj==null)
            return;
        int tempId = obj.GetInstanceID();
        if (!m_ResouceObjDic.TryGetValue(tempId, out ObjItem resObj))
        {
            Debug.LogError(obj.name+"对象不是通过ObjManager创建的");
            return;
        }

        if (resObj == null)
        {
            Debug.LogError("缓存的ObjItem为空");
            return;
        }

        if (resObj.m_Already)
        {
            Debug.LogError("该对象已经放回到了对象池，检测自己是否还在使用");
            return;
        }
        #if UNITY_EDITOR
        obj.name += "(Recycle)";
#endif
        List<ObjItem> st = null;
        if (MaxCacheCount == 0)//如果回收数量为0则将该物体从内存中清理掉
        {
            m_ResouceObjDic.Remove(tempId);
            ResourceLoader.Instance.ReleaseReource(resObj,destoryCache);
            resObj.Reset();
            m_ObjItemClassPool.Recycle(resObj);
        }
        else
        {
            if (!m_ObjectPoolDic.TryGetValue(resObj.Crc, out st) || st == null)
            {
                st =new List<ObjItem>();
                m_ObjectPoolDic.Add(resObj.Crc, st);
            }

            if (resObj.m_Obj)//需要回收的游戏物体存在
            {
                if(recycleParent)
                    resObj.m_Obj.transform.SetParent(RecylePoolTrs,false);
                else
                {
                    resObj.m_Obj.SetActive(false);
                }
            }

            if (MaxCacheCount < 0 || st.Count < MaxCacheCount)//判断缓存池是否已经达到了最大的容量，如果最大容量小于0，则表示无限回收
            {
                st.Add(resObj);
                resObj.m_Already = true;
                ResourceLoader.Instance.DecreaseResouceRef(resObj);
            }
            else
            {
                m_ResouceObjDic.Remove(tempId);
                ResourceLoader.Instance.ReleaseReource(resObj,destoryCache);
                resObj.Reset();
                m_ObjItemClassPool.Recycle(resObj);
            }
        }
    }

    #region 异步任务状态管理

    /// <summary>
    /// 判断指定的异步任务是否正在加载中
    /// </summary>
    /// <param name="taskId">异步任务ID</param>
    /// <returns>true表示正在加载，false表示已完成或不存在</returns>
    public bool IsAsyncTaskLoading(long taskId)
    {
        return m_AsyncLoadingTasks.ContainsKey(taskId);
    }

    /// <summary>
    /// 获取当前正在进行的异步任务数量
    /// </summary>
    public int GetAsyncTaskCount()
    {
        return m_AsyncLoadingTasks.Count;
    }

    /// <summary>
    /// 获取所有正在进行的异步任务ID列表
    /// </summary>
    public List<long> GetAsyncTaskIds()
    {
        return new List<long>(m_AsyncLoadingTasks.Keys);
    }

    /// <summary>
    /// 取消指定的异步任务
    /// 注意：由于ResourceLoader的异步加载无法直接取消，这里只是从跟踪字典中移除
    /// 实际的资源加载可能仍在后台进行
    /// </summary>
    /// <param name="taskId">异步任务ID</param>
    /// <returns>true表示成功取消，false表示任务不存在或已完成</returns>
    public bool CancelAsyncTask(long taskId)
    {
        if (m_AsyncLoadingTasks.TryGetValue(taskId, out ObjItem item))
        {
            // 从跟踪字典中移除
            m_AsyncLoadingTasks.Remove(taskId);

            // 回收ObjItem
            item.Reset();
            m_ObjItemClassPool.Recycle(item);

            return true;
        }
        return false;
    }

    /// <summary>
    /// 获取异步任务的详细信息
    /// </summary>
    /// <param name="taskId">异步任务ID</param>
    /// <returns>任务信息字符串，如果任务不存在返回null</returns>
    public string GetAsyncTaskInfo(long taskId)
    {
        if (m_AsyncLoadingTasks.TryGetValue(taskId, out ObjItem item))
        {
            return $"TaskID: {taskId}, Path CRC: {item.Crc}, SetSceneParent: {item.m_SetSceneParent}";
        }
        return null;
    }

    /// <summary>
    /// 取消所有正在进行的异步任务
    /// </summary>
    public void CancelAllAsyncTasks()
    {
        foreach (var kvp in m_AsyncLoadingTasks)
        {
            ObjItem item = kvp.Value;
            item.Reset();
            m_ObjItemClassPool.Recycle(item);
        }
        m_AsyncLoadingTasks.Clear();
    }

    #endregion



}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

public class HotPatchManager : Singleton<HotPatchManager>
{
    public MonoBehaviour mon;
    private string xmlURL = "http://192.168.1.7/ServerInfo.xml";
    private string ServerXmlPath = Application.persistentDataPath + "/ServerInfo.xml";
    private string LocalXmlPath = Application.persistentDataPath + "/LocalInfo.xml";

    /// <summary>
    /// 热更文件下载路径
    /// </summary>
    private string DownLoadPath = Application.persistentDataPath + "/DownLoad";


    private ServerInfo serverInfo; //解析服务器的配置文件

    private ServerInfo m_LocalInfo; //解析本地配置文件

    //保存的是当前大版本下最新的热更包详细信息
    private Dictionary<string, Patch> m_HotFixDic = new Dictionary<string, Patch>();

    /// <summary>
    /// 当前本地的版本号
    /// </summary>
    public float CurVersion;

    //当前记录的包名
    public string CurPackageName;

    //对比服务器热更配置文件得到的当前大版本下所有的热更信息
    private VersionInfo m_GameVersion;

    //保存的事本地最新的热更信息
    private VersionInfo m_LocalVersion;

    /// <summary>
    /// 服务器最后一次的热更包
    /// </summary>
    public Patches CurrentPatches { get; set; }

//所有需要下载的资源列表
    private List<Patch> m_DownloadList = new List<Patch>();

    //所有需要下载的资源字典
    private Dictionary<string, Patch> m_DownloadDic = new Dictionary<string, Patch>();

//保存的事服务器配置文件中当前需要下载的资源MD5
    private Dictionary<string, string> m_DownloadMD5Dic = new Dictionary<string, string>();

    /// <summary>
    /// 当前需要下载的热更文件个数
    /// </summary>
    public int LoadFileCount { get; set; }

    /// <summary>
    /// 当前需要下载的热更文件总大小
    /// </summary>
    public float LoadSumSize { get; set; }

    /// <summary>
    /// 存储的事已经下载的AB文件
    /// </summary>
    public List<Patch> AllreadyDownList = new List<Patch>();

//是否开始下载
    public bool StartDownLoad { get; set; } = false;

    /// <summary>
    /// 最大尝试下载的次数
    /// </summary>
    public const int DOWNLOADCOUNT = 4;

    /// <summary>
    /// 尝试下载的此时
    /// </summary>
    public int TryDownCount { get; set; } = 0;
/// <summary>
/// 所有文件下载完成后回调
/// </summary>
    public Action LoadOver;

/// <summary>
/// AB包下载出错的列表
/// </summary>
    public Action<string> ItemError;
    /// <summary>
    /// 服务器配置文件下载失败
    /// </summary>
    public Action SerInfoError { get; set; }

    /// <summary>
    /// 记录当前正在下载的AB包
    /// </summary>
    public DownLoadAssetBundle m_CurDownLoad = null;
    
    
    
    public void Init(MonoBehaviour mon)
    {
        this.mon = mon;
    }

    public void CheckVersion(Action<bool> hotcallBack = null)
    {
        ReadVersionInfo();
        mon.StartCoroutine(ReadXML(() => DownLoadFinish(hotcallBack)));
    }

    #region 下载配置文件的逻辑

    /// <summary>
    /// 读取Resources文件夹下的VersionInfo文档，提取版本号和包名
    /// </summary>
    public void ReadVersionInfo()
    {
        TextAsset versionAsset = Resources.Load<TextAsset>("VersionInfo");
        if (versionAsset == null)
        {
            Debug.LogWarning("VersionInfo not found");
            return;
        }

        string[] all = versionAsset.text.Split('\n');
        if (all.Length >= 2)
        {
            CurVersion = float.Parse(all[0].Split(":")[1]);
            CurPackageName = all[1].Split(":")[1];
        }
    }

    IEnumerator ReadXML(Action callBack = null)
    {
        //下载服务器热更配置文件
        UnityWebRequest request = UnityWebRequest.Get(xmlURL);
        //设置超时时间为30秒
        request.timeout = 30;
//等待下载完成
        yield return request.SendWebRequest();
        //如果下载超时则输出报错信息
        if (request.result == UnityWebRequest.Result.ConnectionError)
        {
            Debug.LogError("Download XML failed: " + request.error);
        }
        else
        {
            //下载成功将文件内容写入到P目录
            CreatFile(ServerXmlPath, request.downloadHandler.data);
            if (File.Exists(ServerXmlPath))
            {
                //解析下载下来的热更配置文件
                serverInfo = BinarySerializeOpt.XmlDeserialize<ServerInfo>(ServerXmlPath);
            }
        }

        //打开P目录
        System.Diagnostics.Process.Start(Application.persistentDataPath);
        callBack?.Invoke();
    }

    /// <summary>
    /// 筛选出来需要更新的AB包
    /// </summary>
    /// <param name="callback"></param>
    private void DownLoadFinish(Action<bool> callback)
    {
        if (serverInfo == null)
        {
            //意味着你的热更出错了需要用一个委托告诉UI出错了，UI显示给客户出错了 
            SerInfoError?.Invoke();
            return;
        }

        //筛选出来本地的版本与服务器的版本一致的内容
        foreach (VersionInfo version in serverInfo.GameVersions)
        {
            if (version.Version.Equals(CurVersion.ToString()))
            {
                //保存筛选出来的大版本号所有的热更包信息
                m_GameVersion = version;
                break;
            }
        }

        //todo 如果m_GameVersion,Version < 配置表中最大的版本号 则弹出UI提示框让玩家下载新的APP

        //将当前所有的热更信息找出来最新的热更包，添加到字典进行保存为后续筛选准备
        GetHotAB();
        if (CheckLocalAndServerPatch())
        {
            //将服务器配置表改名为本地热更信息表
            if (File.Exists(ServerXmlPath))
            {
                if (File.Exists(LocalXmlPath))
                {
                    File.Delete(LocalXmlPath);
                }

                File.Move(ServerXmlPath, LocalXmlPath);
            }
        }

        //收集需要下载的资源，当然也包含玩家没有下载完成的
        ComputerDownload();
        //计算当前需要下载的文件个数
        LoadFileCount = m_DownloadList.Count;
        //当前需要下载的总量
        LoadSumSize = m_DownloadList.Sum(p => p.Size);
        callback?.Invoke(LoadFileCount > 0); //判断客户端是否需要热更的回调
    }

    /// <summary>
    /// 收集计算需要下载的资源
    /// </summary>
    private void ComputerDownload()
    {
        m_DownloadDic.Clear();
        m_DownloadList.Clear();
        m_DownloadMD5Dic.Clear();
        //1:当前大版本下服务器记录的所有热更包
        if (m_GameVersion != null && m_GameVersion.patches != null && m_GameVersion.patches.Length > 0)
        {
            //拿到服务器最后一次的热更包
            CurrentPatches = m_GameVersion.patches[^1];
            //服务器的热更包内必须要有热更文件
            if (CurrentPatches.Files != null && CurrentPatches.Files.Count > 0)
            {
                foreach (Patch patch in CurrentPatches.Files)
                {
                    AddDownLoadList(patch);
                }
            }
        }
    }

    private void AddDownLoadList(Patch patch)
    {
        string filePath = DownLoadPath + "/" + patch.ABName;
        if (File.Exists(filePath))
        {
            string md5 = Crc32.GetMD5HashFromFile(filePath); //计算本地文件的MD5
            if (patch.Md5 != md5) //判断本地文件的MD5与服务器的MD5是否一致
            {
                //添加到下载列表
                m_DownloadList.Add(patch);
                m_DownloadDic.Add(patch.ABName, patch);
                m_DownloadMD5Dic.Add(patch.ABName, patch.Md5);
            }
        }
        else
        {
            //添加到下载列表
            m_DownloadList.Add(patch);
            m_DownloadDic.Add(patch.ABName, patch);
            m_DownloadMD5Dic.Add(patch.ABName, patch.Md5);//存储的是热更配置文件中ab包的名字以及对应的MD5
        }
    }

    /// <summary>
    /// 检测服务器和本地的差异筛选出来
    /// </summary>
    /// <returns></returns>
    private bool CheckLocalAndServerPatch()
    {
        //先判断本地有没有热更记录
        if (!File.Exists(LocalXmlPath))
        {
            //如果没有 则返回true
            return true;
        }


        //1、先要解析上一次热更的表，
        m_LocalInfo = BinarySerializeOpt.XmlDeserialize<ServerInfo>(LocalXmlPath);
        //2.拿到本地最后一次的热更信息
        if (m_LocalInfo != null)
        {
            //3遍历本地最后一次的热更记录，获取到本地的热更版本
            foreach (VersionInfo version in m_LocalInfo.GameVersions)
            {
                if (version.Version.Equals(CurVersion.ToString()))
                {
                    //保存本地热更新的最新的热更包信息
                    m_LocalVersion = version;
                    break;
                }
            }
        }

        //m_LocalVersion != null：本地最后一次热更信息  && m_GameVersion.patches:筛选出来的服务器当前版本对应的所有热更包
        //m_LocalVersion.patches != null ：本地当前版本下所有的热更包
        //m_LocalVersion.patches.Length > 0：本地当前版本下要有热更包
        //m_GameVersion.patches[^1].Version ： 服务器当前版本下最新的热更包的版本  
        //m_LocalVersion.patches[^1].Version ：本地当前版本下最新的热更包的版本
        if (m_LocalVersion != null && m_GameVersion.patches != null && m_LocalVersion.patches != null &&
            m_LocalVersion.patches.Length > 0 &&
            m_GameVersion.patches[^1].Version != m_LocalVersion.patches[^1].Version)
        {
            return true;
        }

        return false;
    }


    /// <summary>
    /// 获取服务器最新的热更包信息添加到字典中
    /// </summary>
    private void GetHotAB()
    {
        m_HotFixDic.Clear();
        // if (m_GameVersion != null && m_GameVersion.patches != null && m_GameVersion.patches.Length > 0)
        if (m_GameVersion is { patches: { Length: > 0 } })
        {
            //获取到最新的版本对应的热更包
            //Patches lastPatches=m_GameVersion.patches[m_GameVersion.patches.Length - 1];
            Patches lastPatches = m_GameVersion.patches[^1];

            //if (lastPatches != null && lastPatches.Files.Count > 0)
            if (lastPatches is { Files: { Count: > 0 } })
            {
                foreach (Patch patch in lastPatches.Files)
                {
                    m_HotFixDic.Add(patch.ABName, patch);
                }
            }
        }
    }

    #endregion

    /// <summary>
    /// 判断AB包是否是热更包
    /// </summary>
    /// <param name="name">AB的名字</param>
    /// <returns></returns>
    public string CommputeABPath(string name)
    {
        m_HotFixDic.TryGetValue(name, out Patch patch);
        if (patch != null)
            return DownLoadPath + "/" + name;
        return null;
    }

    #region 正式下载热更AB的部分

    public IEnumerator StartDownAB(Action callBack, List<Patch> allPath = null)
    {
        AllreadyDownList.Clear();
        StartDownLoad = true;
        if (allPath == null)
        {
            allPath = m_DownloadList;
        }

        //如果下载的路径不存在，则创建该文件夹
        if (!Directory.Exists(DownLoadPath))
        {
            Directory.CreateDirectory(DownLoadPath);
        }

        //下载任务列表
        List<DownLoadAssetBundle> downLoadList = new List<DownLoadAssetBundle>();
        foreach (Patch patch in allPath)
        {
            downLoadList.Add(new DownLoadAssetBundle(patch.Url,DownLoadPath));
        }

        foreach (DownLoadAssetBundle downLoad in downLoadList)
        {
            m_CurDownLoad=downLoad;
            yield return mon.StartCoroutine(downLoad.Download()); //等待AB下载完成

            Patch patch = FindPatchByName(downLoad.FileName);
            if(patch!=null)
                AllreadyDownList.Add(patch);//将下载成功的文件添加到已下载列表中
            downLoad.Destory();
        }

        yield return null;
        //MD5校验，如果校验没有通过，则将没通过的AB添加到出错列表中，重置下载次数，达到一定次数后，则提示用户XX文件下载失败请检查网络
        VerifyMD5(downLoadList,callBack);
    }

    /// <summary>
    /// 下载文件MD5完整性校验
    /// </summary>
    void VerifyMD5(List<DownLoadAssetBundle>downLoadAsset,Action callback)
    {
        //声明一个出错列表
        List<Patch> downloadError = new List<Patch>();
        foreach (DownLoadAssetBundle downLoad in downLoadAsset)
        {
            if(m_DownloadMD5Dic.TryGetValue(downLoad.FileName, out string md5))
            {
                //计算实际下载的文件MD5
                string loacalMd5 = Crc32.GetMD5HashFromFile(downLoad.FullPath);
                if (!string.Equals(loacalMd5, md5))//如果本地文件计算出来的MD5与服务器记录的MD5不一致表示当前文件损坏
                {
                    Debug.LogError($"此文件{downLoad.FileName} MD5校验失败，即将重新下载 ");
                    Patch patch = FindPatchByName(downLoad.FileName);
                    if(patch != null)
                        downloadError.Add(patch);
                }
            }
        }
        //如果所有的文件都下载成功了
        if (downloadError.Count <= 0)
        {
            downloadError.Clear();
            callback?.Invoke();
            StartDownLoad = false;//表示进度条要关闭
            LoadOver?.Invoke();
        }
        else
        {
            //表示有文件未下载成功，则进入重复下载的环节
            if (TryDownCount > downloadError.Count)
            {
                string allName = "";
                StartDownLoad = false;
                foreach (Patch patch in downloadError)
                {
                    allName += patch.ABName + ":";
                }

                Debug.LogError($"资源重复下载4次MD5校验都失败，请检查资源{allName}");
                ItemError?.Invoke(allName);
            }
            else
            {
                //损坏的文件，准备进入重复下载环节
                TryDownCount++;
                m_DownloadMD5Dic.Clear();
                foreach (Patch patch in downloadError)
                {
                    m_DownloadMD5Dic.Add(patch.ABName, patch.Md5);
                }

                mon.StartCoroutine(StartDownAB(callback, downloadError));
            }
        }
    }

    /// <summary>
    /// 获取下载的进队
    /// </summary>
    /// <returns></returns>
    public float GetProgress()
    {
        return GetLoadSize() / LoadSumSize;
    }

    /// <summary>
    /// 获取已经下载文件的总大小
    /// </summary>
    /// <returns></returns>
    public float GetLoadSize()
    {
        float allreadySize=AllreadyDownList.Sum(x=>x.Size);//已经下载的大小    3  1：0.5M  2：总大小5M，已经下载了3M 
        float curalreadSize = 0;//当前大小
        if (m_CurDownLoad != null)//当前正在下载的AB
        {
            Patch patch = FindPatchByName(m_CurDownLoad.FileName);//获取当前正在下载AB包的数据
            if(patch!=null&&!AllreadyDownList.Contains(patch))//表示当前AB还没有完整的下载完成
            {
                curalreadSize = m_CurDownLoad.GetProcess() * patch.Size;//当前包已下载的大小  5  0.6 =3
            }
        }

        return allreadySize + curalreadSize;
    }
    
    
    
    /// <summary>
    /// 根据AB包的名字，查找对应的数据类
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    private Patch FindPatchByName(string name)
    {
         m_DownloadDic.TryGetValue(name, out Patch patch);
         return patch;
    }
    
    
    
    #endregion


    public static void CreatFile(string filePath, byte[] bytes)
    {
        if (File.Exists(filePath))
            File.Delete(filePath);

        FileInfo file = new FileInfo(filePath);
        using (Stream st = file.Create())
        {
            st.Write(bytes, 0, bytes.Length);
        }
    }
}
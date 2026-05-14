using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization.Formatters.Binary;
using System.Xml.Serialization;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;


public class BundleEditor
{
    //Assets +/../ AssetBundle/   EditorUserBuildSettings.activeBuildTarget.ToString():获取当前活动平台
    private static string m_BunleTargetPath =
        Application.dataPath + "/../AssetBundle/" + EditorUserBuildSettings.activeBuildTarget.ToString();
        
    private static string ABBYTEPATH = RealConfig.GetRealFram().m_ABBytePath;
    //private static string ABBYTEPATH = "Assets/GameData/Data/ABData/AssetBundleConfig.bytes";

    #region 密匙

    private static string AesKey = RealConfig.GetRealFram().AesKey;
    // private static string AesKey ="1906VR";

    #endregion

    /// <summary>
    /// 所有文件夹AB包字典
    /// key是ab包名，value是路径
    /// </summary>
    private static Dictionary<string, string> m_AllFileDir = new Dictionary<string, string>();

    
    /// <summary>
    /// 过滤的list，如果文件夹下已经包含了就不需要打AB,
    /// </summary>
    private static List<string> m_AllFileAB = new List<string>();

    /// <summary>
    /// 单个prefab的ab包
    /// key:AB包名，Value:该AB所有的依赖项            
    /// </summary>
    private static Dictionary<string, List<string>> m_AllPrefabDir = new Dictionary<string, List<string>>();

    //储存所有有效路径,不需要动态加载的
    private static List<string> m_ConfigFile = new List<string>();

    #region 热更部分变量

    /// <summary>
    /// 保存解析配置文件的内容，key:AB的名字，Value:配置文件的内容
    /// </summary>
    private static Dictionary<string, ABMD5Base> m_PackedMd5 = new Dictionary<string, ABMD5Base>();

    /// <summary>
    /// 热更包所在路径
    /// </summary>
    private static string hotABPath=Application.dataPath + "/../HotAB/"+EditorUserBuildSettings.activeBuildTarget.ToString();
    
    public static string DownloadURL=$"http://127.0.0.1/AssetBundle/";
    
    
    #endregion

    #region 其他辅助编辑器工具

[MenuItem("Tools/生成版本信息文档")]
public static void GenerateVersionInfo()
{
    // 获取项目信息
    string version = PlayerSettings.bundleVersion;
    //获取包名
    string packageName = PlayerSettings.applicationIdentifier;

    // 确保Resources目录存在
    string resourcesPath = Application.dataPath + "/Resources";
    if (!Directory.Exists(resourcesPath))
    {
        Directory.CreateDirectory(resourcesPath);
        Debug.Log("创建Resources目录: " + resourcesPath);
    }

    // 生成文本内容
    string text = $"Version:{version}\nCurrentPackageName:{packageName}";

    // 写入文件到Resources目录
    string filePath = resourcesPath + "/VersionInfo.txt";
    try
    {
        File.WriteAllText(filePath, text);
        Debug.Log("版本信息文档已生成: " + filePath);
    }
    catch (System.Exception e)
    {
        Debug.LogError("生成版本信息文档失败: " + e.Message);
    }

    // 刷新AssetDatabase
    AssetDatabase.Refresh();
}

[MenuItem("Tools/移动Dell到S目录")]
public static void MoveDellToS()
{
    string old = "E:/Unity/22.3.55/资源管理UI框架/HotProject/HotFix/bin/Debug/HotFix.dll";//E:/Unity/22.3.55/资源管理UI框架/HotProject/HotFix/bin/Debug/HotFix.dll
    string newFileName=Application.dataPath+"/GameData/Data/HotFix/HotFix.dll.bytes";//GameData/Data/HotFix
    if (File.Exists(old))
    { 
        if (File.Exists(newFileName))
        {
            File.Delete(newFileName); 
        }
        File.Move(old,newFileName);
    }
    AssetDatabase.Refresh();//刷新编辑器
}


    public static string GetLocalIP()
    {
        string name = Dns.GetHostName();
        IPAddress[] ipadrlist = Dns.GetHostAddresses(name);
        string ip = "";
        foreach (IPAddress ipa in ipadrlist)
        {
            if (ipa.AddressFamily == AddressFamily.InterNetwork)
            {
                ip = ipa.ToString();
                break;
            }
        }

        if (string.IsNullOrEmpty(ip))
            Debug.LogError("找不到本机IP");

        return ip;
    }


    [MenuItem("Tools/转换到S目录")]
    public static void ChangeABConfigToSPath()
    {
        DirectoryInfo directoryInfo = new DirectoryInfo(Application.streamingAssetsPath);
        FileInfo[] files = directoryInfo.GetFiles("*", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            File.Delete(files[i].FullName);
        }

        DirectoryInfo abDirectoryInfo = new DirectoryInfo(m_BunleTargetPath);
        FileInfo[] abFiles = abDirectoryInfo.GetFiles("*", SearchOption.AllDirectories);
        for (int i = 0; i < abFiles.Length; i++)
        {
            Debug.Log("文件拷贝");
            File.Copy(abFiles[i].FullName, Application.streamingAssetsPath + "/" + abFiles[i].Name);
        }

        AssetDatabase.Refresh();
        Debug.Log("已经移动到S目录");
    }

    [MenuItem("Tools/测试/测试加密")]
    public static void TestEnc()
    {
        AES.AESFileEncrypt(Application.dataPath + "/GameData/Test.txt", "2502VR");
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/测试/测试解密")]
    public static void TestDec()
    {
        //int length=  AES.AESFileByteDecrypt(Application.dataPath + "/TirGames/ReadMeSchoolScene.txt", "1806VR").Length;

        //Assets
        AES.AESFileDecrypt(Application.dataPath + "/GameData/Test.txt", "2502VR");
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/加解密/加密AB包")]
    public static void EncryptAB()
    {
        AesEncryptOrDecrpty(true);
        Debug.Log("加密完成");
    }

    [MenuItem("Tools/加解密/解密AB包")]
    public static void DecrptyAB()
    {
        AesEncryptOrDecrpty(false);
        Debug.Log("解密完成");
    }


    private static void AesEncryptOrDecrpty(bool isEn)
    {
        DirectoryInfo dirInfo = new DirectoryInfo(m_BunleTargetPath);
        FileInfo[] files = dirInfo.GetFiles("*", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            if (!files[i].Name.EndsWith("meta") && !files[i].Name.EndsWith(".manifest"))
            {
                if (isEn)
                {
                    AES.AESFileEncrypt(files[i].FullName, AesKey);
                }
                else
                {
                    AES.AESFileByteDecrypt(files[i].FullName, AesKey);
                }
                //AES.AESFileDecrypt(files[i].FullName, AesKey);
            }
        }
    }

    #endregion

    [MenuItem("Tools/打包")]
    public static void NormalBuild()
    {
        Build();
    }
  
    /// <summary>
    /// 打AB包
    /// </summary>
    /// <param name="hotfix">当前打是否是热更包</param>
    /// <param name="abmd5Path">MD5文件的路径</param>
    /// <param name="hotCount">当前热更的次数</param>
    public static void Build(bool hotfix = false, string abmd5Path = "", string hotCount = "1")
    {
        //DataEditor.AllXmlToBinary();
        m_ConfigFile.Clear();
        m_AllFileAB.Clear();
        m_AllFileDir.Clear();
        m_AllPrefabDir.Clear();
        ABConfig abConfig = AssetDatabase.LoadAssetAtPath<ABConfig>(RealConfig.GetRealFram().ABCONFIGPATH);
        //ABConfig abConfig = AssetDatabase.LoadAssetAtPath<ABConfig>("Assets/RealFram/Editor/Resource/ABConfig.asset");
        Debug.LogError(4444444444);
        //循环遍历所有需要打包的文件夹
        foreach (ABConfig.FileDirABName fileDir in abConfig.m_AllFileDirAB)
        {
            if (m_AllFileDir.ContainsKey(fileDir.ABName))
            {
                Debug.LogError("AB包配置名字重复，请检查！");
            }
            else
            {
                m_AllFileDir.Add(fileDir.ABName, fileDir.Path); //仅仅针对文件夹管理数据
                m_AllFileAB.Add(fileDir.Path); //存储所有AB的路径
                m_ConfigFile.Add(fileDir.Path); //后续需要根据该集合判断我需要打包的资源是否是有效路径 //ui/ 
            }
        }

        //获取指定路径下的所有预制体、API返回的是资源路径的GUID 
        string[] allStr = AssetDatabase.FindAssets("t:Prefab", abConfig.m_AllPrefabPath.ToArray());
        //string[] allStr = AssetDatabase.FindAssets("t:Prefab", "你预支所在的文件夹");
        //遍历的是所有的预制体
        for (int i = 0; i < allStr.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(allStr[i]); //根据预制体GUID获取路径

            EditorUtility.DisplayProgressBar("查找Prefab", "Prefab:" + path, i * 1.0f / allStr.Length); //进度条显示
            m_ConfigFile.Add(path);
            if (!ContainAllFileAB(path)) //剔除冗余
            {
                GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(path); //加载预制体，为了使预制体作为字典的key而使用

                string[] allDepend = AssetDatabase.GetDependencies(path); //获取预制体所有的依赖关系
                //作用：将OBJ这个预制体所有的依赖项受击到一个集合当中
                List<string> allDependPath = new List<string>();
                m_AllFileAB.Add(path);
                allDependPath.Add(path); //临时存储当前预制体的所有依赖关系          
                for (int j = 0; j < allDepend.Length; j++)
                {
                    //不包含在集合当中并且依赖项不是脚本、并且依赖项不是预制体
                    if (!ContainAllFileAB(allDepend[j]) && !allDepend[j].EndsWith(".cs") &&
                        !allDepend[j].EndsWith(".prefab"))
                    {
                        m_AllFileAB.Add(allDepend[j]);
                        allDependPath.Add(allDepend[j]);
                    }
                }

                if (m_AllPrefabDir.ContainsKey(obj.name))
                {
                    Debug.LogError("存在相同名字的Prefab！名字：" + obj.name);
                }
                else
                {
                    m_AllPrefabDir.Add(obj.name, allDependPath);
                }
            }
        }

        foreach (string name in m_AllFileDir.Keys)
        {
            SetABName(name, m_AllFileDir[name]);
        }

        foreach (string name in m_AllPrefabDir.Keys)
        {
            SetABName(name, m_AllPrefabDir[name]);
        }

        BunildAssetBundle();//打包并且生成自己的依赖关系表

        ////获取所有AB包名，并且删除设置的AB包名
        string[] oldABNames = AssetDatabase.GetAllAssetBundleNames();
        for (int i = 0; i < oldABNames.Length; i++)
        {
            AssetDatabase.RemoveAssetBundleName(oldABNames[i], true);
            EditorUtility.DisplayProgressBar("清除AB包名", "名字：" + oldABNames[i], i * 1.0f / oldABNames.Length);
        }

        //第1 打所有的AB 
        // //热更
         if (hotfix)
             ReadMd5Com(abmd5Path, hotCount);
         else
            WriteABMD5(); //写入所有AB包的MD5值，放入到Resources目录一份以及拷贝一份到工程外部

        AssetDatabase.SaveAssets(); //编辑器保存
        AssetDatabase.Refresh(); //编辑器刷新
        EditorUtility.ClearProgressBar();
    }

    /// <summary>
    /// 写入所有AB包的MD5值，放入到Resources目录一份以及拷贝一份到工程外部
    /// </summary>
    static void WriteABMD5()
    {
        // 获取AB包目录
        DirectoryInfo directory = new DirectoryInfo(m_BunleTargetPath);
        if (!directory.Exists)
        {
            Debug.LogError("AB包目录不存在: " + m_BunleTargetPath);
            return;
        }

        // 获取所有AB包文件（排除.manifest文件）
        FileInfo[] files = directory.GetFiles("*", SearchOption.AllDirectories)
            .Where(f => !f.Name.EndsWith(".manifest") && !f.Name.EndsWith(".meta"))
            .ToArray();

        if (files.Length == 0)
        {
            Debug.LogWarning("没有找到AB包文件");
            return;
        }

        // 创建MD5数据结构
        ABMD5 md5 = new ABMD5();
        md5.ABMD5List = new List<ABMD5Base>();

        // 遍历所有AB包文件，计算MD5
        foreach (FileInfo file in files)
        {
            EditorUtility.DisplayProgressBar("计算AB包MD5", file.Name, Array.IndexOf(files, file) * 1.0f / files.Length);

            ABMD5Base md5Base = new ABMD5Base()
            {
                Name = file.Name,
                MD5 = Crc32.GetMD5HashFromFile(file.FullName),
                Size = file.Length / 1024.0f // KB
            };

            md5.ABMD5List.Add(md5Base);
        }

        // 确保Resources目录存在
        string resourcesPath = Application.dataPath + "/Resources";
        if (!Directory.Exists(resourcesPath))
        {
            Directory.CreateDirectory(resourcesPath);
        }

        // 写入到Resources目录
        string resourcesMd5Path = resourcesPath + "/ABMD5.bytes";
        if (BinarySerializeOpt.BinarySerilize(resourcesMd5Path, md5))
        {
            Debug.Log("ABMD5文件已写入Resources目录: " + resourcesMd5Path);
        }
        else
        {
            Debug.LogError("写入ABMD5文件到Resources目录失败");
        }

        // 拷贝到工程外  d:/xxx/xxxx/xxxx
        string externalMd5Path =   Application.dataPath + "/../ABMD5/ABMD5_" + PlayerSettings.bundleVersion + ".bytes";
        try
        {
            // 确保目标目录存在
            string externalDir = Path.GetDirectoryName(externalMd5Path);
            if (!Directory.Exists(externalDir))
            {
                Directory.CreateDirectory(externalDir);
                Debug.Log("创建外部目录: " + externalDir);
            }

            File.Copy(resourcesMd5Path, externalMd5Path, true);
            Debug.Log("ABMD5文件已拷贝到工程外部: " + externalMd5Path);
        }
        catch (Exception e)
        {
            Debug.LogError("拷贝ABMD5文件到工程外部失败: " + e.Message);
        }

        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();
    }
/// <summary>
    /// 读取上一次打包的MD5文件（用于热更新对比）
    /// </summary>
    /// <param name="abmd5Path">MD5文件路径</param>
    /// <param name="hotCount">热更次数</param>
    public static void ReadMd5Com(string abmd5Path, string hotCount)
    {
        m_PackedMd5.Clear();
      
        using (FileStream fs = new FileStream(abmd5Path, FileMode.Open, FileAccess.Read)) //打开MD5文件
        {
            BinaryFormatter bf = new BinaryFormatter();
            ABMD5 abmd5=   bf.Deserialize(fs) as ABMD5;//解析配置文件
            foreach (ABMD5Base abmd5Base in abmd5.ABMD5List)
            {
                m_PackedMd5.Add(abmd5Base.Name,abmd5Base);
            }
        }

        CopyABAndGeneratConfig(SaveChangeName(),hotCount);
    }

/// <summary>
/// 1、拷贝AB到指定的路径下
/// </summary>
    private static void CopyABAndGeneratConfig(List<string>changeList,string hotCount)
    {
        //判断热更包文件夹是否存在，如果不存在则创建该文件夹
        if (!Directory.Exists(hotABPath))
        {
            //创建该路径
            Directory.CreateDirectory(hotABPath);
        }
        DeleteAllFile(hotABPath);//删除临时热更文件夹下所有文件
        foreach (string abName in changeList)
        {
            if(!abName.EndsWith(".manifest"))
            {
                //拷贝筛选出来的热更AB到临时热更文件夹下
               File.Copy(m_BunleTargetPath+"/"+abName,hotABPath+"/"+abName);
            }
        }
        //生成热更配置文件
        //获取热更文件夹下所有的AB文件
        DirectoryInfo directory = new DirectoryInfo(hotABPath);
        //获取该文件夹下所有的文件
        FileInfo[] files=directory.GetFiles("*",searchOption:SearchOption.AllDirectories);
        
        Patches patches = new Patches();
        patches.Version = int.Parse(hotCount);
        patches.Files = new List<Patch>();
        for (int i = 0; i < files.Length; i++)
        {
            Patch patch = new Patch()
            {
                Md5 = Crc32.GetMD5HashFromFile(files[i].FullName),
                ABName = files[i].Name,
                Size = files[i].Length / 1024.0f, //KB
                Platform = EditorUserBuildSettings.activeBuildTarget.ToString(),
                Url = string.Format("{0}{1}/{2}/{3}", DownloadURL, PlayerSettings.bundleVersion, hotCount,
                    files[i].Name)
                //http://127.0.0.1/AssetBundle/0.1/4/xxx
            };
            patches.Files.Add(patch);
        }
        //生成服务器配置文件
        //参数1：生成文件的地址， 参数2 需要将哪个类序列化成配置文件
        BinarySerializeOpt.Xmlserialize(hotABPath+"/Patch.xml", patches);


    }

   

/// <summary>
/// 获取修改的AB 名字
/// </summary>
/// <returns></returns>
    public static List<string> SaveChangeName()
    {
        List<string> changeList = new List<string>();
        DirectoryInfo directory = new DirectoryInfo(m_BunleTargetPath);//创建文件夹信息类，（AB包所在的路径）
        FileInfo[] files = directory.GetFiles("*", SearchOption.AllDirectories);//获取文件夹下的所有文件
        for (int i = 0; i < files.Length; i++)//遍历所有打出来的AB
        {
            if (!files[i].Name.EndsWith(".meta") && !files[i].Name.EndsWith(".manifest"))
            {
                string name=files[i].Name;//获取到当前AB的名字
                string md5= Crc32.GetMD5HashFromFile(files[i].FullName);//计算最新AB包的MD5
                if (!m_PackedMd5.ContainsKey(name))//如果字典中不存在该AB，则表示这个AB是新出现的
                {
                    changeList.Add(name);
                }
                else
                {
                    if (m_PackedMd5.TryGetValue(name, out ABMD5Base abmd5Base))
                    {
                        if (!string.Equals(md5, abmd5Base.MD5))
                        {
                            changeList.Add(name);
                        } 
                    }
                }
            }
        }

        return changeList;
    }



    /// <summary>
    /// 设置AB包名称
    /// </summary>
    /// <param name="name">AB包名称</param>
    /// <param name="path">该包所在的路径</param>
    static void SetABName(string name, string path)
    {
        //根据路径获取需要设置OBJ的属性
        AssetImporter assetImporter = AssetImporter.GetAtPath(path);
        Debug.LogError(name);
        if (assetImporter == null)
        {
            Debug.LogError("不存在此路径文件：" + path);
        }
        else
        {
            assetImporter.assetBundleName = name;
        }
    }

    static void SetABName(string name, List<string> paths)
    {
        for (int i = 0; i < paths.Count; i++)
        {
            SetABName(name, paths[i]);
        }
    }

    /// <summary>
    /// 打包以及生成配置文件
    /// </summary>
    static void BunildAssetBundle()
    {
        string[] allBundles = AssetDatabase.GetAllAssetBundleNames(); //获取已经设置好AB名字的集合
        //key为全路径，value为包名 作用：用于写入AB配置文件时候，读取字典中的数据
        Dictionary<string, string> resPathDic = new Dictionary<string, string>();
        for (int i = 0; i < allBundles.Length; i++)
        {
            //根据AB包名获取路径  从unity系统里面获取我们设定资源AB名对应的路径
            string[] allBundlePath = AssetDatabase.GetAssetPathsFromAssetBundle(allBundles[i]);
            for (int j = 0; j < allBundlePath.Length; j++)
            {
                if (allBundlePath[j].EndsWith(".cs"))
                    continue;

                resPathDic.Add(allBundlePath[j], allBundles[i]); //所有AB名称以及路径
            }
        }

        if (!Directory.Exists(m_BunleTargetPath))
        {
            Directory.CreateDirectory(m_BunleTargetPath);
        }

        DeleteAB();
        //生成自己的配置表
        WriteData(resPathDic);
        //打包
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(m_BunleTargetPath,
            BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.DisableLoadAssetByFileName, EditorUserBuildSettings.activeBuildTarget);
        //BuildAssetBundleOptions.DisableWriteTypeTree|
        if (manifest == null)
            Debug.LogError("AssetBundle 打包失败！");
        else
            Debug.Log("AssetBundle 打包完毕");

        //新增
        //DeleteMainfest();
        //加密AB包
       EncryptAB();
    }

    /// <summary>
    /// 删除Manifest
    /// </summary>
    static void DeleteMainfest()
    {
        DirectoryInfo directoryInfo = new DirectoryInfo(m_BunleTargetPath);
        FileInfo[] files = directoryInfo.GetFiles("*.manifest", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            // if (files[i].Name.EndsWith(".manifest"))
            //{
            File.Delete(files[i].FullName);
            //}
        }
    }

    /// <summary>
    /// 生成自己的AB包配置文件
    /// </summary>
    /// <param name="resPathDic">KEY :AB包全路径  Value:AB包名</param>
    static void WriteData(Dictionary<string, string> resPathDic)
    {
        AssetBundleConfig config = new AssetBundleConfig();
        config.ABList = new List<ABBase>();
        foreach (string path in resPathDic.Keys)
        {
            if (!ValidPath(path))
                continue;

            ABBase abBase = new ABBase();
            abBase.Path = path;
            abBase.Crc = Crc32.GetCrc32(path); //根据路径计算CRC

            abBase.ABName = resPathDic[path];
            // Debug.LogError(Path.GetFileName(path));
            //abBase.AssetName = path.Remove(0, path.LastIndexOf("/") + 1);
            abBase.AssetName = Path.GetFileName(path); //获取的名称包含后缀名
            abBase.ABDependce = new List<string>();
            string[] resDependce = AssetDatabase.GetDependencies(path);
            for (int i = 0; i < resDependce.Length; i++)
            {
                string tempPath = resDependce[i];
                if (tempPath.Equals(path) || path.EndsWith(".cs")) //如果依赖项是本身或者脚本文件
                    continue;

                if (resPathDic.TryGetValue(tempPath, out string abName))
                {
                    if (abName.Equals(resPathDic[path])) //依赖项剔除自身
                        continue;

                    if (!abBase.ABDependce.Contains(abName))
                    {
                        abBase.ABDependce.Add(abName);
                    }
                }
            }

            config.ABList.Add(abBase);
        }

        //写入xml
        string xmlPath = Application.dataPath + "/AssetbundleConfig.xml";
        if (File.Exists(xmlPath)) File.Delete(xmlPath);
        using (FileStream fileStream =
               new FileStream(xmlPath, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            using (StreamWriter sw = new StreamWriter(fileStream, System.Text.Encoding.UTF8))
            {
                XmlSerializer xs = new XmlSerializer(config.GetType());
                xs.Serialize(sw, config);
            }
        }
        //FileStream fileStream = new FileStream(xmlPath, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
        //StreamWriter sw = new StreamWriter(fileStream, System.Text.Encoding.UTF8);
        //XmlSerializer xs = new XmlSerializer(config.GetType());
        //xs.Serialize(sw, config);
        //sw.Close();
        //fileStream.Close();

        //写入二进制
        foreach (ABBase abBase in config.ABList)
        {
            abBase.Path = "";
        }

        using (FileStream fs = new FileStream(ABBYTEPATH, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            fs.Seek(0, SeekOrigin.Begin);
            fs.SetLength(0);
            BinaryFormatter bf = new BinaryFormatter();
            bf.Serialize(fs, config);
        }

        #region

        //FileStream fs = new FileStream(ABBYTEPATH, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
        //fs.Seek(0, SeekOrigin.Begin);
        //fs.SetLength(0);
        //BinaryFormatter bf = new BinaryFormatter();
        //bf.Serialize(fs, config);
        //fs.Close();

        #endregion

        AssetDatabase.Refresh();
        SetABName("assetbundleconfig", ABBYTEPATH);
    }

    /// <summary>
    /// 删除无用AB包
    /// 每次在打包的时候删除上次的包
    /// </summary>
    static void DeleteAB()
    {
       // string[] allBundlesName = AssetDatabase.GetAllAssetBundleNames();
        DirectoryInfo direction = new DirectoryInfo(m_BunleTargetPath); //获取外部AB包文件夹下所有文件
        FileInfo[] files = direction.GetFiles("*", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            //attack   attack001
            // if (ConatinABName(files[i].Name, allBundlesName) || files[i].Name.EndsWith(".meta") ||
            //     files[i].Name.EndsWith(".manifest") || files[i].Name.EndsWith("assetbundleconfig"))
            // {
            //     continue;
            // }
            // else
            {
                Debug.Log("此AB包已经被删或者改名了：" + files[i].Name);
                if (File.Exists(files[i].FullName))
                {
                    File.Delete(files[i].FullName);
                }

                // if (File.Exists(files[i].FullName + ".manifest"))
                // {
                //     File.Delete(files[i].FullName + ".manifest");
                // }
            }
        }
    }

    /// <summary>
    /// 遍历文件夹里的文件名与设置的所有AB包进行检查判断
    /// </summary>
    /// <param name="name">文件名</param>
    /// <param name="strs">ab名</param>
    /// <returns></returns>
    static bool ConatinABName(string name, string[] strs) //attack   attack001
    {
        for (int i = 0; i < strs.Length; i++)
        {
            if (name.Equals(strs[i]))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 是否包含在已经有的AB包里，做来做AB包冗余剔除
    /// </summary>
    /// <param name="path">预制体路径</param>
    /// <returns></returns>
    static bool ContainAllFileAB(string path)
    {
        for (int i = 0; i < m_AllFileAB.Count; i++)
        {
            //1.path == m_AllFileAB[i]  ：判断传递进来的文件路径，是否是自身
            //2.(path.Contains(m_AllFileAB[i]) && (path.Replace(m_AllFileAB[i],"")[0] == '/') 传递进来的文件路径是否包含在所有AB包中 并且 传递进来的路径值置空后判断第一个字符是否是/结尾
            //  Assets/GameData/Test/.abc.png    //Assets/GameData/Test/Test2/abc.png  =/Test2/abc.png  
            if (string.Equals(path, m_AllFileAB[i]) || (path.Contains(m_AllFileAB[i])
                                                        && (path.Replace(m_AllFileAB[i], "")[0] == '/')))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 是否有效路径
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    static bool ValidPath(string path)
    {
        //path:Assets/GameData/Prefabs/UI/Panel/CityPanel.prefab
        //集合中的其中第一个数据：Assets/GameData/Prefab
        for (int i = 0; i < m_ConfigFile.Count; i++) //该集合存储的是文件夹路径以及预制体路径
        {
            if (path.Contains(m_ConfigFile[i]))
            {
                return true;
            }
        }

        return false;
    }

    #region 热更部分

  
  
    /// <summary>
    /// 删除指定路径下所有文件
    /// </summary>
    /// <param name="path"></param>
    static void DeleteAllFile(string path)
    {
        if (Directory.Exists(path))
        {
            DirectoryInfo directoryInfo = new DirectoryInfo(path);
            FileInfo[] files = directoryInfo.GetFiles("*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                if (files[i].Name.EndsWith(".meta"))
                    continue;
                File.Delete(files[i].FullName);
            }
        }
    }

    #endregion

    #region AB包MD5数据结构

    /// <summary>
    /// AB包MD5信息
    /// </summary>
    [System.Serializable]
    public class ABMD5
    {
        public List<ABMD5Base> ABMD5List;

        public ABMD5()
        {
            ABMD5List = new List<ABMD5Base>();
        }
    }

    /// <summary>
    /// 单个AB包的MD5信息
    /// </summary>
    [System.Serializable]
    public class ABMD5Base
    {
        /// <summary>
        /// AB包文件名
        /// </summary>
        public string Name;

        /// <summary>
        /// MD5值
        /// </summary>
        public string MD5;

        /// <summary>
        /// 文件大小(KB)
        /// </summary>
        public float Size;
    }

    #endregion
}
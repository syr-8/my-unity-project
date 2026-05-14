using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ABConfig", menuName = "CreatABConfig", order = 0)]
public class ABConfig : ScriptableObject
{
    //预制体所在的文件夹路径，会遍历这个文件夹下面所有Prefab,所有的Prefab的名字不能重复，必须保证名字的唯一性
    public List<string> m_AllPrefabPath = new List<string>();
   
    /// <summary>
    /// 所有文件夹路径，每个路径的文件夹都会单独打包
    /// 所有文件夹指的是：资源所在的文件夹（声音、图片、Shader、Mat、）
    /// </summary>
    public List<FileDirABName> m_AllFileDirAB = new List<FileDirABName>();

    [System.Serializable]
    public class FileDirABName
    {
        public string ABName;
        public string Path;
    }
}

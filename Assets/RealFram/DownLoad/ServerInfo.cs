
    using System.Collections.Generic;
    using System.Xml.Serialization;
    using UnityEngine.Serialization;

    [System.Serializable]
    public class ServerInfo
    {
        [XmlElement("GameVersion")]
        public VersionInfo[] GameVersions;
    }

    [System.Serializable]
    public class VersionInfo
    {
         [XmlAttribute("Version")]
        public string Version;//大版本号
        [XmlElement("Patches")]
        public Patches[] patches;//所有的热更包
    }
    
    
    /// <summary>
    /// 热更补丁包
    /// </summary>
    [System.Serializable]
    public class Patches
    {
        /// <summary>
        /// 当前的热更版本
        /// </summary>
        [XmlAttribute] public int Version;

        /// <summary>
        /// 本次热更说明
        /// </summary>
        [XmlAttribute] public string Des;

        /// <summary>
        /// 所有的热更文件
        /// </summary>
        [XmlElement] public List<Patch> Files;
    }
    
    
    /// <summary>
    /// 单个AB包热更信息
    /// </summary>
    [System.Serializable]
    public class Patch
    {
        [XmlAttribute]
        public string ABName;//单个热更AB的名字
        
        [XmlAttribute]
        public string Md5;
        
        [XmlAttribute]
        public float Size;

        [XmlAttribute] public string Url;
        
        [XmlAttribute]
        public string Platform;//当前平台
    }
    
    
    
    

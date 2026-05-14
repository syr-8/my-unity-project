using System.Collections.Generic;
using System.Xml.Serialization;
using System.Runtime.Serialization;

[System.Serializable]
public class AssetBundleConfig
{ 
    [XmlElement("ABList")]
    public List<ABBase> ABList { get; set; }

    public AssetBundleConfig()
    {
        ABList = new List<ABBase>();
    }
}

[System.Serializable]
public class ABBase
{
    [XmlAttribute("Path")]      
    public string Path{ get; set; }
    /// <summary>
    /// 类似于MD5码，MD5相对Crc更加精确，不过这里用CRC做为资源的唯一标示
    /// </summary>
    [XmlAttribute("Crc")]
    public uint Crc { get; set; }
    [XmlAttribute("ABName")]
    public string ABName { get; set; }
    [XmlAttribute("AssetName")]
    public string AssetName { get; set; }
    [XmlElement("ABDependce")]
    public List<string> ABDependce { get; set; }

    public ABBase()
    {
        Path = string.Empty;
        ABName = string.Empty;
        AssetName = string.Empty;
        ABDependce = new List<string>();
    }
}

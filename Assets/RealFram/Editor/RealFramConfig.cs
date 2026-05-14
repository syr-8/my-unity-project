using UnityEngine;
using UnityEditor;


/// <summary>
/// 路径资产文件
/// </summary>
[CreateAssetMenu(fileName = "RealFramConfig", menuName = "RealFramConfig", order = 0)]
public class RealFramConfig : ScriptableObject
{

    /// <summary>
    /// 打包时生成AB包配置表的二进制路径
    /// </summary>
    public string m_ABBytePath; 
    //xml文件夹路径
    public string m_XmlPath;
    //二进制文件夹路径
    public string m_BinaryPath;
    //数据类路径
    public string m_ConfigDataPath;
    /// <summary>
    /// 枚举脚本所在路径
    /// </summary>
    public string m_EnumDataPath;

    /// <summary>
    /// AB包资产文件路径
    /// </summary>
    public  string ABCONFIGPATH; 


    /// <summary>
    /// AB加密的密匙
    /// </summary>
    public string AesKey;
    
   
   
}
[CustomEditor(typeof(RealFramConfig))]
public class RealFramConfigInspector : Editor
{
    public SerializedProperty m_ABBytePath;
    public SerializedProperty m_XmlPath;
    public SerializedProperty m_BinaryPath;
    public SerializedProperty m_ABCONFIGPATH;
    public SerializedProperty m_CONFIGDATAPATH;
    public SerializedProperty m_EnumsPath;
    public SerializedProperty AesKey;

    private void OnEnable()
    {
        m_ABBytePath = serializedObject.FindProperty("m_ABBytePath");
        m_ABCONFIGPATH = serializedObject.FindProperty("ABCONFIGPATH");
        m_XmlPath = serializedObject.FindProperty("m_XmlPath");
        m_BinaryPath = serializedObject.FindProperty("m_BinaryPath");
        m_CONFIGDATAPATH = serializedObject.FindProperty("m_ConfigDataPath");
        m_EnumsPath = serializedObject.FindProperty("m_EnumDataPath");
        AesKey = serializedObject.FindProperty("AesKey");
        
       
    }
    public override void OnInspectorGUI()//Inspector 面板上每帧更新
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(m_ABBytePath, new GUIContent("ab包二进制路径"));//第2个参数  输入框名称   第一个参数：输入框中输入的内容为这个变量赋值
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(m_XmlPath, new GUIContent("Xml路径"));
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(m_BinaryPath, new GUIContent("二进制路径"));
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(m_ABCONFIGPATH, new GUIContent(" AB包资产文件路径"));
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(m_CONFIGDATAPATH, new GUIContent(" 配置文件数据类路径"));
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(m_EnumsPath, new GUIContent(" 枚举脚本所在路径"));
        GUILayout.Space(5);
        EditorGUILayout.PropertyField(AesKey, new GUIContent("AesKey"));
        GUILayout.Space(5);
       
        serializedObject.ApplyModifiedProperties();
    }
}
public static class RealConfig
{
    private const string RealFramPath = "Assets/RealFram/Editor/RealFramConfig.asset";

    public static RealFramConfig GetRealFram()
    {
        RealFramConfig realConfig = AssetDatabase.LoadAssetAtPath<RealFramConfig>(RealFramPath);
        return realConfig;
    }
}

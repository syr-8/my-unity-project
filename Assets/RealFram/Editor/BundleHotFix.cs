#region 模块信息
// ****************************************************************
// Copyright (C) 2017 The company name
//
// 文件名(File Name):             BundleHotFix.cs
// 作者(Author):                  #AuthorName#
// 创建时间(CreateTime):           #CreateTime#
// 修改者列表(modifier):
// 模块描述(Module description):
// ****************************************************************
#endregion


using UnityEngine;
using UnityEditor;
using System.Runtime.InteropServices;

public class BundleHotFix : EditorWindow
{
  [MenuItem("Tools/打包热更包")]
   private static void Init()
    {
        BundleHotFix window = GetWindow<BundleHotFix>("热更包界面");
        window.Show();
    }


    string md5Path = "";
    string hotCount = "1";
    OpenFileName m_OpenFileName = null;

    private void OnGUI()
    {
        GUILayoutOption[] gos = new GUILayoutOption[]
        {
           GUILayout.Width(350),
           GUILayout.Height(20)
        };
        GUILayout.BeginHorizontal();
        md5Path = EditorGUILayout.TextField("ABMD5路径: ", md5Path, gos);//在打包时生成的MD5文件
        if (GUILayout.Button("选择版本ABMD5文件", GUILayout.Width(150), GUILayout.Height(30)))
        {
            m_OpenFileName = new OpenFileName();
            m_OpenFileName.structSize = Marshal.SizeOf(m_OpenFileName);//获取对象大小（字节为单位） 
            m_OpenFileName.filter = "ABMD5文件(*.bytes)\0*.bytes";//筛选的条件
            m_OpenFileName.file = new string(new char[256]);
            m_OpenFileName.maxFile = m_OpenFileName.file.Length;
            m_OpenFileName.fileTitle = new string(new char[64]);
            m_OpenFileName.maxFileTitle = m_OpenFileName.fileTitle.Length;
            m_OpenFileName.initialDir = (Application.dataPath + "/../Version").Replace("/", "\\");//默认路径
            m_OpenFileName.title = "选择MD5窗口";
            m_OpenFileName.flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;

            if (LocalDialog.GetSaveFileName(m_OpenFileName))
            {
                Debug.Log(m_OpenFileName.file);
                md5Path = m_OpenFileName.file;
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        hotCount = EditorGUILayout.TextField("热更补丁版本： ", hotCount, gos);
        GUILayout.EndHorizontal();
        if (GUILayout.Button("开始打热更包", GUILayout.Width(100), GUILayout.Height(50)))
        {
            if (!string.IsNullOrEmpty(md5Path) && md5Path.EndsWith(".bytes"))
            {
                BundleEditor.Build(true, md5Path, hotCount);
            }
        }
    }


}

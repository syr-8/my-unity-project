using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GeneratorType
{
    Find,//组件查找
    Bind,//组件绑定
}
public enum ParseType
{
    Name,
    Tag
}
public class GeneratorConfig
{
    public static string BindComponentGeneratorPath = Application.dataPath + "/../HotProject/HotFix/HotUI/BindCompoent";
    public static string FindComponentGeneratorPath = Application.dataPath + "/../HotProject/HotFix/HotUI/FindCompoent";
    public static string WindowGeneratorPath = Application.dataPath + "/../HotProject/HotFix/HotUI/Window";
    public static string OBJDATALIST_KEY = "objDataList";
    public static GeneratorType GeneratorType = GeneratorType.Find;
    public static ParseType ParseType = ParseType.Name;
    public static string[] TAGArr = { "Image", "RawImage", "Text", "Button", "Slider", "Dropdown", "InputField", "Canvas", "Panel", "ScrollRect" ,"Toggle"};
}

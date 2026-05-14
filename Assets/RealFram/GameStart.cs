using System;
using System.Collections;
using System.Collections.Generic;
using System.Resources;

using UnityEngine;
using UnityEngine.UI;

public class GameStart : MonoSingleton<GameStart>
{
    
public Transform RecylePoolTrs;
public Transform SceneTrs;


/// <summary>
/// 热更完成后调用
/// </summary>
public void StratGame()
{
   AssetBundleManager.Instance.LoadAssetBundleConfig();
   ResourceLoader.Instance.Init(this);
   ObjManager.Instance.Init(RecylePoolTrs, SceneTrs);
 
}
   
   private void Start()
   {
     // ILRuntime已移除，直接启动游戏
     StratGame();
   }

}

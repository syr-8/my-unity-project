using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HotFixWindow : MonoBehaviour
{
   /// <summary>
   /// 弹窗的引用
   /// </summary>
   public CommonConfirm CommonConfirm;

   public GameObject bg, Des;
   public Text desInfo;//热更说明
public Image progress;//进度条
public Text speed;//下载速度
   private void Start()
   {
      //1首先对热更中回调添加方法
      HotPatchManager.Instance.SerInfoError += SerInfoError;
      HotPatchManager.Instance.ItemError += ItemDownloadError;
      HotFix();
   }

   /// <summary>
   /// 文件尝试4次下载失败后弹窗提示
   /// </summary>
   /// <param name="obj"></param>
   /// <exception cref="NotImplementedException"></exception>
   private void ItemDownloadError(string obj)
   {
      CommonConfirm.gameObject.SetActive(true);
      CommonConfirm.Show("资源下载失败", $"{obj}资源下载失败，请重新尝试下载！",CheckVersion,Application.Quit);
   }

   void HotFix()
   {
      //判断当前客户端是否有网络连接
      if (Application.internetReachability == NetworkReachability.NotReachable)
      {
         CommonConfirm.Show("网络连接失败","网络连接失败，请检查网络连接是否增长", () => { Application.Quit();},()=>{Application.Quit();});
      }
      else
      {
         CheckVersion();
      }
   }
//检查是否是需要热更
   void CheckVersion()
   {
      HotPatchManager.Instance.CheckVersion((hot) =>
      {
         if (hot)
         {
            float versioon = HotPatchManager.Instance.CurVersion;
            string size = (HotPatchManager.Instance.LoadSumSize/1024).ToString("f2");
            
            //弹窗提示用户现在有XX兆的资源，是否确定下载   
            CommonConfirm.Show("热更确定",$"当前版本{versioon},需要热更{size}MB,是否确定下载？",OnClickStartDownload,OnClickCanvleDownload);
         }
         else
         {
            Debug.LogError("当前客户端已经是最新的版本不需要热更，直接进入游戏");
            StartOnFinsh();
         }
      });
   }

   private void OnClickCanvleDownload()
   {
     Debug.LogError("用户点击了取消按钮");
   }

   /// <summary>
/// 点击了确认按钮确认下载
/// </summary>
/// <exception cref="NotImplementedException"></exception>
   private void OnClickStartDownload()
   {
      Debug.LogError("用户点击了确认按钮");
      //隐藏弹窗
      CommonConfirm.gameObject.SetActive(false);
      bg.SetActive(true);
      Des.SetActive(true);
      desInfo.text = HotPatchManager.Instance.CurrentPatches.Des;
      //打开进度条、以及热更说明
    StartCoroutine(HotPatchManager.Instance.StartDownAB(StartOnFinsh));

   }
/// <summary>
/// 热更下载完成
/// </summary>
   private void StartOnFinsh()
   {
     //热更完成进入游戏
     Debug.LogError("所有AB下载完成了可以进入游戏了");
     GameStart.Instance.StratGame();
     gameObject.SetActive(false);//隐藏热更面板
   }

   private void SerInfoError()
   {
      //CommonConfirm.Show("提示","服务器配置文件下载失败");
   }

   private float m_SumTime = 0;
   private void Update()
   {
      if (HotPatchManager.Instance.StartDownLoad)
      {
         m_SumTime+=Time.deltaTime;
         progress.fillAmount = HotPatchManager.Instance.GetProgress();
         float downloadSpped=(HotPatchManager.Instance.GetLoadSize()/1024.0f)/m_SumTime;
         speed.text = string.Format("{0:F} M/S",downloadSpped);
      }
   }
}

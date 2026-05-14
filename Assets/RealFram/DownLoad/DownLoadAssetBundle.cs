
    using System;
    using System.Collections;
    using UnityEngine;
    using UnityEngine.Networking;

    public class DownLoadAssetBundle : DownLoadItem
    {
        private UnityWebRequest m_WebResuqet;
        public DownLoadAssetBundle(string url, string path) : base(url, path)
        {
            
        }

        /// <summary>
        /// 实际的在下载AB包了 
        /// </summary>
        /// <param name="callback"></param>
        /// <returns></returns>
        public override IEnumerator Download(Action callback = null)
        {
            m_WebResuqet=UnityWebRequest.Get(Url);
            m_WebResuqet.timeout = 30;
            yield return m_WebResuqet.SendWebRequest();//等待下载完成
            if (m_WebResuqet.result == UnityWebRequest.Result.ConnectionError)
            {
                Debug.LogError("DownLoad Error"+m_WebResuqet.error);
            }
            else
            {
             byte[] bytes= m_WebResuqet.downloadHandler.data;//下载的数据---二进制
                //写入到文件中
                HotPatchManager.CreatFile(FullPath, bytes);
                callback?.Invoke();
            }
        }
        /// <summary>
        /// 获取当前下载的进度
        /// </summary>
        /// <returns></returns>
        public override float GetProcess()
        {
            if (m_WebResuqet != null)
                return m_WebResuqet.downloadProgress;//当前下载的AB包的进度  3/5=0.6 
            return 0;
        }


        /// <summary>
        /// 获取当前文件的下载大小
        /// </summary>
        /// <returns></returns>
        public override long GetCurLength()
        {
            if (m_WebResuqet != null)
                return (long)m_WebResuqet.downloadedBytes;//获取当前已经下载的大小
            return 0;
        }

        public override long GetLength()
        {
            return 0;
        }

        /// <summary>
        /// 当前的AB下载完后，要关闭网络连接等待下一个文件的下载
        /// </summary>
        public override void Destory()
        {
            if (m_WebResuqet != null)
            {
                m_WebResuqet.Dispose();//关闭网络连接
                m_WebResuqet = null;
            }
        }
    }


using System;
using System.Collections;

using System.IO;


/// <summary>
/// 下载文件的基类
/// </summary>
    public abstract class DownLoadItem
    {
        //网络资源URL路径
        public string Url { get; set; }
        //资源下载路径，不包含文件名
        public string SavePath { get; set; }
        //下载的文件名，不包含后缀名
        public string FileNameWithoutExt { get; set; }
        //文件的后缀名
        public string FileExt { get; set; }
        //完整的文件名
        public string FileName { get; set; }
        //下载文件的全路径 路径+文件+后缀名
        public string FullPath { get; set; }
        //原始文件的大小
        public long FileSize { get; set; }
        //当前已下载文件大小
        public long CurrentSize { get; set; }

        /*
         * 如果基类中声明了有参的构造函数，那么也必须要显示声明无参的构造函数
         * 否则，子类在实例化时，会报错
         */
        public DownLoadItem()
        {
            
        }
        public DownLoadItem(string url,string path)
        {
            Url = url;
            SavePath = path;//P+/DownLoad
            FileNameWithoutExt=Path.GetFileNameWithoutExtension(url);//ui1
            FileExt = Path.GetExtension(url);//获取的是文件的后缀名 
            FileName =FileNameWithoutExt + FileExt;
            FullPath = SavePath + "/" + FileName;//P+/DownLoad/ui1
           
        }

        public virtual IEnumerator Download(Action callback = null)
        {
            yield return null;
        }
        
        //获取下载进度
        public abstract float GetProcess();
        //获取当前下载文件的大小
        public abstract long GetCurLength();
        //获取当前已下载的大小
        public abstract long GetLength();
        public abstract void Destory();
    }

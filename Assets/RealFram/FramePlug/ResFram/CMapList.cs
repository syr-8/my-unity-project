
    using System.Collections.Generic;
    using UnityEngine.Windows.Speech;

    public class CMapList<T> where T : class ,new()
    {
        //创建一个链表
        DoubleLink<T> m_DLink = new DoubleLink<T>();

        /// <summary>
        /// 当前的字典存储了所有数据对应的节点
        /// </summary>
        private Dictionary<T, DoubleLinkNode<T>> m_FindMap = new Dictionary<T, DoubleLinkNode<T>>();

        ~CMapList()
        {
            Clear();
        }
        
        //清空所有的链表
        public void Clear()
        {
           //一直判断我的链表是否有尾节点
           while (m_DLink.Tail!=null)
           {
               m_DLink.RemoveNode(m_DLink.Tail);
           }
        }

        /// <summary>
        /// 添加一个数据到头部
        /// </summary>
        /// <param name="t"></param>
        public void InsertToHead(T t)
        {
            if(m_FindMap.TryGetValue(t,out DoubleLinkNode<T> node)&&node!=null)
            {
                m_DLink.MoveToHead(node);
                return;
            }

            m_DLink.AddFirst(t);
            m_FindMap[t] = m_DLink.Head;
        }
        
/// <summary>
/// 从表尾弹出一个节点进行删除
/// </summary>
        public void Pop()
        {
            if(m_DLink.Tail!=null)
                Remove(m_DLink.Tail.Data);
        }

        /// <summary>
        /// 获取表尾的节点
        /// </summary>
        /// <returns></returns>
        public T Back()
        {            
            return m_DLink.Tail?.Data;
        }   
        public void Remove(T t)
        {
            if (!m_FindMap.TryGetValue(t, out DoubleLinkNode<T> nodel) || nodel == null)
            {
                return;
            }
            m_DLink.RemoveNode(nodel);
            m_FindMap.Remove(t);
        }

        /// <summary>
        /// 获取当前链表的大小
        /// </summary>
        /// <returns></returns>
        public int Size()
        {
            return m_FindMap.Count;
        }
        
        
    }

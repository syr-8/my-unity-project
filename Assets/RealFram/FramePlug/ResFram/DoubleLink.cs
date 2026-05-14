using System;

/// <summary>
/// 双向链表结构
/// </summary>
/// <typeparam name="T">链表存储的数据类型</typeparam>
public class DoubleLink<T> where T: class, new()
{
    /// <summary>
    /// 头节点（第一个节点）
    /// </summary>
    public DoubleLinkNode<T> Head { get; private set; }

    /// <summary>
    /// 尾节点（最后一个节点）
    /// </summary>
    public DoubleLinkNode<T> Tail { get; private set; }

    /// <summary>
    /// 链表节点数量
    /// </summary>
    public int Count { get; private set; }

    protected ClassObjectPool<DoubleLinkNode<T>> m_DoubleLinkNodePool=new ClassObjectPool<DoubleLinkNode<T>>(500);
    
    
    /// <summary>
    /// 构造函数
    /// </summary>
    public DoubleLink()
    {
        Head = null;
        Tail = null;
        Count = 0;
    }

    /// <summary>
    /// 在链表头部添加节点
    /// </summary>
    /// <param name="data">要添加的数据</param>
    /// <returns>新创建的节点</returns>
    public DoubleLinkNode<T> AddFirst(T data)
    {
        DoubleLinkNode<T> newNode = new DoubleLinkNode<T>(data);

        if (Head == null)
        {
            // 链表为空，新节点既是头节点也是尾节点
            Head = newNode;
            Tail = newNode;
        }
        else
        {
            // 将新节点插入到头部
            newNode.Next = Head;
            Head.Prev = newNode;
            Head = newNode;
        }

        Count++;
        return newNode;
    }
    public void RemoveNode(DoubleLinkNode<T> node)
    {
       if(node==null)return;
       if(node==Head)
           Head=node.Next;
        if(node==Tail)
            Tail=node.Prev;
        
        if(node.Prev!=null)
            node.Prev.Next = node.Next;
        
       if (node.Next != null)
       {
          node.Next.Prev = node.Prev;
       }

       node.Prev = node.Next = null;
       node.Data = null;
       m_DoubleLinkNodePool.Recycle(node);//回收节点
       Count--;
    }

    public void MoveToHead(DoubleLinkNode<T> node)
    {
        if(node==null||node==Head)
            return;
        if(node.Prev==null&&node.Next==null)
            return;
        if (node == Tail)
            Tail = node.Prev;
        if (node.Prev != null)
            node.Prev.Next = node.Next;
        if (node.Next != null)
            node.Next.Prev = node.Prev;
        node.Prev = null;
        node.Next = Head;
        Head.Prev=node;
        Head=node;
        if (Tail == null)
            Tail = Head;
    }
    
    public void MoveTail(DoubleLinkNode<T> node)
    {
        if(node==null||node==Tail)
            return;
        if(node.Prev==null&&node.Next==null)
            return;
        if (node == Head)
            Head = node.Next;
        if (node.Prev != null)
            node.Prev.Next = node.Next;
        if (node.Next != null)
            node.Next.Prev = node.Prev;
        node.Next = null;
        node.Prev = Tail;
        Tail.Next=node;
        Tail=node;
        if (Head == null)
            Head = Tail;
    }
   
    /// <summary>
    /// 判断链表是否为空
    /// </summary>
    /// <returns>如果链表为空返回true，否则返回false</returns>
    public bool IsEmpty()
    {
        return Count == 0;
    }

    /// <summary>
    /// 清空链表
    /// </summary>
    public void Clear()
    {
        Head = null;
        Tail = null;
        Count = 0;
    }
}


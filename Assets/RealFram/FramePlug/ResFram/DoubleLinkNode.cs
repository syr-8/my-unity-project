using System;

/// <summary>
/// 双向链表节点
/// </summary>
/// <typeparam name="T">节点存储的数据类型</typeparam>
public class DoubleLinkNode<T> where T: class, new()
{
    /// <summary>
    /// 节点存储的数据
    /// </summary>
    public T Data { get; set; }

    /// <summary>
    /// 前一个节点的引用（头节点/上一个节点）
    /// </summary>
    public DoubleLinkNode<T> Prev { get; set; }

    /// <summary>
    /// 下一个节点的引用
    /// </summary>
    public DoubleLinkNode<T> Next { get; set; }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="data">节点数据</param>
    public DoubleLinkNode(T data)
    {
        Data = data;
        Prev = null;
        Next = null;
    }

    /// <summary>
    /// 无参构造函数
    /// </summary>
    public DoubleLinkNode()
    {
        Data = default(T);
        Prev = null;
        Next = null;
    }
}


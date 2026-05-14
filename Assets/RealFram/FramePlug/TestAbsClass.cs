using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class TestAbsClass
{
    public virtual int ID
    {
        get;
        set;
    }
    public virtual void TestVirtual(string str)
    {
        Debug.Log("这里是基类中的方法调用，传递的参数是" + str);
    }  

    public abstract void TestAbstract(int gg);
}

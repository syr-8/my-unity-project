using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CommonConfirm : MonoBehaviour
{
    public Text titleText;
    public Text contentText;
    public Button Sure, Cancle;
    void Start()
    {
        titleText = transform.Find("Title").GetComponent<Text>();
        contentText = transform.Find("Des").GetComponent<Text>();
        Sure = transform.Find("ConfirmButton").GetComponent<Button>();
        Cancle = transform.Find("CancleButton").GetComponent<Button>();
      
    }

    public void Show(string title,string content,UnityEngine.Events.UnityAction confirmAction,UnityEngine.Events.UnityAction cancleAction)
    {
        Sure.onClick.RemoveAllListeners();
        Cancle.onClick.RemoveAllListeners();
        titleText.text=title;
        contentText.text=content;
        Sure.onClick.AddListener(confirmAction);
        Cancle.onClick.AddListener(cancleAction);
    }
    
    
    
}

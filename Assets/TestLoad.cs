using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TestLoad : MonoBehaviour
{
    public Image _IM;
    public Image _IM2;
    private string path = "Assets/GameData/UI/UI/botbtnBG.png";
    // Start is called before the first frame update
    private void Awake()
    {
        AssetBundleManager.Instance.LoadAssetBundleConfig();
    }

    void Start()
    {
        _IM.sprite=ResourceLoader.Instance.LoadResource<Sprite>(path);
        _IM2.sprite=ResourceLoader.Instance.LoadResource<Sprite>("Assets/GameData/UI/UI/campaign2.png");
        _IM2.sprite=ResourceLoader.Instance.LoadResource<Sprite>("Assets/GameData/UI/UI/campaign2.png");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

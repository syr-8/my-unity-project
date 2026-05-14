using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CityWindow : MonoBehaviour
{
    public Image iamge1;

    private string path = "Assets/GameData/UI/UI/pass.png";
    // Start is called before the first frame update
    void Start()
    {
        iamge1.sprite = ResourceLoader.Instance.LoadResource<Sprite>(path);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RewardedAdButton : MonoBehaviour
{

    private void Start()
    {
        RefreshButton();
    }
    private void RefreshButton()
    {
        if (GetComponent<Button>().interactable)
        {
            GetComponent<Button>().interactable = AdsManager.Instance.RewardedAdAvailable();
            
        }
        
    }


    private void OnEnable()
    {
        EventManager._EventManInstance.OnGameOver += RefreshButton;
    }
    private void OnDisable()
    {
        EventManager._EventManInstance.OnGameOver -= RefreshButton;
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class EventManager : MonoBehaviour
{
    public static EventManager _EventManInstance;


    public event Action<float> OnShot;
    public event Action<float> OnReload;
    public event Action<int> OnBonusHit;
    public event Action OnGameStart;
    public event Action OnGameOver;
    public event Action OnGamePause;
    public event Action OnGameResume;
    public event Action OnLeaderBoardOpen;
    public event Action OnRevive;
   
    
    


    private void Awake()
    {
        _EventManInstance = this;
    }
    public void ShotEvent(float _value)
    {
        if(OnShot != null)
        {
            OnShot(_value);
        }
    }
    public void GameOverEvent()
    {
        if(OnGameOver != null)
        {
            OnGameOver();
        }
    }
    public void StartGameEvent()
    {
        if(OnGameStart != null)
        {
            OnGameStart();
        }
    }
    public void PauseGameEvent()
    {
        if(OnGamePause != null)
        {
            OnGamePause();
        }
    }
    public void ReloadEvent(float _temp)
    {
        if(OnReload != null)
        {
            OnReload(_temp);
        }
    }
    public void ResumeGame()
    {
        if(OnGameResume != null)
        {
            OnGameResume();
        }
    }
    public void OpenLeaderBoardEvent()
    {
        if(OnLeaderBoardOpen != null)
        {
            OnLeaderBoardOpen();
        }
    }
    public void ReviveEvent()
    {
        if(OnRevive != null)
        {
            OnRevive();
        }
    }
    public void BonusHitEvent(int _bonusAmount)
    {
        if(OnBonusHit != null)
        {
            OnBonusHit(_bonusAmount);
        }
    }

}

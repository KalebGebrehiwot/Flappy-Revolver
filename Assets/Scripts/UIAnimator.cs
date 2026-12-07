using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG;
using DG.Tweening;

public class UIAnimator : MonoBehaviour
{
    [SerializeField] CanvasGroup playPanel, menuPanel, gameOverPanel, pausedPanel;
    [SerializeField] CanvasGroup backupBulletUI;

    private CanvasGroup activePanel;

    private void Start()
    {
        
        MenuUI();
    }

    public void MenuUI()
    {
        if(activePanel != null)
        { 
            activePanel.DOFade(0, 0.25f).SetUpdate(true);
            activePanel.blocksRaycasts = activePanel.interactable = false;
        }

        menuPanel.DOFade(1, 0.25f).SetUpdate(true);
        activePanel = menuPanel;
        activePanel.blocksRaycasts = activePanel.interactable = true;
        BackUpBulletsUIAnim(1);

    }
    public void PlayUI()
    {
        if (activePanel != null)
        {
            activePanel.DOFade(0, 0.25f).SetUpdate(true);
            activePanel.blocksRaycasts = activePanel.interactable = false;
        }

        playPanel.DOFade(1, 0.25f).SetUpdate(true);
        activePanel = playPanel;
        activePanel.blocksRaycasts = activePanel.interactable = true;
        BackUpBulletsUIAnim(1);
    }
    public void GameOverUI()
    {
        if (activePanel != null)
        {
            activePanel.DOFade(0, 0.25f).SetUpdate(true);
            activePanel.blocksRaycasts = activePanel.interactable = false;
        }

        gameOverPanel.DOFade(1, 0.25f).SetUpdate(true);
        activePanel = gameOverPanel;
        activePanel.blocksRaycasts = activePanel.interactable = true;
        BackUpBulletsUIAnim(0);
    }
    public void PauseUI()
    {
        if (activePanel != null)
        {
            activePanel.DOFade(0, 0.25f).SetUpdate(true);
            activePanel.blocksRaycasts = activePanel.interactable = false;
        }

        pausedPanel.DOFade(1, 0.25f).SetUpdate(true);
        activePanel = pausedPanel;
        activePanel.blocksRaycasts = activePanel.interactable = true;
        BackUpBulletsUIAnim(0);
    }
    public void BackUpBulletsUIAnim(int i)
    {
       backupBulletUI.DOFade(i,0.25f).SetUpdate(true);
    }
    
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager instance;
   
    [SerializeField] TextMeshProUGUI scoreUI,finalScoreTxt,MenuHighScoreTxt,bonusScoreUI, GOHighScore, bottlesHitTxt;
    [SerializeField] GameObject[] bulletUIs;
    [SerializeField] GameObject[] backUpBulletsUI;

    [SerializeField] UIAnimator uiAnimator;
    [SerializeField] Button rewardedAdButton,rewardedAdButton2;
    [SerializeField] GameObject newHStxt, tutText;



    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        uiAnimator = GetComponent<UIAnimator>();
        MenuUI();
       
    }
    private void FixedUpdate()
    {
        
        

        if (GameManager._GameManInstance.gameState == GameManager.GameState.PlayState)
        {
            scoreUI.text =Mathf.RoundToInt(GameManager._GameManInstance.score/4) + "m";
            bonusScoreUI.text = "Bonus : " + GameManager._GameManInstance.BonusScore.ToString();
        }

        

    }
   
    public void UpdateBulletUI()
    {
        int ammoCount = GameManager._GameManInstance.playerControlls.ammo;
        int backUpAmmoCount = GameManager._GameManInstance.playerControlls.backUpAmmo;


        for (int i = 0; i < bulletUIs.Length; i++)
        {
            if (i < ammoCount)
            {
                bulletUIs[i].SetActive(true);

            }
            else
            {
                bulletUIs[i].SetActive(false);
            }
        }
        for (int i = 0; i < backUpBulletsUI.Length; i++)
        {
            if (i < backUpAmmoCount)
            {
                backUpBulletsUI[i].SetActive(true);

            }
            else
            {
                backUpBulletsUI[i].SetActive(false);
            }
        }
    }
    void PlayUI()
    {
        uiAnimator.PlayUI();
    }
    void PauseUI()
    {
        uiAnimator.PauseUI();
    }
    void GameOverUI()
    {
        rewardedAdButton2.interactable = !GameManager._GameManInstance.hasRevived;

        uiAnimator.GameOverUI();
        finalScoreTxt.text = (GameManager._GameManInstance.finalScore).ToString();
        GOHighScore.text = StoreOrLoadScore.GetScore(GameManager._GameManInstance.encryptionKey).ToString();
        bottlesHitTxt.text = "x" + GameManager._GameManInstance.bottlesHit;
        if (GameManager._GameManInstance.newHighScore)
        {
            newHStxt.SetActive(true);
        }
        else
        {
            newHStxt.SetActive(false);
        }
    }

 
    public void MenuUI()
    {
        rewardedAdButton.interactable = (GameManager._GameManInstance.playerControlls.backUpAmmo < 6) ;

        MenuHighScoreTxt.text = GameManager._GameManInstance.HighScore.ToString();
        uiAnimator.MenuUI();
        int randInt = Random.Range(0, 101);
        if(randInt > 80)
        {
          
            tutText.SetActive(true);
        }
        else
        {
            
            tutText.SetActive(false);   
        }
    }

    public void LeaderBoardUI()
    {
      //  UIanimator.Play("LeaderBoardUIAnim");
    }
  

    private void OnEnable()
    {
        EventManager._EventManInstance.OnGameOver += GameOverUI;
        EventManager._EventManInstance.OnGameStart += PlayUI;
        EventManager._EventManInstance.OnGamePause += PauseUI;
        EventManager._EventManInstance.OnGameResume += PlayUI;
        EventManager._EventManInstance.OnRevive += PlayUI;
        EventManager._EventManInstance.OnLeaderBoardOpen += LeaderBoardUI;

       
       
        
    }
    private void OnDisable()
    {
        EventManager._EventManInstance.OnGameOver -= GameOverUI;
        EventManager._EventManInstance.OnGameStart -= PlayUI;
        EventManager._EventManInstance.OnGamePause -= PauseUI;
        EventManager._EventManInstance.OnGameResume -= PlayUI;
        EventManager._EventManInstance.OnRevive -= PlayUI;
        EventManager._EventManInstance.OnLeaderBoardOpen -= LeaderBoardUI;



    }

}

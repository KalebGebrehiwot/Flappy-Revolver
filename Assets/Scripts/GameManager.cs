using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;


public class GameManager : MonoBehaviour
{
    [SerializeField] public string encryptionKey;
    [SerializeField] private GameObject timerTxt;
   

    public static GameManager _GameManInstance;

    public GameState gameState;
    public PlayerControlls playerControlls;
    public Transform playerTransform;
   
    public AudioManager audioMan;
    public bool hasRevived = false, newHighScore;
    public Rigidbody2D playerRb2D;
   
    
    public int score => Mathf.RoundToInt(playerTransform.position.x);
    public int BonusScore;
    public int finalScore;
    public int HighScore;
    public int bottlesHit;
    public float randMRx;
    public float randMidGx;
    public float randCloudsx;

    private GameObject player;

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        if(Application.targetFrameRate != 60)
        {
            Application.targetFrameRate = 60;
        }
      
        _GameManInstance = this;
        player = playerTransform.gameObject;

        if (!PlayerPrefs.HasKey("Highscore"))
        {
            StoreOrLoadScore.initializePlayerPrefHS(encryptionKey);
        }
        if (!PlayerPrefs.HasKey("BackUpAmmo"))
        {
            PlayerPrefs.SetInt("BackUpAmmo", 6);
        }

        randCloudsx = Random.Range(-12, 12);
        randMidGx = Random.Range(-12, 12);       
        randMRx = Random.Range(-12, 12);
    }
    void Start()
    {
        HighScore = StoreOrLoadScore.GetScore(encryptionKey);
        gameState = GameState.MenuState;
        player = GameObject.FindGameObjectWithTag("Player");
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        playerRb2D = player.GetComponent<Rigidbody2D>();
       

       

    
    }

   
    void Update()
    {



        //if (Input.GetKey(KeyCode.H))
        //{
        //    Debug.Log(StoreOrLoadScore.GetScore(encryptionKey));
        //}
        if (Input.GetKey(KeyCode.R))
        {
            RefillBackUpAmmo();
        }

        switch (gameState)
        {
            case GameState.MenuState:
                
                if(Input.touchCount > 0)
                {
                    Touch touch = Input.GetTouch(0);
                    if( !EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    {
                    
                        if(touch.phase == TouchPhase.Began )
                        {
                           EventManager._EventManInstance.StartGameEvent();
                             gameState = GameState.PlayState;
                       
                        }
                    }
                }else if (Input.GetKey(KeyCode.Space))
                {
                        EventManager._EventManInstance.StartGameEvent();
                        gameState = GameState.PlayState;
                   
                }
               
               

             
               

                break;
            case GameState.PlayState:
                Time.timeScale = 1;

                break;
            case GameState.PauseState:

                Time.timeScale = 0;

                break;
            case GameState.GameOverState:

                //if (Input.touchCount > 0)
                //{
                //    Touch touch = Input.GetTouch(0);
                //    if (touch.phase == TouchPhase.Began)
                //    {
                //        ReloadScene();
                //    }
                //}else if (Input.GetKey(KeyCode.Space))
                //{
                //    ReloadScene();
                //}


                break;
        }
        //if (Input.GetKeyDown(KeyCode.O))
        //{
        //    StoreOrLoadScore.SetNewHighScore(0, encryptionKey);
        //}
    }

    void AddBonusScore(int _bonusAmount)
    {
        BonusScore += _bonusAmount;
    }
    void PauseGame()
    {
        gameState = GameState.PauseState;
    }
    void ResumeGame()
    {
        StartCoroutine("ResumeCountDown");
    }

    public void ReloadScene()
    {
        Debug.Log(PlayerPrefs.GetInt("PlaysSinceAd"));
        if (PlayerPrefs.GetInt("PlaysSinceAd") > 10)
        {
            AdsManager.Instance.ShowInterstitialAd();
        }

        SceneManager.LoadScene(0);
    }
    public void RefillBackUpAmmo()
    {
        PlayerPrefs.SetInt("BackUpAmmo", 6);
        playerControlls.UpdateBackUpAmmo();
    }

    public void PlayStorePage()
    {
        
    }
    void GameOver()
    {
        finalScore = score/4 + BonusScore ;
        
        if(finalScore > StoreOrLoadScore.GetScore(encryptionKey))
        {   Debug.Log(finalScore);
            StoreOrLoadScore.SetNewHighScore(finalScore, encryptionKey);
        }
        gameState = GameState.GameOverState;
        int playsSinceAd = PlayerPrefs.GetInt("PlaysSinceAd");
        PlayerPrefs.SetInt("PlaysSinceAd", playsSinceAd + 1);
        
        


    }
    void Revive()
    {
      
        hasRevived = true;
        
        gameState = GameState.MenuState;
        player.SetActive(true);
        playerTransform.position = new Vector3(score, 0, 0);
        playerTransform.rotation = Quaternion.Euler(new Vector3(0, 0, 230));
        playerControlls.enabled = false;
        playerControlls.ammo = 6;


        GameObject[] pillars = GameObject.FindGameObjectsWithTag("Pillar");
        foreach(GameObject pillar in pillars)
        {
            float distFromPlayer = Mathf.Abs(pillar.transform.position.x - score);
            if(distFromPlayer < 4)
            {
                Destroy(pillar);
            }
        }

       
    }

    public enum GameState
    {
        MenuState,
        PlayState,
        PauseState,
        GameOverState
    }
   
    
    IEnumerator ResumeCountDown()
    {
        int timeLeft = 3;
        timerTxt.SetActive(true);
        timerTxt.GetComponent<TextMeshProUGUI>().text = timeLeft.ToString();
        while(timeLeft > 0)
        {
            yield return new WaitForSecondsRealtime(1);
            timeLeft--;

            timerTxt.GetComponent<TextMeshProUGUI>().text = timeLeft.ToString();
            Debug.Log(timeLeft);
        }
        timerTxt.SetActive(false); 
        gameState = GameState.PlayState;
    }
    private void OnEnable()
    {
       
        EventManager._EventManInstance.OnGameOver += GameOver;
        EventManager._EventManInstance.OnGamePause += PauseGame;
        EventManager._EventManInstance.OnGameResume += ResumeGame;
        EventManager._EventManInstance.OnRevive += Revive;
        EventManager._EventManInstance.OnBonusHit += AddBonusScore;
        
    }
    private void OnDisable()
    {
      
        EventManager._EventManInstance.OnGameOver -= GameOver;
        EventManager._EventManInstance.OnGamePause -= PauseGame;
        EventManager._EventManInstance.OnGameResume -= ResumeGame;
        EventManager._EventManInstance.OnRevive -= Revive;
        EventManager._EventManInstance.OnBonusHit -= AddBonusScore;
    }
}

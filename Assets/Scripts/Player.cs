using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] float gravityScale;

   

    private Rigidbody2D rb;
    

    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        
    }

 
    void FixedUpdate()
    {
        if(GameManager._GameManInstance.gameState == GameManager.GameState.MenuState)
        {
           rb.gravityScale = 0;
        }else if(GameManager._GameManInstance.gameState == GameManager.GameState.PlayState)
        {
            rb.gravityScale = gravityScale;
        }

        Physics2D.IgnoreLayerCollision(6,7);
    }

    void InitializePlayer()
    {
        PlayerControlls _playerControlls = GetComponent<PlayerControlls>();
        rb.gravityScale = gravityScale;
        _playerControlls.enabled = true;
      
        _playerControlls.Shoot();
        
    }

    

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Ground") || collision.collider.CompareTag("Pillar"))
        {
           
            gameObject.SetActive(false);
            EventManager._EventManInstance.GameOverEvent();
        }
    }

    private void OnEnable()
    {
        EventManager._EventManInstance.OnGameStart += InitializePlayer;
     
    }
    private void OnDisable()
    {
        EventManager._EventManInstance.OnGameStart -= InitializePlayer;
       
    }
}

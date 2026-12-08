using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using FlappyRevolver.Controls;

public class PlayerControlls : MonoBehaviour
{

    [SerializeField] float rotationSpeed,recoilForce;
    [SerializeField] GameObject bulletPrefab;

    public int ammo;
    public int backUpAmmo;
    

    private Rigidbody2D rb;
    private Transform shotPos;
    private GameplayControls _controls;

    private void Awake()
    {
        _controls = new GameplayControls();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        shotPos = transform.GetChild(0);
        UpdateBackUpAmmo();
        
    }


    void Update()
    {
        

        if (GameManager._GameManInstance.gameState == GameManager.GameState.PlayState)
        {
            if (_controls.Tap.WasPressedThisFrame())
            {
                if (!EventSystem.current.IsPointerOverGameObject())
                {
                       Shoot();
                }
            }
            else if (_controls.ShootKey.WasPressedThisFrame())
            {
                
                    Shoot();
                
            }
        }
        
        
    }

    private void ShotFX()
    {
        Instantiate(bulletPrefab, shotPos.position, transform.rotation * Quaternion.Euler(new Vector3(0,0,-90)));
        StartCoroutine("FlashTimer");
    }
    public void Shoot()
    {
        
        if(ammo > 0 || backUpAmmo > 0)
        {
            ShotFX();
            Vector3 addVelocity = -transform.right * recoilForce;
            rb.linearVelocity = new Vector2(Mathf.Clamp(rb.linearVelocity.x + addVelocity.x,-5,5), Mathf.Clamp(addVelocity.y,-5,5));
            if (ammo > 0) { ammo--; } else { backUpAmmo--; PlayerPrefs.SetInt("BackUpAmmo", backUpAmmo); }
           
            rb.angularVelocity = rotationSpeed * FlipDir();
            GameManager._GameManInstance.audioMan.PlaySound("Gunshot");
   
            
            float horizontalVel = (-transform.right * recoilForce).x;
            EventManager._EventManInstance.ShotEvent(-horizontalVel);
        }
        else
        {

            GameManager._GameManInstance.audioMan.PlaySound("EmptyClip");


        }
        UIManager.instance.UpdateBulletUI();


    }
    
    int FlipDir()
    {
      float _angle = Vector2.SignedAngle(Vector2.up, transform.right); 
        int _dir = 1;
        if (_angle >= -20)
        {
            _dir = -1;
        }
        else
        {
            _dir = 1;
        }
        return _dir;
    }
    public void UpdateBackUpAmmo()
    {
        backUpAmmo = PlayerPrefs.GetInt("BackUpAmmo");
        UIManager.instance.UpdateBulletUI();
    }
    private void OnEnable()
    {
        _controls.Enable();
        EventManager._EventManInstance.OnGameStart += UpdateBackUpAmmo;
    }
    private void OnDisable()
    {
        _controls.Disable();
        EventManager._EventManInstance.OnGameStart -= UpdateBackUpAmmo;
    }
    private void OnDestroy()
    {
        _controls.Dispose();
    }

    IEnumerator FlashTimer()
    {
        SpriteRenderer flashSpriteRenderer = shotPos.gameObject.GetComponent<SpriteRenderer>();


        flashSpriteRenderer.enabled = true;
        
        yield return new WaitForSeconds(0.05f);
        
        flashSpriteRenderer.enabled = false;
    }
}

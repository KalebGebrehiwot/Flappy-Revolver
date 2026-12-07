using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlappyBirdScript : MonoBehaviour
{
    [SerializeField] private float speed = 2, flapHeight = 1;
    [SerializeField] Transform subject;
    [SerializeField] Camera cam;

    public float startPos;

    private Rigidbody2D rb;
    private bool playedEagleSoundBool = false;




    float travel => cam.transform.position.x;
    float distFromSubject => transform.position.z - subject.position.z;
    float clippingPlane => (cam.transform.position.z + (distFromSubject > 0 ? cam.farClipPlane : cam.nearClipPlane));
    float parallaxFactor => Mathf.Abs(distFromSubject) / clippingPlane;

     
    void Start()
    {
        cam = Camera.main;
        subject = GameManager._GameManInstance.playerTransform;
        
        rb = GetComponent<Rigidbody2D>();
        InvokeRepeating("Flap", 1, 1);
       
    }

 
    void FixedUpdate()
    {
        float playerVelX = (GameManager._GameManInstance.playerRb2D.linearVelocity.x != 0) ? GameManager._GameManInstance.playerRb2D.linearVelocity.x * 5: 1;

        transform.position = new Vector3(startPos + travel * parallaxFactor, transform.position.y, transform.position.z);
        startPos += speed * Time.deltaTime;

        Quaternion rotz;
        if(rb.linearVelocity.y > 0)
        {
            rotz = Quaternion.Euler(0,180,45);
        }else if(rb.linearVelocity.y == 0)
        {
           rotz = Quaternion.Euler(0, 180, 0);
        }
        else
        {
            rotz = Quaternion.Euler(0, 180, -45);
        }
        transform.rotation = Quaternion.Lerp(transform.rotation, rotz, 0.5f);

        if(transform.position.x - GameManager._GameManInstance.playerTransform.position.x < 8 && !playedEagleSoundBool)
        {
            PlayEagleSound();
            playedEagleSoundBool = true;
        }
    }
    void Flap()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, flapHeight,0);
        Debug.Log("Flap");
    }
    void PlayEagleSound()
    {
        GameManager._GameManInstance.audioMan.PlaySound("EagleSound");
    }
}

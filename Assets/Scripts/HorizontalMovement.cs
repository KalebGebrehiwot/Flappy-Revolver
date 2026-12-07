using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HorizontalMovement : MonoBehaviour
{
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (GameObject.Find("ReloadPickUp") != null)
            rb.linearVelocity = GameObject.Find("ReloadPickUp").GetComponent<Rigidbody2D>().linearVelocity;
    }

  
    void Update()
    {
       
    }

    void ChangeVelocity(float _speed)
    {
        //rb.AddForce(Vector2.right * _speed * 10);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x + _speed*0.75f, 0);
    }

    private void OnEnable()
    {
        EventManager._EventManInstance.OnShot += ChangeVelocity;
    }
    private void OnDisable()
    {
        EventManager._EventManInstance.OnShot -= ChangeVelocity;
    }
}

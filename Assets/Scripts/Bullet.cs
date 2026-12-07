using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] float speed;

    private Rigidbody2D rb;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        Destroy(gameObject,3);
    }

    void FixedUpdate()
    {
        rb.linearVelocity = transform.up * speed;
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Ground") || collision.CompareTag("Pillar"))
        {
            Destroy(gameObject);
        }else if (collision.CompareTag("Target"))
        {
            collision.GetComponent<BonusTarget>().TargetHit();
        }
    }
}

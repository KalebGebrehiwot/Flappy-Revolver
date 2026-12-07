using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform playerTransform;

    private Rigidbody2D playerRb;

    private void Start()
    {
        playerRb = playerTransform.GetComponent<Rigidbody2D>();
    }
    private void FixedUpdate()
    {
        float playerSpeed = playerRb.linearVelocity.x;
        float targetXpos = playerTransform.position.x + (3 * playerSpeed / 5);
        transform.position = Vector3.Lerp(transform.position,new Vector3(targetXpos, 0, transform.position.z), Time.deltaTime * 2);
        //transform.DOMoveX(targetXpos, 1);
    }
}

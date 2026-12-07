using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowTransformOnX : MonoBehaviour
{
    [SerializeField] Transform transformToFollow;
    void FixedUpdate()
    {
        transform.position = new Vector3(transformToFollow.position.x, transform.position.y, 0);
    }
}

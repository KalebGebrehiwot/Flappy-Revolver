using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyAfter : MonoBehaviour
{
    
    [SerializeField] float time = 3, distance;
    [SerializeField] DestroyBy destroyBy;
    void Start()
    {
       if(destroyBy == DestroyBy.Time)
        Destroy(gameObject, time);
    }

    private void Update()
    {
        if(destroyBy == DestroyBy.Distance)
        {
           if( GameManager._GameManInstance.playerTransform.position.x - transform.position.x > distance)
           {
            Destroy(gameObject);
           }
        }
       
    }

    enum DestroyBy
    {
        Time,
        Distance
    }

}

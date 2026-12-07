using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PillarScript : MonoBehaviour
{
    [SerializeField] float variationMultiplier;
    void Start()
    {
        int randInt = Random.Range(0, 101);
        
        transform.position += new Vector3(0, Random.Range(0, Mathf.Abs(randInt/120)) * variationMultiplier , 0);
    }
    public void DestroyReloadPickUp()
    {
       
            Destroy(transform.GetChild(0).gameObject);
        
    }
    
    void Update()
    {
        
    }
}

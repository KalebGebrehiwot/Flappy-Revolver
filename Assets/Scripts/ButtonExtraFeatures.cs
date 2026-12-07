using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ButtonExtraFeatures : MonoBehaviour
{
    [SerializeField] bool setAlphaTreshold;
    void Start()
    {
        if (setAlphaTreshold)
        {
            GetComponent<Image>().alphaHitTestMinimumThreshold = 0.1f;

        } 
    }

   
    void Update()
    {
        
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG;
using DG.Tweening;

public class Parallax : MonoBehaviour
{
    [SerializeField] Transform subject;
    [SerializeField] Transform vCam;
    [SerializeField] Camera cam;
    [SerializeField] bool customParallaxFactor, loop;
    [SerializeField] float customPF;
    [SerializeField] ParallaxObj parallaxObjType;
  


    private float startPos;
    private float lenght;


    float travel => vCam.position.x;
    float distFromSubject => transform.position.z - subject.position.z;
    float clippingPlane => (cam.transform.position.z + (distFromSubject > 0 ? cam.farClipPlane : cam.nearClipPlane));
    float parallaxFactor => Mathf.Abs(distFromSubject) / clippingPlane;

    private void Start()
    {
        switch (parallaxObjType)
        {
            case ParallaxObj.Clouds:
              startPos = transform.position.x + GameManager._GameManInstance.randCloudsx;
                break;
            case ParallaxObj.MidGround:
                startPos = transform.position.x + GameManager._GameManInstance.randMidGx;
                break;
            case ParallaxObj.MountainRange:
                startPos = transform.position.x + GameManager._GameManInstance.randMRx;
                break;
        }
        
        lenght = GetComponent<SpriteRenderer>().bounds.size.x;

    }
    private void Update()
    {
        float temp = (cam.transform.position.x * (1 - parallaxFactor));
        //float distFromCam = cam.transform.position.x - transform.position.x;

        if (!customParallaxFactor)
        {
            //transform.position = Vector3.Lerp(transform.position , new Vector3( startPos + travel * parallaxFactor ,transform.position.y, transform.position.z), Time.deltaTime);
            transform.position = new Vector3( startPos + travel * parallaxFactor ,transform.position.y, transform.position.z);
            //transform.DOMoveX(startPos + travel * parallaxFactor, 0.1f);
        }
        else
        {
            transform.position = new Vector3(startPos + travel * customPF, transform.position.y, transform.position.z);
        }
        if (loop)
        {
           if (temp >  (startPos + lenght))
           {
              startPos += lenght * 3;
           }
           else if (temp < (startPos - lenght))
           {
            startPos -= lenght * 3;
           }
        }
       
      
    }

    enum ParallaxObj
    {
        Clouds,
        MountainRange,
        MidGround
    }
}

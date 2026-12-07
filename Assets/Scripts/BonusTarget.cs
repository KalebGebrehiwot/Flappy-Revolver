using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BonusTarget : MonoBehaviour
{
    [SerializeField] int bonusAmount;

    private SpriteRenderer spriteRenderer;


    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }
    public void TargetHit()
   {
      
        EventManager._EventManInstance.BonusHitEvent(bonusAmount);
        spriteRenderer.enabled = false;
        transform.GetChild(0).gameObject.SetActive(true);
        GameManager._GameManInstance.audioMan.PlaySound("BottleShatter");
        GameManager._GameManInstance.bottlesHit++;
        Destroy(gameObject,1);
   } 
}

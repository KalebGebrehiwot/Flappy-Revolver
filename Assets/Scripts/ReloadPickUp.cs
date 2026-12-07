using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReloadPickUp : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            collision.GetComponent<PlayerControlls>().ammo = 6;
            GameManager._GameManInstance.audioMan.PlaySound("ReloadSound");
            EventManager._EventManInstance.ReloadEvent(1);
            UIManager.instance.UpdateBulletUI();
            Debug.Log("Reload");
            Destroy(gameObject);
        }
    }
}

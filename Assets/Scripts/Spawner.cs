using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [SerializeField] GameObject[] spawnables;
    [SerializeField] GameObject bonusTarget, flappyBird;
    [SerializeField] float startDistBetweenSpawns;

    private float distBetweenSpawns;
    private float prevSpawnPos;
    private float currTime;
    private bool okToDestroyObj = true;
    private void Start()
    {
        distBetweenSpawns = startDistBetweenSpawns;
        prevSpawnPos = 35;
    }
    private void Update()
    {
        if(GameManager._GameManInstance.playerTransform.position.x > prevSpawnPos - distBetweenSpawns * 2)
        {
            SpawnObj(prevSpawnPos + distBetweenSpawns);
            prevSpawnPos += distBetweenSpawns;

            int randInt = Random.Range(0, 101);
            if(randInt > 40)
            {
                SpawnBonusObj(prevSpawnPos + distBetweenSpawns/2); 
            }
        }

        if (distBetweenSpawns > 6f)
        {
            distBetweenSpawns = startDistBetweenSpawns * (-0.0004f * GameManager._GameManInstance.score + 1);
           // Debug.Log(distBetweenSpawns);
        }
        

        if(Time.time - currTime > 5)
        {
            int randInt = Random.Range(0, 101);
            if(randInt > 95)
            {
                Vector3 spawnPos = new Vector3(GameManager._GameManInstance.playerTransform.position.x + 10, 5,75);
                GameObject spawnedBird = Instantiate(flappyBird, spawnPos, Quaternion.identity);
                spawnedBird.GetComponent<FlappyBirdScript>().startPos = GameManager._GameManInstance.playerTransform.position.x + 10;
                Debug.Log(GameManager._GameManInstance.playerTransform.position.x);
               
            }
            currTime = Time.time;
           
        }
    }
    void SpawnObj(float spawnXpos)
    {
       
       GameObject newObj = Instantiate(spawnables[Random.Range(0,spawnables.Length)]);
        newObj.transform.position = new Vector3(spawnXpos, newObj.transform.position.y, 0);

        if(newObj.GetComponent<PillarScript>() != null)
        {


            if (okToDestroyObj)
            {
                int randInt = Random.Range(0, 101);
                if(randInt > 80)
                {
                    newObj.GetComponent<PillarScript>().DestroyReloadPickUp();
                    okToDestroyObj = false;
                }
              
            }
            else
            {
                okToDestroyObj = true;
            }

        }
    }
    void SpawnBonusObj(float spawnXpos)
    {
        GameObject newObj = Instantiate(bonusTarget);
        newObj.transform.position = new Vector3(spawnXpos, newObj.transform.position.y, 0);
    }
}

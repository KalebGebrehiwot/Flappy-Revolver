using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RowPrefab : MonoBehaviour
{
 
    public void SetUpRowData(int rank,string pName,int score, bool _highlight)
    {
        transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = rank + ". ";
        if(pName != null)
        {
           transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = pName;
          
        }
        else
        {
           transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = "No-Name";
        }
        
        transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = score.ToString();


        if (_highlight)
        {
            transform.GetChild(0).GetComponent<TextMeshProUGUI>().color = Color.cyan;
            transform.GetChild(1).GetComponent<TextMeshProUGUI>().color = Color.cyan;
            transform.GetChild(2).GetComponent<TextMeshProUGUI>().color = Color.cyan;
        }
        else
        {
            transform.GetChild(0).GetComponent<TextMeshProUGUI>().color = Color.white;
            transform.GetChild(1).GetComponent<TextMeshProUGUI>().color = Color.white;
            transform.GetChild(2).GetComponent<TextMeshProUGUI>().color = Color.white;
        }
    }
    
}

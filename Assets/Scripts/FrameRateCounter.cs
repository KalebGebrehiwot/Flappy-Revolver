using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FrameRateCounter : MonoBehaviour
{
    [SerializeField] float interval = 1;
    private float currTime;
    private float frames;
    private TextMeshProUGUI textField;
    private void Start()
    {
        textField = GetComponent<TextMeshProUGUI>();
    }
    private void Update()
    {
        frames++;
        if(Time.time - currTime >= interval)
        {
            int frameRate = Mathf.RoundToInt(frames / interval);
            textField.text = frameRate.ToString();
            frames = 0;
            currTime = Time.time;
        }
        
    }
}

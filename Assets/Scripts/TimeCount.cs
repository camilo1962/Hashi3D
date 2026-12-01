using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;

public class TimeCount : MonoBehaviour
{
    private int seconds, minutes, hours, recordSeconds, recordMinutes, recordHours;

    public Text TimeCounter, TimeRecord;

    // Start is called before the first frame update
    void Start()
    {
        seconds = 0;
        minutes = 0;
        hours = 0;

        int difficulty = PlayerPrefs.GetInt("dificulty");
        int size = PlayerPrefs.GetInt("dimensionX");
        var records = Hashi3DRecords.GetTimes(difficulty, size);
        TimeRecord.text = records.Count > 0 ? Hashi3DRecords.Format(records[0]) : "--:--:--";

        StartCoroutine(waitForStart());
    }

    IEnumerator waitForStart()
    {
        yield return new WaitForSeconds(0.5f);
        var generator = FindObjectOfType<Generator>();
        while (generator != null && !generator.IsBoardReady) yield return null;
        StartCoroutine(countTime());
    }
    IEnumerator countTime()
    {
        while (true)
        {
            yield return new WaitForSeconds(1);
            increaseTime();
            updateTimeCounter();
        }
    }

    private void updateTimeCounter()
    {
        TimeCounter.text = hours.ToString("D2") + ":" + minutes.ToString("D2") + ":" + seconds.ToString("D2");
    }

    private void increaseTime()
    {
        if (seconds < 59)
        {
            seconds++;
        }
        else
        {
            seconds = 0;
            if (minutes < 59)
            {
                minutes++;
            }
            else
            {
                minutes = 0;
                if (hours < 59)
                {
                    hours++;
                }
            }
        }
    }

    public int getTimeInSeconds()
    {
        return (hours * 3600 + minutes * 60 + seconds);
    }

    public void convertRecordTime(int time)
    {
        if (time == 0)
        {
            recordHours = 59;
            recordMinutes = 59;
            recordSeconds = 59;
        }
        else
        {
            recordHours = time / 3600;

            time -= recordHours * 3600;

            recordMinutes = time / 60;

            time -= recordMinutes * 60;

            recordSeconds = time;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class updateYearListScript : MonoBehaviour, ITickable
{
    public TMP_Dropdown yearList;
    public ClockScript clock;
    public int currentYear=0;
    public void nextTurn(int month, int year)
    {
        currentYear = year;
        //if(month == 1)
        //{
        //    yearList.options.Insert(0,new TMP_Dropdown.OptionData(year.ToString()));
        //}
    }
    public void updateYearList()
    {
        currentYear = clock.getYear();
        var options = new List<TMP_Dropdown.OptionData>();
        for (int i = currentYear; i > 0; i--)
            options.Add(new TMP_Dropdown.OptionData(i.ToString()));
        yearList.ClearOptions();
        yearList.AddOptions(options);
    }
}

using UnityEngine;
using UnityEngine.UI;


public class PlayerGenderSelect : MonoBehaviour
{
    public playerDataClass playerData;

    public Button maleButton;
    public Button femaleButton;


    public void selectMale()
    {
        playerData.data.player_gender = "M";
        GenderColorApplier.SetGender(true);
    }
    public void selectFemale()
    {
        playerData.data.player_gender = "F";
        GenderColorApplier.SetGender(false);
    }
}
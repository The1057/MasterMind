
using TMPro;
using UnityEngine;

public class StoreNameUI : MonoBehaviour
{
    public TMP_Text storeNameText;

    private playerDataClass playerData;

    private void Start()
    {
        UpdateStoreName();
    }

    public void UpdateStoreName()
    {
        if (storeNameText == null)
            return;

        if (playerData == null)
            playerData = FindObjectOfType<playerDataClass>();

        if (playerData == null || playerData.data == null)
        {
            Debug.LogError("StoreNameUI: PlayerData не найден!");
            return;
        }

        biz_niche niche = playerData.data.first_niche;

        switch (niche)
        {
            case biz_niche.breadShop:
                storeNameText.text = "Магазин электроники";
                break;

            case biz_niche.bookShop:
                storeNameText.text = "Книжный магазин";
                break;

            case biz_niche.clothShop:
                storeNameText.text = "Магазин одежды";
                break;

            default:
                storeNameText.text = "Магазин не выбран";
                break;
        }

        Debug.Log("Выбранный тип магазина: " + niche);
        Debug.Log("Название магазина: " + storeNameText.text);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
public class sequentialCardSpawnScript : MonoBehaviour
{
    public List<GameObject> spawnCards;
    public cardContainerScript thisCardContainer;
    public cardContainerScript table;
    public GameObject lastCard;

    public void spawnAtTable()
    {
        if (spawnCards.Count == 0) return;              // карточки кончились
        if (table.transform.childCount != 0) return;    // на столе уже что-то лежит

        lastCard = Instantiate(spawnCards[0], table.transform);
        spawnCards.RemoveAt(0);
    }
}

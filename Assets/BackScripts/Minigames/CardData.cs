using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "SortingGame/Card Data")]
public class CardData : ScriptableObject
{
    [TextArea(2, 5)] public string statement;
    public int correctSlotId;               // ID слота, куда она должна лечь
    //[TextArea(2, 4)] public string explanation;
}
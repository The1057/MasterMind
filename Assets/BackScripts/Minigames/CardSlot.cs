using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CardSlot : MonoBehaviour
{
    public int SlotId;

    [HideInInspector] public SortableCard currentCard;

    private Outline outline;
    private Color originalColor;

    void Awake()
    {
        outline = GetComponent<Outline>();
        if (outline != null)
            originalColor = outline.effectColor;
    }

    public void AssignCard(SortableCard card, bool animate)
    {
        currentCard = card;
        if (card != null)
            card.MoveToSlot(this, animate);
    }

    public void Clear()
    {
        currentCard = null;
    }

    public void HighlightError()
    {
        if (outline != null)
            StartCoroutine(Flash(Color.red));
    }

    public void HighlightCorrect()
    {
        if (outline != null)
            StartCoroutine(Flash(Color.green));
    }

    public void ResetHighlight()
    {
        if (outline != null)
            outline.effectColor = originalColor;
    }

    IEnumerator Flash(Color color)
    {
        Color target = new Color(color.r, color.g, color.b, 0.65f);
        float duration = 0.22f;
        float t = 0f;

        while (t < duration)
        {
            outline.effectColor = Color.Lerp(originalColor, target, t / duration);
            t += Time.deltaTime;
            yield return null;
        }
        outline.effectColor = target;
    }
}
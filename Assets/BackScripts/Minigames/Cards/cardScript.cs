using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class cardScript : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    public cardContainerScript container;
    public Transform parentAfterDrag;
    public Image image;
    Vector2 originalSize;
    Vector3 originalScale;
    private Canvas parentCanvas;

    [Tooltip("ѕравильна€ ли карта, дл€ любой миниигры")]
    public bool isCorrect;
    [Tooltip("ѕримечание дл€ карты, дл€ любой миниигры")]
    public string note;

    public void Start()
    {
        parentCanvas = GetComponentInParent<Canvas>();
        originalSize = GetComponent<RectTransform>().sizeDelta;
        originalScale = transform.localScale;
        container = GetComponentInParent<cardContainerScript>();
        if (container != null)
            container.containedCard = this;
    }

    public virtual void OnBeginDrag(PointerEventData eventData)
    {
        image.raycastTarget = false;
        GetComponent<RectTransform>().sizeDelta = originalSize;

        var text = GetComponentInChildren<TextMeshProUGUI>();
        if (text != null) text.enabled = false;

        parentAfterDrag = transform.parent;
        var originalContainer = parentAfterDrag.GetComponent<cardContainerScript>();
        if (originalContainer != null)
            originalContainer.ResetHighlight();

        transform.SetParent(parentCanvas.transform);
        transform.SetAsLastSibling();
        transform.localScale = originalScale * 1.2f;
        image.color = new Color(1, 1, 1, 0.8f);
    }

    public virtual void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;
    }

    public virtual void OnEndDrag(PointerEventData eventData)
    {
        if (container != null) container.containedCard = null;

        transform.SetParent(parentAfterDrag);
        container = parentAfterDrag.GetComponent<cardContainerScript>();
        if (container != null) container.containedCard = this;

        transform.localScale = originalScale;
        image.raycastTarget = true;
        image.color = Color.white;

        var text = GetComponentInChildren<TextMeshProUGUI>();
        if (text != null)
            text.enabled = container == null || !container.disableTextOnDrop;
    }
}
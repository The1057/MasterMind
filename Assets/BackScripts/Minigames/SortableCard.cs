using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class SortableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public CardData data;

    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;
    private CardSortingGame manager;

    private CardSlot homeSlot;          // слот, в котором карточка "живёт" сейчас
    private CardSlot dragStartSlot;     // слот, с которого начали тащить
    private CardSlot currentHovered;    // слот, над которым сейчас находимся

    private bool isDragging;
    private bool canDrag = true;
    private Coroutine moveRoutine;

    // Временный свап: кто куда улетел во время драга
    private SortableCard swappedCard;
    private CardSlot swappedFromSlot;

    public void Initialize(CardSortingGame game, CardData cardData, CardSlot startSlot)
    {
        manager = game;
        data = cardData;

        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        rootCanvas = GetComponentInParent<Canvas>();

        TMP_Text tmp = GetComponentInChildren<TMP_Text>();
        if (tmp != null) tmp.text = cardData.statement;

        homeSlot = startSlot;
        startSlot.AssignCard(this, false);
    }

    public void SetCanDrag(bool value) => canDrag = value;

    public void MoveToSlot(CardSlot slot, bool animate)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);

        homeSlot = slot;

        if (animate)
            moveRoutine = StartCoroutine(SmoothMove(slot));
        else
            ForcePosition(slot);
    }

    void ForcePosition(CardSlot slot)
    {
        rect.SetParent(slot.transform, false);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    IEnumerator SmoothMove(CardSlot slot)
    {
        // Сохраняем мировые координаты
        Vector3 worldStart = rect.position;

        rect.SetParent(slot.transform, true);

        Vector2 startLocal = rect.anchoredPosition;
        Vector2 endLocal = Vector2.zero;

        float duration = 0.16f;
        float t = 0f;

        while (t < duration)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, t / duration);
            rect.anchoredPosition = Vector2.Lerp(startLocal, endLocal, smooth);
            t += Time.deltaTime;
            yield return null;
        }

        rect.anchoredPosition = Vector2.zero;
        moveRoutine = null;
    }

    // ========== DRAG ==========

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!canDrag || manager.IsLocked) return;

        isDragging = true;
        dragStartSlot = homeSlot;
        currentHovered = null;
        swappedCard = null;
        swappedFromSlot = null;

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.9f;

        // Поднимаем над всеми
        rect.SetParent(rootCanvas.transform, true);
        rect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        float scale = rootCanvas.scaleFactor;
        rect.anchoredPosition += eventData.delta / scale;

        CardSlot under = GetSlotUnderPointer(eventData);

        // Если слот изменился
        if (under != currentHovered)
        {
            // Откатываем предыдущий временный свап
            UndoTemporarySwap();

            currentHovered = under;

            // Делаем новый временный свап
            if (currentHovered != null && currentHovered != dragStartSlot && currentHovered.currentCard != null)
            {
                DoTemporarySwap(currentHovered);
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        CardSlot under = GetSlotUnderPointer(eventData);

        if (under != null)
        {
            // Фиксируем текущее состояние (уже сделан временный свап)
            CommitSwap(under);
        }
        else
        {
            // Отпустили мимо — откатываем всё
            UndoTemporarySwap();
            MoveToSlot(dragStartSlot, true);
            dragStartSlot.AssignCard(this, false);
        }

        // Чистим
        currentHovered = null;
        dragStartSlot = null;
        swappedCard = null;
        swappedFromSlot = null;
    }

    // ========== SWAP LOGIC ==========

    void DoTemporarySwap(CardSlot targetSlot)
    {
        swappedCard = targetSlot.currentCard;
        swappedFromSlot = targetSlot;

        // Карточка из target улетает на место, откуда мы начали
        swappedCard.MoveToSlot(dragStartSlot, true);
        dragStartSlot.AssignCard(swappedCard, false);

        // Текущий слот временно свободен (мы над ним)
        targetSlot.Clear();
    }

    void UndoTemporarySwap()
    {
        if (swappedCard == null) return;

        // Возвращаем swappedCard обратно
        swappedCard.MoveToSlot(swappedFromSlot, true);
        swappedFromSlot.AssignCard(swappedCard, false);

        // dragStartSlot снова свободен (мы его покинули)
        dragStartSlot.Clear();

        swappedCard = null;
        swappedFromSlot = null;
    }

    void CommitSwap(CardSlot finalSlot)
    {
        // На момент EndDrag временный свап уже сделан (если был)
        // Просто закрепляем себя в finalSlot

        if (finalSlot.currentCard != null && finalSlot.currentCard != this)
        {
            // На всякий случай
            UndoTemporarySwap();
        }

        finalSlot.AssignCard(this, true);

        // Если мы вернулись в свой старый слот — ничего дополнительно не нужно
        if (finalSlot != dragStartSlot && dragStartSlot.currentCard == null)
        {
            // уже всё ок благодаря временному свапу
        }
    }

    CardSlot GetSlotUnderPointer(PointerEventData eventData)
    {
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var r in results)
        {
            CardSlot slot = r.gameObject.GetComponent<CardSlot>();
            if (slot != null) return slot;
        }
        return null;
    }
}
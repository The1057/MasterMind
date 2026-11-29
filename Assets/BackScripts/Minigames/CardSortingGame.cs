using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

[System.Serializable]
public class SortingRound
{
    public string roundName = "Раунд";
    public List<CardData> cards = new List<CardData>();   // должно быть столько же, сколько слотов
}

public class CardSortingGame : MonoBehaviour
{
    [Header("Prefabs & References")]
    public GameObject cardPrefab;
    public List<CardSlot> slots;                    // все слоты сцены (порядок важен по SlotId)

    [Header("UI")]
    public Button checkButton;
    public Button continueButton;
    //public GameObject explanationPanel;
    //public TMP_Text explanationText;
    public Canvas gameCanvas;
    public Canvas resultCanvas;
    public TMP_Text resultText;
    public Button restartButton;

    [Header("Результат")]
    public int winThreshold = 2;
    [TextArea] public string winMessage = "Отлично! Ты победил!";
    [TextArea] public string loseMessage = "Не хватило правильных ответов. Попробуй ещё раз!";

    [Header("События")]
    public UnityEvent onWin;
    public UnityEvent onLose;
    public UnityEvent onFirstWin;

    [Header("Раунды")]
    public List<SortingRound> rounds = new List<SortingRound>();

    // runtime
    private int currentRound;
    private bool currentRoundHadError;
    private int correctRoundsCount;
    private bool isLocked;
    private bool gameEnded;
    private List<SortableCard> activeCards = new List<SortableCard>();

    private const string FirstWinKey = "CardSorting_FirstWin";

    public bool IsLocked => isLocked;

    void Start()
    {
        checkButton.onClick.AddListener(OnCheck);
        continueButton.onClick.AddListener(OnContinue);
        restartButton.onClick.AddListener(StartNewGame);

        continueButton.gameObject.SetActive(false);
        //explanationPanel.SetActive(false);

        StartNewGame();
    }

    public void StartNewGame()
    {
        // Чистим старые карточки
        ClearAllCards();

        correctRoundsCount = 0;
        currentRound = 0;
        gameEnded = false;
        isLocked = false;

        gameCanvas.gameObject.SetActive(true);
        resultCanvas.gameObject.SetActive(false);
        //explanationPanel.SetActive(false);
        continueButton.gameObject.SetActive(false);
        checkButton.gameObject.SetActive(true);

        LoadRound(0);
    }

    void LoadRound(int index)
    {
        if (index >= rounds.Count)
        {
            EndGame();
            return;
        }

        currentRound = index;
        isLocked = false;
        currentRoundHadError = false;          //  сбрасываем

        checkButton.gameObject.SetActive(true);
        continueButton.gameObject.SetActive(false);
        //explanationPanel.SetActive(false);

        foreach (var s in slots)
            s.ResetHighlight();

        ClearAllCards();

        SortingRound round = rounds[index];
        int count = Mathf.Min(round.cards.Count, slots.Count);

        List<CardData> shuffled = new List<CardData>(round.cards);
        Shuffle(shuffled);

        activeCards.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject go = Instantiate(cardPrefab, slots[i].transform);
            SortableCard card = go.GetComponent<SortableCard>();
            card.Initialize(this, shuffled[i], slots[i]);
            activeCards.Add(card);
        }
    }

    void OnCheck()
    {
        if (isLocked || gameEnded) return;

        bool allCorrect = true;
        //string explanations = "";

        foreach (var slot in slots)
        {
            slot.ResetHighlight();

            if (slot.currentCard == null)
            {
                allCorrect = false;
                continue;
            }

            bool correct = slot.currentCard.data.correctSlotId == slot.SlotId;

            if (correct)
            {
                slot.HighlightCorrect();
            }
            else
            {
                allCorrect = false;
                slot.HighlightError();
                //explanations += " " + slot.currentCard.data.explanation + "\n\n";
            }
        }

        if (allCorrect)
        {
            // Засчитываем раунд ТОЛЬКО если не было ошибок раньше
            if (!currentRoundHadError)
            {
                correctRoundsCount++;
            }

            isLocked = true;

            foreach (var card in activeCards)
                card.SetCanDrag(false);

            checkButton.gameObject.SetActive(false);
            continueButton.gameObject.SetActive(true);
            //explanationPanel.SetActive(false);
        }
        else
        {
            // Была ошибка — помечаем раунд
            currentRoundHadError = true;

            //explanationText.text = string.IsNullOrEmpty(explanations)
                //? "Есть ошибки. Попробуй ещё раз."
                //: explanations.Trim();
            //explanationPanel.SetActive(true);
        }
    }

    void ClearAllCards()
    {
        foreach (var card in activeCards)
        {
            if (card != null) Destroy(card.gameObject);
        }
        activeCards.Clear();

        foreach (var s in slots)
            s.Clear();
    }

    

    void OnContinue()
    {
        currentRound++;
        LoadRound(currentRound);
    }

    void EndGame()
    {
        gameEnded = true;
        isLocked = true;

        ClearAllCards();

        gameCanvas.gameObject.SetActive(false);
        resultCanvas.gameObject.SetActive(true);

        bool isWin = correctRoundsCount >= winThreshold;
        resultText.text = $"{(isWin ? winMessage : loseMessage)}\nРезультат: {correctRoundsCount}/{rounds.Count}";

        if (isWin)
        {
            onWin?.Invoke();

            if (PlayerPrefs.GetInt(FirstWinKey, 0) == 0)
            {
                PlayerPrefs.SetInt(FirstWinKey, 1);
                PlayerPrefs.Save();
                onFirstWin?.Invoke();
            }
        }
        else
        {
            onLose?.Invoke();
        }
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using System.Linq;
using TMPro;

public class DocumentPacketMinigame : MonoBehaviour
{
    public GameObject TipPrefab;
    public Canvas uiCanvas;

    [Header("Логика")]
    public sequentialCardSpawnScript spawner;
    public List<cardContainerScript> correctContainers;
    public List<cardContainerScript> incorrectContainers;
    [Tooltip("Если включено, первая же ошибочная сдача сразу заканчивает игру поражением")]
    public bool endOnFirstMistake = false;

    [Header("Экраны")]
    public GameObject gameplayCanvas;
    [FormerlySerializedAs("successCanvas")]   // чтобы не слетела ссылка в инспекторе
    public GameObject resultCanvas;
    public TMP_Text resultText;
    [TextArea] public string winMessage = "Пакет документов собран верно!";
    [TextArea] public string loseMessage = "Были ошибки. Попробуй ещё раз.";
    public GameObject winGraphic;    // необязательно: картинка/объект победы
    public GameObject loseGraphic;   // необязательно: картинка/объект поражения

    [Header("Состояние (только для просмотра)")]
    public bool fullyCorrect = true;
    public List<cardContainerScript> incorrectlyPlaced = new();

    int correctCardAmount;
    bool hadMistake;
    List<GameObject> originalCards;

    void Awake()
    {
        // Запоминаем исходный набор карточек, потому что spawnAtTable() вырезает их из списка
        originalCards = new List<GameObject>(spawner.spawnCards);

        correctCardAmount = originalCards.Count(c => c.GetComponent<cardScript>().isCorrect);
    }

    public void submit()
    {
        if (spawner.spawnCards.Count > 0) return;              // ещё не все карточки выданы
        if (spawner.table.containedCard != null) return;       // одна лежит на столе, не разложена

        incorrectlyPlaced.Clear();

        foreach (var c in correctContainers)
            if (c.containedCard != null && !c.containedCard.isCorrect)
                incorrectlyPlaced.Add(c);

        foreach (var c in incorrectContainers)
            if (c.containedCard != null && c.containedCard.isCorrect)
                incorrectlyPlaced.Add(c);

        // Правильную карточку могли выбросить в мусорку: тогда в "правильных"
        // ячейках их окажется меньше, чем должно быть
        int correctPlaced = correctContainers.Count(c => c.containedCard != null && c.containedCard.isCorrect);

        fullyCorrect = incorrectlyPlaced.Count == 0 && correctPlaced == correctCardAmount;

        foreach (var c in incorrectlyPlaced)
            c.MarkAsIncorrect(true);

        if (!fullyCorrect)
        {
            hadMistake = true;
            if (!endOnFirstMistake) return;   // даём исправить
        }

        ShowResult(!hadMistake);
    }

    void ShowResult(bool win)
    {
        gameplayCanvas.SetActive(false);
        resultCanvas.SetActive(true);

        if (resultText != null)
            resultText.text = win ? winMessage : loseMessage;
        if (winGraphic != null) winGraphic.SetActive(win);
        if (loseGraphic != null) loseGraphic.SetActive(!win);
    }

    // Повесь на кнопку "Начать заново"
    public void Restart()
    {
        // 1. Удаляем все карточки (в том числе те, что лежат в ячейках и на столе)
        foreach (var card in gameplayCanvas.GetComponentsInChildren<cardScript>(true))
        {
            card.transform.SetParent(null);   // чтобы childCount у стола обнулился сразу, а не в конце кадра
            Destroy(card.gameObject);
        }

        // 2. Очищаем ячейки и подсветку
        foreach (var c in gameplayCanvas.GetComponentsInChildren<cardContainerScript>(true))
        {
            c.containedCard = null;
            c.ResetHighlight();
        }

        // 3. Возвращаем список карточек
        spawner.spawnCards.Clear();
        spawner.spawnCards.AddRange(originalCards);
        spawner.lastCard = null;

        // 4. Сбрасываем состояние
        incorrectlyPlaced.Clear();
        fullyCorrect = true;
        hadMistake = false;

        // 5. Переключаем экраны
        resultCanvas.SetActive(false);
        gameplayCanvas.SetActive(true);
    }
}
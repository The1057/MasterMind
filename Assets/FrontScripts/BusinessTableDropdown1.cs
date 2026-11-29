using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class TaskManager23 : MonoBehaviour, ISaveLoadable
{
    [Header("Тестирование")]
    public bool debugLogs = true;
    public static TaskManager23 Instance;

    public GameObject but1etap;
    public GameObject but2etap;
    public GameObject but3etap;
    private int currentEtap = 0;

    [Header("Настройки префаба")]
    public GameObject subtaskPrefab;
    public string checkmarkObjectName = "Checkmark";

    [Header("Настройки")]
    public float expandDuration = 1.35f;
    public float childHeight = 50f;
    public float spacing = 4f;
    public float paddingTop = 8f;
    public float paddingBottom = 8f;

    [Header("Спрайты")]
    public Sprite completedSprite;
    public Sprite uncompletedSprite;
    public Sprite lockedOverlaySprite;
    public Sprite collapsedTaskSprite;    // Спрайт для свернутой задачи
    public Sprite expandedTaskSprite;     // Спрайт для раскрытой задачи

    [Header("Прогресс-бар (заполняющий элемент)")]
    public Image progressFillImage; // Дочерний Image, который будет "заполняться"

    [Header("Список задач")]
    public List<TaskData> tasks = new List<TaskData>();
    public TextMeshProUGUI progressText;
    private int currentTaskIndex = 0;
    private int expandedTaskIndex = -1;

    [System.Serializable]
    public class SubtaskData
    {
        public string description;
        public Button navigationButton;
        public List<Button> completionButtons;
        [HideInInspector] public bool isCompleted = false;
        [HideInInspector] public Image autoCheckmark;
        [HideInInspector] public GameObject instantiatedUI;
    }

    [System.Serializable]
    public class TaskData
    {
        public Button headerButton;
        public List<SubtaskData> subtasks;
        public Image lockedOverlayImage;
        [HideInInspector] public Image headerButtonImage;
        [HideInInspector] public bool isExpanded = false;
        [HideInInspector] public RectTransform headerRect;
        [HideInInspector] public float originalHeight;
    }
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Выполнить подзадачу по индексам, из любой сцены
    public static void CompleteSubtaskGlobal(int taskIndex, int subtaskIndex)
    {
        // Менеджер задач жив (мы в сцене с задачами)
        if (Instance != null)
        {
            if (taskIndex < Instance.tasks.Count && subtaskIndex < Instance.tasks[taskIndex].subtasks.Count)
                Instance.CompleteSubtask(Instance.tasks[taskIndex].subtasks[subtaskIndex]);
            return;
        }

        // Другая сцена: читаем данные
        bool hasManager = saveLoadManager.instance != null; // Unity-проверка, ловит и уничтоженный объект
        string path = Path.Combine(Application.persistentDataPath, "save.json");
        saveData data;

        if (hasManager)
            data = saveLoadManager.instance.loadData(); // заодно обновляет кэш менеджера
        else
            data = File.Exists(path) ? JsonUtility.FromJson<saveData>(File.ReadAllText(path)) : null;

        if (data == null) data = new saveData();

        TaskSaveData ts = data.TasksData.FirstOrDefault(t => t.taskIndex == taskIndex);
        if (ts == null)
        {
            ts = new TaskSaveData();
            ts.taskIndex = taskIndex;
            data.TasksData.Add(ts);
        }

        SubtaskSaveData ss = ts.subtasksData.FirstOrDefault(s => s.subtaskIndex == subtaskIndex);
        if (ss == null)
        {
            ss = new SubtaskSaveData();
            ss.subtaskIndex = subtaskIndex;
            ts.subtasksData.Add(ss);
        }
        ss.isCompleted = true;

        // Пишем
        if (hasManager)
            saveLoadManager.instance.saveData(data);
        else
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
    }
    void Start()
    {
        InitializeTasks();
    }

    void InitializeTasks()
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            TaskData task = tasks[i];
            if (task.headerButton == null) continue;

            task.headerRect = task.headerButton.GetComponent<RectTransform>();
            task.originalHeight = task.headerRect.sizeDelta.y;
            task.headerButtonImage = task.headerButton.GetComponent<Image>();

            int taskIndex = i;
            task.headerButton.onClick.AddListener(() => ToggleExpand(taskIndex));

            foreach (var subtask in task.subtasks)
            {
                if (subtaskPrefab != null)
                {
                    subtask.instantiatedUI = Instantiate(subtaskPrefab, task.headerRect);
                    subtask.instantiatedUI.SetActive(false);

                    // 1. АВТО-ПОИСК ГАЛОЧКИ: ищем объект по имени внутри созданного префаба
                    Transform checkTransform = subtask.instantiatedUI.transform.Find(checkmarkObjectName);
                    if (checkTransform != null)
                        subtask.autoCheckmark = checkTransform.GetComponent<Image>();

                    // 2. Установка текста
                    var txt = subtask.instantiatedUI.GetComponentInChildren<TMP_Text>();
                    if (txt != null) txt.text = subtask.description;

                    // 3. Установка начального спрайта (важно!)
                    if (subtask.autoCheckmark != null)
                        subtask.autoCheckmark.sprite = subtask.isCompleted ? completedSprite : uncompletedSprite;
                }

                // Кнопка навигации (растягиваем как раньше)
                if (subtask.navigationButton != null && subtask.instantiatedUI != null)
                {
                    subtask.navigationButton.transform.SetParent(subtask.instantiatedUI.transform, false);
                    RectTransform navRt = subtask.navigationButton.GetComponent<RectTransform>();
                    navRt.anchorMin = Vector2.zero; navRt.anchorMax = Vector2.one;
                    navRt.offsetMin = Vector2.zero; navRt.offsetMax = Vector2.zero;
                }

                // Подписка кнопок выполнения
                foreach (var compButton in subtask.completionButtons)
                {
                    if (compButton != null)
                        compButton.onClick.AddListener(() => CompleteSubtask(subtask));
                }
            }

            if (task.lockedOverlayImage != null)
            {
                task.lockedOverlayImage.sprite = lockedOverlaySprite;
                task.lockedOverlayImage.gameObject.SetActive(true);
            }
        }
        UpdateTaskState(0);
        UpdateProgressFill();
    }

    void ToggleExpand(int taskIndex)
    {
        if (taskIndex > currentTaskIndex) return;
        StopAllCoroutines();
        if (expandedTaskIndex == taskIndex) { StartCoroutine(Contract(tasks[taskIndex])); expandedTaskIndex = -1; }
        else
        {
            if (expandedTaskIndex != -1) StartCoroutine(Contract(tasks[expandedTaskIndex], () => StartCoroutine(Expand(tasks[taskIndex], taskIndex))));
            else StartCoroutine(Expand(tasks[taskIndex], taskIndex));
        }
    }

    public void CompleteSubtask(SubtaskData subtask)
    {
        if (subtask.isCompleted) return;

        subtask.isCompleted = true;
        if (subtask.autoCheckmark != null)
            subtask.autoCheckmark.sprite = completedSprite;

        TaskData parentTask = tasks.FirstOrDefault(t => t.subtasks.Contains(subtask));
        if (parentTask != null)
        {
            CheckTaskCompletion(parentTask);
            UpdateProgressFill();
        }
    }

    void CheckTaskCompletion(TaskData task)
    {
        if (task.subtasks.All(st => st.isCompleted))
        {
            int idx = tasks.IndexOf(task);
            if (idx + 1 < tasks.Count)
            {
                currentTaskIndex = idx + 1;
                UpdateTaskState(currentTaskIndex);
            }
        }
    }

    void UpdateTaskState(int taskIndex)
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            if (tasks[i].lockedOverlayImage != null)
                tasks[i].lockedOverlayImage.gameObject.SetActive(i > taskIndex);
        }
    }
    void UpdateProgressFill()
    {
        if (progressFillImage == null) return;

        TaskData currentTask = tasks[currentTaskIndex];
        int total = currentTask.subtasks.Count;
        if (total == 0)
        {
            progressFillImage.fillAmount = 0f;
            return;
        }

        int completed = currentTask.subtasks.Count(st => st.isCompleted);
        float progress = (float)completed / total;

        progressFillImage.fillAmount = progress;
        UpdateProgressText();
    }


    public void save(ref saveData saveData)
    {
        saveData.taskEtap = currentEtap;
        saveData.TasksData.Clear();

        for (int i = 0; i < tasks.Count; i++)
        {
            TaskData task = tasks[i];
            TaskSaveData taskSave = new TaskSaveData();
            taskSave.taskIndex = i;
            taskSave.isExpanded = task.isExpanded;

            bool allSubtasksCompleted = true;
            for (int j = 0; j < task.subtasks.Count; j++)
            {
                SubtaskData subtask = task.subtasks[j];
                SubtaskSaveData subtaskSave = new SubtaskSaveData();
                subtaskSave.subtaskIndex = j;
                subtaskSave.isCompleted = subtask.isCompleted;
                taskSave.subtasksData.Add(subtaskSave);

                if (!subtask.isCompleted)
                {
                    allSubtasksCompleted = false;
                }
            }
            taskSave.isCompleted = allSubtasksCompleted;
            saveData.TasksData.Add(taskSave);
        }
    }

    public void load(saveData loadData)
    {
        etap(loadData.taskEtap);
        if (loadData.TasksData.Count == 0) return;

        foreach (var taskSave in loadData.TasksData)
        {
            if (taskSave.taskIndex < tasks.Count)
            {
                TaskData task = tasks[taskSave.taskIndex];

                foreach (var subtaskSave in taskSave.subtasksData)
                {
                    if (subtaskSave.subtaskIndex < task.subtasks.Count)
                    {
                        task.subtasks[subtaskSave.subtaskIndex].isCompleted = subtaskSave.isCompleted;
                    }
                }

                CheckTaskCompletion(task);
            }
        }

        for (int i = 0; i < tasks.Count; i++)
        {
            bool allSubtasksCompleted = tasks[i].subtasks.All(s => s.isCompleted);
            if (!allSubtasksCompleted)
            {
                currentTaskIndex = i;
                break;
            }
            if (i == tasks.Count - 1 && allSubtasksCompleted)
            {
                currentTaskIndex = tasks.Count - 1;
            }
        }

        UpdateTaskState(currentTaskIndex);
        UpdateProgressFill(); // После загрузки обновляем прогресс
    }

    IEnumerator Expand(TaskData task, int taskIndex)
    {
        task.isExpanded = true;
        expandedTaskIndex = taskIndex;
        if (task.headerButtonImage != null && expandedTaskSprite != null) task.headerButtonImage.sprite = expandedTaskSprite;

        float targetHeight = task.originalHeight + paddingTop + paddingBottom + (task.subtasks.Count * childHeight) + ((task.subtasks.Count - 1) * spacing);
        yield return StartCoroutine(AnimateHeight(task.headerRect, task.originalHeight, targetHeight));

        float yPos = -task.originalHeight - paddingTop;
        foreach (var subtask in task.subtasks)
        {
            if (subtask.instantiatedUI == null) continue;

            subtask.instantiatedUI.SetActive(true);
            RectTransform rt = subtask.instantiatedUI.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, childHeight);
            rt.anchoredPosition = new Vector2(0, yPos);

            yPos -= (childHeight + spacing);

            if (subtask.autoCheckmark != null)
                subtask.autoCheckmark.sprite = subtask.isCompleted ? completedSprite : uncompletedSprite;
        }
    }

    IEnumerator Contract(TaskData task, System.Action onComplete = null)
    {
        task.isExpanded = false;
        if (task.headerButtonImage != null && collapsedTaskSprite != null) task.headerButtonImage.sprite = collapsedTaskSprite;
        foreach (var subtask in task.subtasks) if (subtask.instantiatedUI != null) subtask.instantiatedUI.SetActive(false);
        yield return StartCoroutine(AnimateHeight(task.headerRect, task.headerRect.sizeDelta.y, task.originalHeight));
        onComplete?.Invoke();
    }

    IEnumerator AnimateHeight(RectTransform rt, float start, float end)
    {
        float elapsed = 0f;
        while (elapsed < expandDuration)
        {
            elapsed += Time.deltaTime;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, Mathf.Lerp(start, end, Mathf.SmoothStep(0f, 1f, elapsed / expandDuration)));
            yield return null;
        }
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, end);
    }
    public void DebugSkipNextSubtask()
    {
        if (currentTaskIndex >= tasks.Count)
        {
            if (debugLogs) Debug.Log("Все задачи уже выполнены!");
            return;
        }

        TaskData currentTask = tasks[currentTaskIndex];
        SubtaskData nextSubtask = currentTask.subtasks.FirstOrDefault(s => !s.isCompleted);

        if (nextSubtask != null) { CompleteSubtask(nextSubtask); }
    }

    // Метод для полного сброса прогресса
    public void DebugResetAllProgress()
    {
        saveData currentFileState = saveLoadManager.instance.loadData();

        if (currentFileState != null)
        {
            if (currentFileState.TasksData != null)
            {
                currentFileState.TasksData.Clear();
                Debug.Log("<color=yellow>Данные задач в файле очищены.</color>");
            }

            saveLoadManager.instance.saveData(currentFileState);
        }

        // 4. Теперь сбрасываем визуальное состояние в текущей сцене
        currentTaskIndex = 0;
        expandedTaskIndex = -1;

        foreach (var task in tasks)
        {
            task.isExpanded = false;
            if (task.headerRect != null)
                task.headerRect.sizeDelta = new Vector2(task.headerRect.sizeDelta.x, task.originalHeight);

            if (task.headerButtonImage != null && collapsedTaskSprite != null)
                task.headerButtonImage.sprite = collapsedTaskSprite;

            foreach (var subtask in task.subtasks)
            {
                subtask.isCompleted = false;
                if (subtask.autoCheckmark != null && uncompletedSprite != null)
                    subtask.autoCheckmark.sprite = uncompletedSprite;

                if (subtask.instantiatedUI != null)
                    subtask.instantiatedUI.SetActive(false);
            }
        }

        // Обнуляем прогресс-бар и закрытые замочки
        UpdateTaskState(0);
        UpdateProgressFill();

        Debug.Log("<color=green>Прогресс задач сброшен локально и в файле!</color>");
    }
    void UpdateProgressText()
    {
        int completedTasks = 0;
        foreach (var task in tasks)
        {
            if (task.subtasks.Count > 0 && task.subtasks.All(s => s.isCompleted)) { completedTasks++; }
            else { break; }
        }
        progressText.text = $"Прогресс: {completedTasks}/{tasks.Count} задач выполнено";
    }
    public void etap(int ind)
    {
        currentEtap = ind;

        // Скрываем все кнопки задач
        for (int i = 0; i < tasks.Count; i++)
        {
            tasks[i].headerButton.gameObject.SetActive(false);
        }

        // Восстанавливаем полную прозрачность у всех кнопок этапов
        SetOutlineAlpha(but1etap, 1f);
        SetOutlineAlpha(but2etap, 1f);
        SetOutlineAlpha(but3etap, 1f);

        if (ind == 1)
        {
            for (int i = 0; i < 6; i++)
            {
                tasks[i].headerButton.gameObject.SetActive(true);
            }
            SetOutlineAlpha(but1etap, 0.15991f); // половина прозрачности
        }
        else if (ind == 2)
        {
            for (int i = 6; i < 12; i++)
            {
                tasks[i].headerButton.gameObject.SetActive(true);
            }
            SetOutlineAlpha(but2etap, 0.15118f);
        }
        else if (ind == 3)
        {
            for (int i = 12; i < 16; i++)
            {
                tasks[i].headerButton.gameObject.SetActive(true);
            }
            SetOutlineAlpha(but3etap, 0.151627f);
        }
    }

    // Вспомогательный метод
    private void SetOutlineAlpha(GameObject button, float alpha)
    {
        Outline outline = button.GetComponent<Outline>();
        if (outline != null)
        {
            Color color = outline.effectColor;
            color.a = alpha;
            outline.effectColor = color;
        }
    }
}
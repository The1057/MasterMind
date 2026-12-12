using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class CompanyData
{
    public string title;
    //public string sector;
    [TextArea] public string description;
    [TextArea] public string news;
    public float startPrice = 1000f;
    [Tooltip("Изменение за прошлый период для графика: 0.06 = +6%")]
    public float lastChange;
    [Tooltip("Средний ожидаемый рост за день: 0.01 = +1%")]
    public float expectedReturn;
    [Tooltip("Разброс цены за день: 0.02 спокойно, 0.12 бурно")]
    public float volatility;
    [Tooltip("Купон за день (только для облигаций): 0.01 = 1%")]
    public float couponPerDay;
}

public class GameController : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] float startBalance = 5000f;
    [SerializeField] int daysCount = 5;
    [SerializeField] CompanyData[] companies;

    [Header("Панели")]
    [SerializeField] GameObject listPanel;
    [SerializeField] GameObject companyPanel;
    [SerializeField] GameObject resultPanel;

    [Header("Экран списка")]
    [SerializeField] Transform listContainer;
    [SerializeField] Button companyButtonPrefab;
    [SerializeField] TMP_Text balanceText;

    [Header("Экран компании")]
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text dayText;
    //[SerializeField] TMP_Text newsText;
    [SerializeField] TMP_Text descriptionText;
    [SerializeField] TMP_Text priceText;
    [SerializeField] TMP_Text positionText;
    [SerializeField] ChartView chart;
    [SerializeField] Button buyButton;
    [SerializeField] Button sellButton;
    [SerializeField] Button waitButton;
    [SerializeField] Button finishButton;

    [Header("Экран результата")]
    [SerializeField] TMP_Text resultText;
    [SerializeField] Button continueButton;

    [Header("Финальный экран")]
    [SerializeField] GameObject finalPanel;
    [SerializeField] TMP_Text finalText;
    [SerializeField] Slider gauge;
    [SerializeField] TMP_Text gaugeMinText;
    [SerializeField] TMP_Text gaugeMaxText;
    [SerializeField] Button restartButton;

    class CompanyResult { public string title; public float start, end, worst, best; }
    readonly List<CompanyResult> results = new();

    // ---- состояние ----
    float balance;                       // деньги игрока между компаниями
    readonly HashSet<int> played = new();

    CompanyData company;
    List<float> history;                 // цены "до игры" (для графика)
    List<float> prices;                  // цены на каждый из 5 дней
    int day;
    float cash, shares, invested, coupons, startCash;
    readonly List<(int day, bool isBuy, float price)> trades = new();

    void Start()
    {
        balance = startBalance;

        buyButton.onClick.AddListener(Buy);
        sellButton.onClick.AddListener(Sell);
        waitButton.onClick.AddListener(NextDay);
        finishButton.onClick.AddListener(Finish);
        continueButton.onClick.AddListener(OnContinue);
        restartButton.onClick.AddListener(Restart);
        ShowList();
    }
    (float worst, float best) CalcBounds(CompanyData c, List<float> p)
    {
        float worst = 1f, best = 1f;
        float coupon = c.startPrice * c.couponPerDay;
        for (int d = 0; d < p.Count - 1; d++)
        {
            float r = (p[d + 1] + coupon) / p[d];   // во сколько раз вырастут деньги за день в позиции
            best *= Mathf.Max(1f, r);               // идеальный игрок: в позиции только на росте
            worst *= Mathf.Min(1f, r);              // худший игрок: в позиции только на падении
        }
        return (worst, best);
    }
    void OnContinue()
    {
        if (played.Count == companies.Length) ShowFinal();
        else ShowList();
    }

    void ShowFinal()
    {
        listPanel.SetActive(false);
        companyPanel.SetActive(false);
        resultPanel.SetActive(false);
        finalPanel.SetActive(true);

        float minTotal = startBalance, maxTotal = startBalance;
        var sb = new StringBuilder();
        sb.AppendLine("<b>Итоги игры</b>\n");

        foreach (var r in results)
        {
            minTotal *= r.worst;
            maxTotal *= r.best;
            sb.AppendLine($"{r.title}: {r.start:N0} -> {r.end:N0}  ({r.end - r.start:+#,0;-#,0;0})");
        }

        float pct = (balance / startBalance - 1f) * 100f;
        sb.AppendLine();
        sb.AppendLine($"Старт: {startBalance:N0}  ->  Финиш: {balance:N0}  ({pct:+0.0;-0.0}%)");
        finalText.text = sb.ToString();

        gaugeMinText.text = $"Минимум\n{minTotal:N0}";
        gaugeMaxText.text = $"Максимум\n{maxTotal:N0}";
        gauge.minValue = 0f;
        gauge.maxValue = 1f;
        gauge.value = Mathf.InverseLerp(minTotal, maxTotal, balance);
    }

    void Restart()
    {
        played.Clear();
        results.Clear();
        balance = startBalance;
        ShowList();
    }
    // ---------- Экран списка ----------
    void ShowList()
    {
        listPanel.SetActive(true);
        companyPanel.SetActive(false);
        resultPanel.SetActive(false);
        finalPanel.SetActive(false);

        foreach (Transform child in listContainer) Destroy(child.gameObject);

        for (int i = 0; i < companies.Length; i++)
        {
            int index = i;
            var c = companies[i];
            var btn = Instantiate(companyButtonPrefab, listContainer);
            btn.GetComponentInChildren<TMP_Text>().text = $"{c.title}";
            btn.interactable = !played.Contains(i);
            btn.onClick.AddListener(() => StartCompany(index));
        }

        balanceText.text = $"Баланс: {balance:N0}";
        if (played.Count == companies.Length)
        {
            float pct = (balance / startBalance - 1f) * 100f;
            balanceText.text += $"\nИгра окончена! Итог: {pct:+0.0;-0.0}% к стартовым {startBalance:N0}";
        }
    }

    // ---------- Начало игры с компанией ----------
    void StartCompany(int index)
    {
        company = companies[index];
        played.Add(index);

        startCash = cash = balance;
        shares = invested = coupons = 0f;
        day = 0;
        trades.Clear();

        history = GenerateHistory(company);
        prices = GeneratePrices(company);

        titleText.text = $"{company.title}";
        //newsText.text = "Новость: " + company.news;
        descriptionText.text = company.description;

        listPanel.SetActive(false);
        companyPanel.SetActive(true);
        resultPanel.SetActive(false);
        finalPanel.SetActive(false);

        Refresh();
    }

    // ---------- Обновление экрана компании ----------
    void Refresh()
    {
        float price = prices[day];
        bool last = day == daysCount - 1;
        float prev = day > 0 ? prices[day - 1] : history.Last();
        float change = (price / prev - 1f) * 100f;

        dayText.text = $"День {day + 1} из {daysCount}";
        priceText.text = $"Цена: {price:N2} ({change:+0.0;-0.0}%)";

        if (shares > 0f)
        {
            float value = shares * price;
            float pl = value - invested;
            positionText.text = $"В позиции: {shares:0.##} шт.\nСтоимость: {value:N0}\nРезультат: {pl:+#,0;-#,0;0}";
            if (coupons > 0f) positionText.text += $"\nКупоны получено: {coupons:N0}";
        }
        else
        {
            positionText.text = $"Свободные деньги: {cash:N0}";
        }

        buyButton.gameObject.SetActive(!last && shares <= 0f);
        sellButton.gameObject.SetActive(!last && shares > 0f);
        waitButton.gameObject.SetActive(!last);
        finishButton.gameObject.SetActive(last);
        finishButton.GetComponentInChildren<TMP_Text>().text =
            shares > 0f ? "Продать и посмотреть результат" : "Посмотреть результат";

        chart.Draw(history.Concat(prices.Take(day + 1)).ToList());
    }

    // ---------- Действия игрока ----------
    void Buy()
    {
        float price = prices[day];
        shares = cash / price;           // на все деньги
        invested = cash;
        cash = 0f;
        trades.Add((day, true, price));
        NextDay();
    }

    void Sell()
    {
        DoSell();
        NextDay();
    }

    void DoSell()
    {
        float price = prices[day];
        cash += shares * price;
        shares = 0f;
        trades.Add((day, false, price));
    }

    void NextDay()
    {
        day++;
        if (shares > 0f && company.couponPerDay > 0f)
        {
            float coupon = shares * company.startPrice * company.couponPerDay;
            cash += coupon;
            coupons += coupon;
        }
        Refresh();
    }

    public void Finish()
    {
        if (shares > 0f) DoSell();
        ShowResult();
    }

    // ---------- Результат и статистика ----------
    void ShowResult()
    {
        balance = cash;
        var bounds = CalcBounds(company, prices);
        results.Add(new CompanyResult
        {
            title = company.title,
            start = startCash,
            end = cash,
            worst = bounds.worst,
            best = bounds.best
        });
        companyPanel.SetActive(false);
        resultPanel.SetActive(true);

        float profit = cash - startCash;
        float pct = (cash / startCash - 1f) * 100f;

        // если бы купили в 1-й день и держали до конца
        float holdResult = startCash * prices.Last() / prices[0];

        float best = startCash * bounds.best;

        int soldEarly = trades.Count(t => !t.isBuy && prices.Skip(t.day + 1).Any(p => p > t.price));
        int boughtBeforeDrop = trades.Count(t => t.isBuy && t.day + 1 < prices.Count && prices[t.day + 1] < t.price);

        var sb = new StringBuilder();
        sb.AppendLine($"<b>{company.title}: итоги</b>\n");
        sb.AppendLine($"Было: {startCash:N0}  ->  Стало: {cash:N0}");
        sb.AppendLine($"Результат: {profit:+#,0;-#,0;0} ({pct:+0.0;-0.0}%)");
        if (coupons > 0f) sb.AppendLine($"Из них купоны: {coupons:N0}");
        sb.AppendLine();
        sb.AppendLine($"Если бы купили в 1-й день и держали: {holdResult:N0}");
        sb.AppendLine($"Лучший возможный результат: {best:N0}");
        sb.AppendLine();

        if (trades.Count == 0)
            sb.AppendLine("Вы не покупали актив: деньги просто пролежали без дохода.");
        if (soldEarly > 0)
            sb.AppendLine($"Продали, а потом цена выросла: {soldEarly} раз(а).");
        if (boughtBeforeDrop > 0)
            sb.AppendLine($"Купили прямо перед падением цены: {boughtBeforeDrop} раз(а).");

        sb.AppendLine();
        if (company.volatility >= 0.1f)
            sb.AppendLine("У этой компании высокая волатильность: цена сильно скачет, и результат мог быть совсем другим. Чем больше возможный доход, тем выше риск.");
        else if (company.couponPerDay > 0f)
            sb.AppendLine("Облигации обычно колеблются слабо, а купоны дают стабильный доход, пока вы держите бумагу.");
        else
            sb.AppendLine("Спокойная компания: цена меняется плавно, но и резкого роста ждать не стоит.");

        resultText.text = sb.ToString();
        bool allDone = played.Count == companies.Length;
        continueButton.GetComponentInChildren<TMP_Text>().text =
            allDone ? "Общие итоги" : "К списку компаний";
    }

    // ---------- Генерация цен ----------
    List<float> GenerateHistory(CompanyData c)
    {
        var h = new List<float>();
        float first = c.startPrice / (1f + c.lastChange);
        for (int i = 0; i < 5; i++)
        {
            float p = Mathf.Lerp(first, c.startPrice, i / 5f);
            p *= 1f + Gaussian() * c.volatility * 0.3f;
            h.Add(p);
        }
        return h;
    }

    List<float> GeneratePrices(CompanyData c)
    {
        var p = new List<float> { c.startPrice };
        for (int i = 1; i < daysCount; i++)
        {
            float ch = Mathf.Clamp(c.expectedReturn + Gaussian() * c.volatility, -0.5f, 0.5f);
            p.Add(Mathf.Round(p[i - 1] * (1f + ch) * 100f) / 100f);
        }
        return p;
    }

    static float Gaussian()   // нормальное распределение (Box-Muller)
    {
        float u1 = 1f - UnityEngine.Random.value;
        float u2 = 1f - UnityEngine.Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
    }
}
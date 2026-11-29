using UnityEngine;
using UnityEngine.UI;

public class GenderColorApplier : MonoBehaviour, ISaveLoadable
{
    // static: живёт между сценами, пока игра запущена
    static bool hasColors;
    static Color outlineColor;
    static Color mainColor;

    // Цвета подставьте свои
    static readonly Color maleOutline = new Color32(184, 201, 255, 255);
    static readonly Color maleMain = new Color32(23, 23, 46, 255);
    static readonly Color femaleOutline = new Color32(254, 136, 238, 255);
    static readonly Color femaleMain = new Color32(57, 23, 46, 255);

    // Вызвать ОДИН раз в месте выбора пола
    public static void SetGender(bool isMale)
    {
        outlineColor = isMale ? maleOutline : femaleOutline;
        mainColor = isMale ? maleMain : femaleMain;
        hasColors = true;

        ApplyToScene();

        // чтобы цвета сразу попали в файл
        if (saveLoadManager.instance != null)
            saveLoadManager.instance.saveGame();
    }

    void Start()
    {
        // новая сцена: красим тем, что запомнили в этой сессии
        if (hasColors) ApplyToScene();
    }

    // ---- ISaveLoadable ----
    public void save(ref saveData data)
    {
        if (!hasColors) return;
        data.colorBossData = new colorData
        {
            lightColor = outlineColor,
            darkColor = mainColor
        };
    }

    public void load(saveData data)
    {
        // пол ещё не выбран: не трогаем, иначе покрасим дефолтными цветами
        if (string.IsNullOrEmpty(data.PlayerData.player_gender)) return;

        outlineColor = data.colorBossData.lightColor;
        mainColor = data.colorBossData.darkColor;
        hasColors = true;
        ApplyToScene();
    }

    // ---- покраска ----
    static void ApplyToScene()
    {
        var outlines = FindObjectsByType<Outline>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var o in outlines)
        {
            var c = o.effectColor;
            var g = o.GetComponent<Graphic>();

            bool isWhite = c.r >= 0.99f && c.g >= 0.99f && c.b >= 0.99f && c.a > 0.01f;
            bool isTransparent = c.a <= 0.01f;

            if (isWhite)
            {
                // белая обводка: красим и обводку, и основной цвет
                o.effectColor = outlineColor;
                if (g != null) g.color = mainColor;
            }
            else if (isTransparent)
            {
                // обводки нет: красим только основной цвет
                if (g != null) g.color = outlineColor;
            }
        }
    }
}

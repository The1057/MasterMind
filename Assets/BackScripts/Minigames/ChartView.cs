using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class ChartView : MonoBehaviour
{
    [SerializeField] RectTransform barPrefab;
    [SerializeField] Color upColor = new Color(0.2f, 0.75f, 0.35f);
    [SerializeField] Color downColor = new Color(0.9f, 0.3f, 0.3f);

    public void Draw(List<float> values)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            c.SetParent(null);
            Destroy(c.gameObject);
        }

        float height = ((RectTransform)transform).rect.height;
        float min = values.Min(), max = values.Max();

        for (int i = 0; i < values.Count; i++)
        {
            var bar = Instantiate(barPrefab, transform);
            float t = Mathf.Approximately(min, max) ? 0.5f : Mathf.InverseLerp(min, max, values[i]);
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, Mathf.Lerp(0.2f * height, height, t));

            bool up = i == 0 || values[i] >= values[i - 1];
            bar.GetComponent<Image>().color = up ? upColor : downColor;
        }
    }
}
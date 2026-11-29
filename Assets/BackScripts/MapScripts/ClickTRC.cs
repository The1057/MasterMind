using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ClickTRC : MonoBehaviour
{
    [SerializeField] private GameObject Minis;
    [SerializeField] private GameObject first;
    [SerializeField] private float dragTolerancePixels = 5f;

    private Vector3 pressScreenPos;
    private bool isPressing = false;

    private void OnMouseDown()
    {
        // Если клик попал в UI — игнорируем
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        isPressing = true;
        pressScreenPos = Input.mousePosition;
    }

    private void OnMouseUp()
    {
        if (!isPressing) return;

        // Ещё раз проверяем на всякий случай
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            isPressing = false;
            return;
        }

        isPressing = false;

        if (Vector3.Distance(pressScreenPos, Input.mousePosition) <= dragTolerancePixels)
            OnClick();
    }
    public void ClickF()
    {
        first.SetActive(false);
    }
    private void OnClick() { Minis.SetActive(true); }
    public void CloseMinis() { Minis.SetActive(false); }
}

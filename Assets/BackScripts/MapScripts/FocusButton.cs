using UnityEngine;
using UnityEngine.UI;

public class FocusButton : MonoBehaviour
{
    public cameraControl cam;          // Перетащи камеру
    public Transform building;         // Перетащи само здание (или пустой объект-маркер)

    public void OnClick()
    {
        cam.FocusOn(building);
    }
}
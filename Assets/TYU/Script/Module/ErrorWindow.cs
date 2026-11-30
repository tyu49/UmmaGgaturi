using System;
using UnityEngine;
using UnityEngine.UI;

public class ErrorWindow : MonoBehaviour
{
    [SerializeField] private GameObject errorWindow;
    [SerializeField] private Button okButton;

    public event Action Dismissed;

    public Button GetEvent() => okButton;
    public void ShowErrorWindow() => errorWindow.SetActive(true);

    public void CloseErrorWindow()
    {
        if (!errorWindow.activeSelf)
            return;

        errorWindow.SetActive(false);
        Dismissed?.Invoke();
    }
}

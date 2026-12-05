using SUNFISHH.Scripts;
using TMPro;
using TYU.Script;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using UnityEngine;
using UnityEngine.UI;

public class BonziBuddyWrite : AbstractWindow
{
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button submitButton;

    private bool _submitted;

    protected override bool CanDrag => false;

    private void OnEnable()
    {
        inputField.onValueChanged.AddListener(UpdateSubmitButton);
        UpdateSubmitButton(inputField.text);
    }

    private void OnDisable() => inputField.onValueChanged.RemoveListener(UpdateSubmitButton);

    public void CompleteWriting()
    {
        if (!CanSubmit(inputField.text))
            return;

        _submitted = true;
        submitButton.interactable = false;
        EventBus<NextBuddy>.Publish(new NextBuddy());
        Destroy(gameObject);
    }

    private void UpdateSubmitButton(string text) => submitButton.interactable = CanSubmit(text);

    private bool CanSubmit(string text) => !_submitted && !string.IsNullOrWhiteSpace(text);
}

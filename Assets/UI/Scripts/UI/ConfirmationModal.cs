using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>Generic yes/no modal. Reusable for "New Game", "Reset Settings", "Quit", etc.</summary>
    [RequireComponent(typeof(UIPanelTransition))]
    public class ConfirmationModal : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text cancelLabel;

        private UIPanelTransition transition;
        private Action onConfirm;
        private Action onCancel;

        public bool IsOpen => transition != null && transition.IsVisible;

        private void Awake()
        {
            transition = GetComponent<UIPanelTransition>();
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
        }

        public void Open(string title, string message, string confirmText, Action confirmed, Action cancelled = null, string cancelText = "Cancel")
        {
            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
            if (confirmLabel != null) confirmLabel.text = confirmText;
            if (cancelLabel != null) cancelLabel.text = cancelText;

            onConfirm = confirmed;
            onCancel = cancelled;

            // Safer default: focus "Cancel" for destructive actions.
            if (cancelButton != null) transition.FirstSelected = cancelButton.gameObject;
            transition.Show();
        }

        public void Confirm()
        {
            Action callback = onConfirm;
            Close();
            callback?.Invoke();
        }

        public void Cancel()
        {
            Action callback = onCancel;
            Close();
            callback?.Invoke();
        }

        private void Close()
        {
            onConfirm = null;
            onCancel = null;
            transition.Hide();
        }
    }
}


using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Yes/no popup: <c>PushForResult&lt;ConfirmScreen, string, bool&gt;("Remove Alex from your friends?")</c>.
    /// Result: true for Confirm. Cancel and Android Back count as no (leave Allow Cancel Pop on).
    /// </summary>
    public sealed class ConfirmScreen : UIResultScreen<bool>, IUIScreenArgs<string>
    {
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private UIButton _confirmButton;
        [SerializeField] private UIButton _cancelButton;

        private void Awake()
        {
            _confirmButton.onClick.AddListener(OnConfirm);
            _cancelButton.onClick.AddListener(OnCancel);
        }

        public void OnReceiveArgs(string message)
        {
            _messageText.text = message;
        }

        private void OnConfirm()
        {
            Close(true);
        }

        private void OnCancel()
        {
            Close(false);
        }
    }
}

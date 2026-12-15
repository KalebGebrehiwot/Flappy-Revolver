using System;
using System.Collections;
using FlappyRevolver.Friends;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.MobileCore.Auth;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// The player's name at the top of the menu: the name without its #1234 suffix, an Edit button, and
    /// "Tag: Name#1234" underneath, which copies the full name to the clipboard when tapped.
    /// Hidden until the UGS account is signed in. Under-13 players see only their name (no Edit, no tag).
    /// </summary>
    public sealed class PlayerHandle : MonoBehaviour
    {
        private const string TagPrefix = "Tag: ";
        private const string CopiedText = "Copied!";
        private const float CopiedSeconds = 1.5f;

        [Tooltip("Child holding everything below; hidden while not signed in. Not this GameObject, which keeps listening.")]
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private UIButton _editButton;
        [SerializeField] private UIButton _tagButton;
        [SerializeField] private TMP_Text _tagText;
        [SerializeField] private UsernamePrompt _usernamePrompt;

        private readonly WaitForSecondsRealtime _copiedWait = new WaitForSecondsRealtime(CopiedSeconds);
        private Coroutine _copiedRoutine;
        private string _fullName;

        private void Awake()
        {
            _editButton.onClick.AddListener(OnEdit);
            _tagButton.onClick.AddListener(OnCopyTag);
        }

        private void OnEnable()
        {
            if (Services.TryGet(out IPlayerAccountService account))
            {
                account.SignedIn += OnAccountChanged;
                account.PlayerNameChanged += OnAccountChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (Services.TryGet(out IPlayerAccountService account))
            {
                account.SignedIn -= OnAccountChanged;
                account.PlayerNameChanged -= OnAccountChanged;
            }

            // Coroutines stop with the GameObject; show the tag again next time.
            _copiedRoutine = null;
        }

        private void OnAccountChanged(PlayerIdentity player)
        {
            Refresh();
        }

        /// <summary>Redraws from the account. Called on enable and when the account or its name changes.</summary>
        public void Refresh()
        {
            _fullName = null;
            if (Services.TryGet(out IPlayerAccountService account) && account.IsSignedIn && account.CurrentPlayer != null)
            {
                _fullName = account.CurrentPlayer.DisplayName;
            }

            bool signedIn = !string.IsNullOrEmpty(_fullName);
            _content.SetActive(signedIn);
            if (!signedIn)
            {
                return;
            }

            _nameText.text = PlayerNames.WithoutSuffix(_fullName);
            _editButton.gameObject.SetActive(UsernamePrompt.CanChooseName);
            _tagButton.gameObject.SetActive(FriendsAccess.IsAllowed);
            if (_copiedRoutine == null)
            {
                _tagText.text = TagPrefix + _fullName;
            }
        }

        private async void OnEdit()
        {
            try
            {
                // The name redraws through PlayerNameChanged.
                await _usernamePrompt.ChangeNameAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnCopyTag()
        {
            if (string.IsNullOrEmpty(_fullName))
            {
                return;
            }

            GUIUtility.systemCopyBuffer = _fullName;

            if (_copiedRoutine != null)
            {
                StopCoroutine(_copiedRoutine);
            }

            _copiedRoutine = StartCoroutine(ShowCopied());
        }

        private IEnumerator ShowCopied()
        {
            _tagText.text = CopiedText;
            yield return _copiedWait;
            _copiedRoutine = null;
            _tagText.text = TagPrefix + _fullName;
        }
    }
}

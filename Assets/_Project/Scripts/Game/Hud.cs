using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The level label and the two end-of-attempt panels; every word comes from the Strings table.
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Text levelLabel;
        [SerializeField] GameObject caughtPanel;
        [SerializeField] Text caughtTitle;
        [SerializeField] Button caughtButton;
        [SerializeField] Text caughtButtonLabel;
        [SerializeField] GameObject escapedPanel;
        [SerializeField] Text escapedTitle;
        [SerializeField] Button escapedButton;
        [SerializeField] Text escapedButtonLabel;

        public event Action RestartRequested;

        public GameObject CaughtPanel => caughtPanel;
        public GameObject EscapedPanel => escapedPanel;
        public Button CaughtButton => caughtButton;
        public Button EscapedButton => escapedButton;

        public void Bind(int levelNumber)
        {
            levelLabel.text = Strings.Get(Strings.Key.LevelNumber, levelNumber);
            caughtButtonLabel.text = Strings.Get(Strings.Key.TryAgain);
            escapedTitle.text = Strings.Get(Strings.Key.Escaped);
            escapedButtonLabel.text = Strings.Get(Strings.Key.PlayAgain);

            caughtButton.onClick.RemoveAllListeners();
            escapedButton.onClick.RemoveAllListeners();
            caughtButton.onClick.AddListener(RaiseRestart);
            escapedButton.onClick.AddListener(RaiseRestart);
            Hide();
        }

        public void Show(Outcome outcome)
        {
            caughtTitle.text = Strings.Get(outcome == Outcome.Shot ? Strings.Key.Shot : Strings.Key.Caught);
            caughtPanel.SetActive(outcome == Outcome.Caught || outcome == Outcome.Shot);
            escapedPanel.SetActive(outcome == Outcome.Won);
        }

        public void Hide()
        {
            caughtPanel.SetActive(false);
            escapedPanel.SetActive(false);
        }

        void RaiseRestart() => RestartRequested?.Invoke();
    }
}

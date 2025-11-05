using System;
using UnityEngine;
using TMPro;

namespace PandaMafia.Runtime.Combat
{
    public class RoundTimer : MonoBehaviour
    {
        public TextMeshProUGUI label;

        public int firstSeconds = 60;
        public int secondSeconds = 40;
        public int nextSeconds = 30;

        public event Action OnTimeIsUp;

        private float _timeLeft;
        private int _roundIndex = 0; // 0,1,2...

        void OnEnable()  => StartNewRound();
        void OnDisable() => label?.SetText("");

        public void StartNewRound()
        {
            _roundIndex++;
            _timeLeft = _roundIndex == 1 ? firstSeconds :
                        _roundIndex == 2 ? secondSeconds : nextSeconds;
            UpdateLabel();
        }

        void Update()
        {
            if (_timeLeft <= 0f) return;
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                UpdateLabel();
                OnTimeIsUp?.Invoke();
            }
            else
            {
                UpdateLabel();
            }
        }

        private void UpdateLabel()
        {
            if (!label) return;
            int s = Mathf.Max(0, Mathf.CeilToInt(_timeLeft));
            label.SetText($"{s:00}");
        }
    }
}

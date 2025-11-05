using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PandaMafia.Runtime.Combat
{
    public enum AimDir { Left, Center, Right }

    public class AimSelectionUI : MonoBehaviour
    {
        [Header("Buttons")]
        public Button btnLeft;
        public Button btnCenter;
        public Button btnRight;

        [Header("Small counters (optional)")]
        public TextMeshProUGUI leftCount;
        public TextMeshProUGUI centerCount;
        public TextMeshProUGUI rightCount;

        [Min(1)] public int maxShots = 2;

        public event Action<List<AimDir>> OnSelectionChanged;

        private readonly List<AimDir> _planned = new();

        void Awake()
        {
            if (btnLeft)   btnLeft.onClick.AddListener(() => Toggle(AimDir.Left));
            if (btnCenter) btnCenter.onClick.AddListener(() => Toggle(AimDir.Center));
            if (btnRight)  btnRight.onClick.AddListener(() => Toggle(AimDir.Right));
            Redraw();
        }

        public void ResetSelection()
        {
            _planned.Clear();
            Redraw();
        }

        public List<AimDir> GetPlanned() => new List<AimDir>(_planned);

        private void Toggle(AimDir dir)
        {
            // Если уже выбран — заменяем последний
            int idx = _planned.IndexOf(dir);
            if (idx >= 0)
            {
                // снимаем выбор (переключатель)
                _planned.RemoveAt(idx);
            }
            else
            {
                if (_planned.Count >= maxShots)
                    _planned.RemoveAt(_planned.Count - 1); // снимаем самый поздний
                _planned.Insert(0, dir); // свежий — в начало (визуально понятнее)
            }
            Redraw();
            OnSelectionChanged?.Invoke(GetPlanned());
        }

        private void Redraw()
        {
            UpdateCount(leftCount,   AimDir.Left);
            UpdateCount(centerCount, AimDir.Center);
            UpdateCount(rightCount,  AimDir.Right);

            if (btnLeft)   btnLeft.interactable   = !_planned.Contains(AimDir.Left)   || _planned.Count < maxShots;
            if (btnCenter) btnCenter.interactable = !_planned.Contains(AimDir.Center) || _planned.Count < maxShots;
            if (btnRight)  btnRight.interactable  = !_planned.Contains(AimDir.Right)  || _planned.Count < maxShots;
        }

        private void UpdateCount(TextMeshProUGUI label, AimDir dir)
        {
            if (!label) return;
            int c = 0;
            for (int i = 0; i < _planned.Count; i++)
                if (_planned[i] == dir) c++;
            label.text = c > 0 ? $"+{c}" : "";
        }
    }
}

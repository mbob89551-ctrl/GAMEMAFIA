using UnityEngine;
using UnityEngine.UI;       // <= нужен для типа Text (если используешь Legacy)
using TMPro;
using PandaMafia.Runtime.Player;

namespace PandaMafia.Runtime.UI.Hero
{
    /// <summary>Левый верхний HUD: выводит уровень из PlayerManager.Player.Level.</summary>
    public class HUDLevelUI : MonoBehaviour
    {
        [SerializeField] private PlayerManager playerManager;

        [Header("Text targets")]
        [SerializeField] private TextMeshProUGUI levelTmp; // TMP вариант
        [SerializeField] private Text            levelLegacy; // Legacy Text, можно оставить пустым

        private void Awake()
        {
            if (!playerManager)
            {
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            }
        }

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            if (!playerManager || playerManager.Player == null) return;
            string val = playerManager.Player.Level.ToString();

            if (levelTmp)    levelTmp.text    = val;
            if (levelLegacy) levelLegacy.text = val;
        }
    }
}

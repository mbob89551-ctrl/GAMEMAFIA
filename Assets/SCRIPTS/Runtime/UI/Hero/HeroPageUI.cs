using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Shared; // StatType

namespace PandaMafia.Runtime.UI.Hero
{
    /// <summary>
    /// Страница HERO: уровень, XP-бар, HP, атрибуты и кнопки +.
    /// Показывает также переносимый вес (Carry: equipped / cap).
    /// </summary>
    public class HeroPageUI : MonoBehaviour
    {
        [Header("Links")]
        [SerializeField] private PlayerManager playerManager;

        [Header("Level / XP")]
        [SerializeField] private TextMeshProUGUI levelTmp;
        [SerializeField] private Text            levelLegacy;
        [SerializeField] private Image           xpFill;      // Image Type = Filled (Horizontal)
        [SerializeField] private TextMeshProUGUI xpLabel;     // "XP A / B"

        [Header("Points")]
        [SerializeField] private TextMeshProUGUI pointsTmp;

        [Header("HP")]
        [SerializeField] private TextMeshProUGUI hpTmp;
        [SerializeField] private Text hpLegacy;

        [Header("Carry weight")]
        [SerializeField] private TextMeshProUGUI carryTmp;    // "Carry: 3 / 10"

        [Header("Attributes (values)")]
        [SerializeField] private TextMeshProUGUI strengthTmp;
        [SerializeField] private TextMeshProUGUI healthTmp;
        [SerializeField] private TextMeshProUGUI staminaTmp;
        [SerializeField] private TextMeshProUGUI accuracyTmp;

        [Header("Attributes (+ buttons)")]
        [SerializeField] private Button strengthPlus;
        [SerializeField] private Button healthPlus;
        [SerializeField] private Button staminaPlus;
        [SerializeField] private Button accuracyPlus;

        private void Awake()
        {
            if (!playerManager)
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            // подписки на + (через TrySpendPointOn)
            if (strengthPlus) strengthPlus.onClick.AddListener(() => AddPoint(StatType.Strength));
            if (healthPlus)   healthPlus.onClick.AddListener(()   => AddPoint(StatType.Health));
            if (staminaPlus)  staminaPlus.onClick.AddListener(()  => AddPoint(StatType.Stamina));
            if (accuracyPlus) accuracyPlus.onClick.AddListener(() => AddPoint(StatType.Accuracy));
        }

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            var p = playerManager ? playerManager.Player : null;
            if (p == null) return;

            // LEVEL
            string lvl = p.Level.ToString();
            if (levelTmp)    levelTmp.text = lvl;
            if (levelLegacy) levelLegacy.text = lvl;

            // XP
            long need = 1, baseToCur = 0, baseToNext = 1;
            if (playerManager.defaultHero && playerManager.defaultHero.levelProgression)
            {
                var lp = playerManager.defaultHero.levelProgression;
                baseToCur = lp.GetTotalXpToReachLevel(p.Level);
                baseToNext = lp.GetTotalXpToReachLevel(p.Level + 1);
                need = Mathf.Max(1, (int)(baseToNext - baseToCur));
            }
            long inLevel = Mathf.Max(0, (int)(p.Xp - baseToCur));
            if (xpFill)
            {
                float t = Mathf.Clamp01(need <= 0 ? 1f : (float)inLevel / need);
                xpFill.fillAmount = t;
            }
            if (xpLabel) xpLabel.text = $"XP {inLevel} / {need}";

            // POINTS
            if (pointsTmp) pointsTmp.text = p.UnspentAttributePoints.ToString();

            // HP
            string hpText = $"{p.CurrentHp}/{p.GetMaxHp()}";
            if (hpTmp)     hpTmp.text = hpText;
            if (hpLegacy)  hpLegacy.text = hpText;

            // ATTRS
            if (strengthTmp) strengthTmp.text = p.Attributes.Strength.ToString();
            if (healthTmp)   healthTmp.text   = p.Attributes.Health.ToString();
            if (staminaTmp)  staminaTmp.text  = p.Attributes.Stamina.ToString();
            if (accuracyTmp) accuracyTmp.text = p.Attributes.Accuracy.ToString();

            // ПЛЮСЫ активны только когда есть незанятые очки
            bool hasPoints = p.UnspentAttributePoints > 0;
            SetPlusActive(strengthPlus, hasPoints);
            SetPlusActive(healthPlus,   hasPoints);
            SetPlusActive(staminaPlus,  hasPoints);
            SetPlusActive(accuracyPlus, hasPoints);

            // --- Carry weight ---
            if (carryTmp && playerManager)
            {
                int equipped = p.GetEquippedWeight(playerManager.weaponCatalog);
                int cap = Mathf.RoundToInt(p.GetMaxCarryWeight());
                carryTmp.text = $"Carry: {equipped} / {cap}";
            }
        }

        private void SetPlusActive(Button btn, bool active)
        {
            if (!btn) return;
            btn.gameObject.SetActive(active);
            btn.interactable = active;
        }

        private void AddPoint(StatType stat)
        {
            var p = playerManager?.Player;
            if (p == null) return;

            // тратим поинт через PlayerData (включая особую логику HP)
            if (!p.TrySpendPointOn(stat)) return;

            p.Save();

            // Перерисуем всё (панда, руки, инвентарь, HUD, эта панель)
            playerManager.SendMessage("NotifyEquipmentChanged", SendMessageOptions.DontRequireReceiver);
            Refresh();
        }
    }
}

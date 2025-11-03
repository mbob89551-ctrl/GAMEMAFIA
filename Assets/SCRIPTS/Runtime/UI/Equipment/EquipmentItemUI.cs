// =======================================================
// EquipmentItemUI — один элемент списка инвентаря.
// Показывает иконку + имя и ОДНУ кнопку "Equip".
// Кнопка вызывает PlayerManager.TryEquipAuto(weapon).
//
// ССЫЛКИ В ПРЕФАБЕ:
// - Icon       → дочерний Image с иконкой.
// - Name Tmp   → дочерний TextMeshProUGUI (если используешь TMP).
// - Name Legacy→ обычный Text (если НЕ используешь TMP).
// - Equip Btn  → дочерняя кнопка "Equip".
//
// Примечание: для совместимости есть две перегрузки Init(...),
// т.к. разные версии кода могли вызывать в разном порядке.
// =======================================================

using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.Player;

#if TMP_PRESENT
using TMPro;
#endif

namespace PandaMafia.Runtime.UI.Equipment
{
    public class EquipmentItemUI : MonoBehaviour
    {
        [Header("UI")]
        public Image icon;

#if TMP_PRESENT
        public TMP_Text nameTmp;
#endif
        public Text nameLegacy;

        public Button equipBtn;

        // --- runtime ---
        private WeaponData _weapon;
        private PlayerManager _pm;

        // Перегрузка №1 (weapon, pm)
        public void Init(WeaponData weapon, PlayerManager pm)
        {
            _weapon = weapon;
            _pm     = pm;
            Apply();
        }

        // Перегрузка №2 (pm, weapon) — на случай другого порядка аргументов
        public void Init(PlayerManager pm, WeaponData weapon)
        {
            _weapon = weapon;
            _pm     = pm;
            Apply();
        }

        // Общая настройка UI + подписка на кнопку
        private void Apply()
        {
            // Иконка
            if (icon)
            {
                var spr = _weapon?.rightHandSprite ?? _weapon?.leftHandSprite;
                icon.enabled = spr != null;
                icon.sprite  = spr;
            }

            // Имя
#if TMP_PRESENT
            if (nameTmp) nameTmp.text = _weapon ? _weapon.displayName : "-";
#endif
            if (nameLegacy) nameLegacy.text = _weapon ? _weapon.displayName : "-";

            // Кнопка Equip
            if (equipBtn)
            {
                equipBtn.onClick.RemoveAllListeners();
                equipBtn.onClick.AddListener(() =>
                {
                    if (_pm != null && _weapon != null)
                        _pm.TryEquipAuto(_weapon);     // одна кнопка — авто-экип
                });
            }
        }
    }
}

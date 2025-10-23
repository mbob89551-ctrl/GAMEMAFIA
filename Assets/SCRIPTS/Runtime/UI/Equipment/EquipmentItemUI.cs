// =======================================================
// EquipmentItemUI — один элемент списка инвентаря оружия.
// Показывает иконку + имя и даёт две кнопки: Equip Right / Equip Left.
// НИКАКОЙ игровой логики: только вызывает методы PlayerManager.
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
#else
        public Text nameLegacy;
#endif

        public Button equipRightBtn;
        public Button equipLeftBtn;

        // ---- runtime ----
        private WeaponData _weapon;
        private PlayerManager _pm;

        /// <summary>Инициализация элемента списка.</summary>
        public void Init(WeaponData weapon, PlayerManager pm)
        {
            _weapon = weapon;
            _pm     = pm;

            // Иконка
            if (icon)
            {
                // Если отдельной иконки нет — возьмём правый/левый спрайт как fallback.
                var spr = weapon?.rightHandSprite ?? weapon?.leftHandSprite;
                icon.enabled = spr != null;
                icon.sprite  = spr;
            }

            // Имя
#if TMP_PRESENT
            if (nameTmp) nameTmp.text = weapon ? weapon.displayName : "-";
#else
            if (nameLegacy) nameLegacy.text = weapon ? weapon.displayName : "-";
#endif

            // Подписки на кнопки
            if (equipRightBtn)
            {
                equipRightBtn.onClick.RemoveAllListeners();
                equipRightBtn.onClick.AddListener(() =>
                {
                    if (_pm != null && _weapon != null)
                        _pm.TryEquipRight(_weapon);
                });
            }

            if (equipLeftBtn)
            {
                equipLeftBtn.onClick.RemoveAllListeners();
                equipLeftBtn.onClick.AddListener(() =>
                {
                    if (_pm != null && _weapon != null)
                        _pm.TryEquipLeft(_weapon);
                });
            }
        }
    }
}

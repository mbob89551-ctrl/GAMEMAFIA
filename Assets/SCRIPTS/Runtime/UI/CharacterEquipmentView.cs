// =======================================================
// CharacterEquipmentView — отображение экипированного оружия у панды.
// -------------------------------------------------------
// Этот компонент отвечает только за ВИЗУАЛ (UI) персонажа на главном экране.
// Он не хранит логику боя, только показывает:
// - оружие в правой руке
// - оружие в левой руке
// -------------------------------------------------------
// Работает так:
// 1. Получает PlayerManager (где хранится PlayerData)
// 2. Берёт из PlayerData экипированные предметы (RightHandWeapon / LeftHandWeapon)
// 3. Показывает соответствующие спрайты поверх панды.
// =======================================================

using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Runtime.Player;   // чтобы видеть PlayerManager
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.UI        // ВАЖНО: ровно такой путь пространства имён
{
    /// <summary>
    /// Показывает на панде экипированное оружие (paper-doll).
    /// </summary>
    public class CharacterEquipmentView : MonoBehaviour
    {
        [Header("Ссылки на PlayerManager и UI-изображения")]
        public PlayerManager playerManager;  // перетащи из сцены
        public Image rightHandImage;
        public Image leftHandImage;

        /// <summary>Обновить отображение (вызывай после экипировки).</summary>
        public void Refresh()
        {
            if (playerManager == null || playerManager.Player == null) return;

            var p = playerManager.Player;
            Apply(p.RightHandWeapon, rightHandImage, true);
            Apply(p.LeftHandWeapon,  leftHandImage,  false);
        }

        private void Apply(WeaponData weapon, Image img, bool isRight)
        {
            if (img == null) return;

            if (weapon == null)
            {
                img.enabled = false;
                return;
            }

            var sprite = isRight ? weapon.rightHandSprite : weapon.leftHandSprite;
            if (sprite == null) sprite = weapon.icon;   // запасной вариант

            img.sprite = sprite;
            img.enabled = sprite != null;

        }
        
    }
}

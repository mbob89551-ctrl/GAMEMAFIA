using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.Player;

namespace PandaMafia.Runtime.UI.Equipment
{
    /// <summary>
    /// Нижние слоты (Right/Left bar): показывает, что надето в руки,
    /// и позволяет СНИМАТЬ предмет кликом по рамке.
    /// </summary>
    public class EquipmentHandsUI : MonoBehaviour
    {
        [Header("Links")]
        [SerializeField] private PlayerManager playerManager;

        [Header("Right hand UI")]
        [SerializeField] private Image  rightIcon;    // дочерний Image у Right bar
        [SerializeField] private Button rightButton;  // Button на Right bar

        [Header("Left hand UI")]
        [SerializeField] private Image  leftIcon;     // дочерний Image у Left bar
        [SerializeField] private Button leftButton;   // Button на Left bar

        [Header("Sprites (optional)")]
        [SerializeField] private Sprite emptySprite;  // фон пустого слота (можно оставить пустым)

        private void Awake()
        {
            // подхватим PlayerManager, если не задан
            if (!playerManager)
            {
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            }

            // клики: снять предмет из руки
            if (rightButton)
            {
                rightButton.onClick.RemoveAllListeners();
                rightButton.onClick.AddListener(OnRightClick);
            }
            if (leftButton)
            {
                leftButton.onClick.RemoveAllListeners();
                leftButton.onClick.AddListener(OnLeftClick);
            }
        }

        private void OnEnable() => Refresh();

        /// <summary>Перерисовать иконки слотов рук.</summary>
        public void Refresh()
        {
            if (!playerManager) return;

            var rightId = playerManager.Player?.RightHandWeaponId;
            var leftId  = playerManager.Player?.LeftHandWeaponId;

            ApplyIcon(rightIcon, rightId);
            ApplyIcon(leftIcon,  leftId);
        }

        private void ApplyIcon(Image targetIcon, string weaponId)
        {
            if (!targetIcon) return;

            if (string.IsNullOrEmpty(weaponId))
            {
                // слот пуст → просто скрываем иконку, рамка (фоновый Image у родителя) остаётся
                targetIcon.enabled = false;
                targetIcon.sprite  = emptySprite;
                return;
            }

            // ищем ассет в едином каталоге из PlayerManager
            WeaponCatalog catalog = playerManager ? playerManager.weaponCatalog : null;
            var data = catalog ? catalog.FindById(weaponId) : null;

            if (data && data.icon)
            {
                targetIcon.sprite        = data.icon;   // если у тебя иконка называется uiIcon — поменяй на uiIcon
                targetIcon.enabled       = true;
                targetIcon.preserveAspect= true;
            }
            else
            {
                targetIcon.enabled = false;
                targetIcon.sprite  = emptySprite;
            }
        }

        // ---------- клики по слотам ----------
        private void OnRightClick()
        {
            if (!playerManager) return;
            if (string.IsNullOrEmpty(playerManager.Player?.RightHandWeaponId)) return;

            // ВАЖНО: используем общий путь через PlayerManager —
            // там уже делаются ResolveEquipped → Save → NotifyEquipmentChanged (обновит и панды, и инвентарь)
            playerManager.TryUnequipRight();
        }

        private void OnLeftClick()
        {
            if (!playerManager) return;
            if (string.IsNullOrEmpty(playerManager.Player?.LeftHandWeaponId)) return;

            playerManager.TryUnequipLeft();
        }
    }
}

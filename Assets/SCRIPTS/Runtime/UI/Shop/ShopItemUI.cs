// =======================================================
// ShopItemUI — логика карточки товара в магазине.
// Кнопка BUY покупает WeaponData через PlayerManager.
// (Опционально) после покупки просим Equipment список обновиться.
// =======================================================
using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.UI.Shop
{
    public class ShopItemUI : MonoBehaviour
    {
        [Header("Links")]
        public PlayerManager playerManager;   // сцена: Canvas/HUD/PANDA/PlayerManager
        public WeaponData weaponData;         // ассет оружия (например Pistol_Makarov)
        public Button buyButton;              // кнопка BUY на этой карточке

        private void Reset()  => AutoWire();
        private void Awake()  => AutoWire();
        private void OnEnable()
        {
            if (buyButton) buyButton.onClick.AddListener(Buy);
        }
        private void OnDisable()
        {
            if (buyButton) buyButton.onClick.RemoveListener(Buy);
        }

        // Нажатие на BUY из UI (обязательно public void без параметров)
        public void Buy()
        {
            if (playerManager == null || weaponData == null)
            {
                Debug.LogWarning("[ShopItemUI] Нет ссылок: PlayerManager/WeaponData.");
                return;
            }

            var ok = playerManager.TryBuyWeapon(weaponData);
            Debug.Log(ok
                ? $"[Shop] Bought: {weaponData.displayName}"
                : "[Shop] Not enough gold or error");
            
            // (необязательно) если панель Equipment открыта — обновим список
            var eq = FindObjectOfType<PandaMafia.Runtime.UI.Equipment.EquipmentDebugUI>();
            if (eq != null) eq.Rebuild();
        }

        // ✅ Исправленный метод автопривязки
        private void AutoWire()
        {
            if (buyButton == null) buyButton = GetComponentInChildren<Button>(true);

            if (playerManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                playerManager = Object.FindFirstObjectByType<PlayerManager>();
#else
                playerManager = Object.FindObjectOfType<PlayerManager>();
#endif
            }
        }
    }
}

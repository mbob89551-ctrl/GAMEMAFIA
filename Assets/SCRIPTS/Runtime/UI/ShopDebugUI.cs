// Assets/Scripts/Runtime/UI/ShopDebugUI.cs
using UnityEngine;
using UnityEngine.UI;    // для старого Text
using TMPro;             // для TMP_Text
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.Player;

namespace PandaMafia.Runtime.UI
{
    public sealed class ShopDebugUI : MonoBehaviour
    {
        [Header("Ссылки")]
        public PlayerManager playerManager;

        [Tooltip("Современный TMP текст (предпочтительно)")]
        public TMP_Text goldTmpText;

        [Tooltip("Старый UI.Text (на случай если нет TMP)")]
        public Text goldLegacyText;

        [Header("Тестовые предметы")]
        public WeaponData makarov;
        public WeaponData swMagnum;

        const string GoldPrefix = "Gold: ";

        void Awake()
        {
            // если не проставили руками — попробуем найти
            if (playerManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            }
        }

        void Start()
        {
            RefreshGold();
        }

        void SetGoldText(string value)
        {
            if (goldTmpText != null) goldTmpText.text = value;
            if (goldLegacyText != null) goldLegacyText.text = value;

            if (goldTmpText == null && goldLegacyText == null)
            {
                Debug.LogWarning("[ShopDebugUI] Нет назначенного текста для вывода золота.");
            }
        }

        public void RefreshGold()
        {
            if (playerManager == null || playerManager.Player == null)
            {
                SetGoldText(GoldPrefix + "—");
                return;
            }
            SetGoldText(GoldPrefix + playerManager.Player.Gold);
        }

        // -------- Кнопки: Makarov --------
        public void BuyMakarov()
        {
            if (playerManager != null && makarov != null && playerManager.TryBuyWeapon(makarov))
                RefreshGold();
        }

        public void EquipRightMakarov()
        {
            if (playerManager != null && makarov != null)
                playerManager.TryEquipRight(makarov);
        }
        public void EquipLeftMakarov()
        {
            if (playerManager != null && makarov != null)
                playerManager.TryEquipLeft(makarov);
        }

        // -------- Кнопки: SW Magnum --------
        public void BuySW()
        {
            if (playerManager != null && swMagnum != null && playerManager.TryBuyWeapon(swMagnum))
                RefreshGold();
        }

        public void EquipRightSW()
        {
            if (playerManager != null && swMagnum != null)
                playerManager.TryEquipRight(swMagnum);
        }
        public void EquipLeftSW()
        {
            if (playerManager != null && swMagnum != null)
                playerManager.TryEquipLeft(swMagnum);
        }

        // (опционально) снятие
        public void UnequipRight()
        {
            if (playerManager?.Player == null) return;
            playerManager.Player.Unequip(HandSlot.Right);
            playerManager.Player.Save();
            var view = playerManager.GetComponentInChildren<CharacterEquipmentView>(true);
            if (view != null) view.Refresh();
        }
        public void UnequipLeft()
        {
            if (playerManager?.Player == null) return;
            playerManager.Player.Unequip(HandSlot.Left);
            playerManager.Player.Save();
            var view = playerManager.GetComponentInChildren<CharacterEquipmentView>(true);
            if (view != null) view.Refresh();
        }
    }
}

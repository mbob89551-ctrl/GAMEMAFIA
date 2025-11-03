// =======================================================
// ShopDebugUI — простая витрина для теста покупки/экипировки.
// Показывает золото, позволяет купить тестовые пушки и
// авто-экипировать одной кнопкой.
// Поддерживает TMP и обычный Text.
// =======================================================
using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

#if TMP_PRESENT
using TMPro;
#endif

namespace PandaMafia.Runtime.UI
{
    public class ShopDebugUI : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("PlayerManager из Canvas/HUD/PANDA/PlayerManager")]
        public PlayerManager playerManager;

        [Tooltip("Текст золота (TMP – предпочтительно)")]
#if TMP_PRESENT
        public TMP_Text goldTmpText;
#else
        public Text goldLegacyText;
#endif

        [Header("Тестовые предметы")]
        public WeaponData makarov;   // перетащи WeaponData ПМ
        public WeaponData swMagnum;  // перетащи WeaponData SW Magnum (или любое второе)

        void Start()  { RefreshGold(); }
        void OnEnable(){ RefreshGold(); }

        // ---------- helpers ----------
        void RefreshGold()
        {
            if (playerManager == null) return;

#if TMP_PRESENT
            if (goldTmpText) goldTmpText.text = $"Gold: {playerManager.Player.Gold}";
#else
            if (goldLegacyText) goldLegacyText.text = $"Gold: {playerManager.Player.Gold}";
#endif
        }

        // ---------- Покупки ----------
        public void BuyMakarov()
        {
            if (playerManager != null && makarov != null)
            {
                if (playerManager.TryBuyWeapon(makarov))
                    RefreshGold();
            }
        }

        public void BuySW()
        {
            if (playerManager != null && swMagnum != null)
            {
                if (playerManager.TryBuyWeapon(swMagnum))
                    RefreshGold();
            }
        }

        // ---------- Авто-экип одной кнопкой ----------
        public void EquipAutoMakarov()
        {
            if (playerManager != null && makarov != null)
                playerManager.TryEquipAuto(makarov);
        }

        public void EquipAutoSW()
        {
            if (playerManager != null && swMagnum != null)
                playerManager.TryEquipAuto(swMagnum);
        }

        // (необязательно) Сброс/рефреш
        public void RefreshGoldUI() => RefreshGold();
    }
}

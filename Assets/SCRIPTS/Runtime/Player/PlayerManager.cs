// =======================================================
// PlayerManager — точка входа игрока в сцене.
// - Создаёт "живые" данные игрока (PlayerData) на старте.
// - Подтягивает сохранение/стартовый баланс.
// - Разрешает экипт из инвентаря (по id) и обновляет paper-doll.
// - Предоставляет простые методы для SHOP/EQUIPMENT UI.
//
// ВАЖНО: в этом файле НЕ должно быть других классов/enum.
// =======================================================
using UnityEngine;
using PandaMafia.Data.Heroes;
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.UI;

namespace PandaMafia.Runtime.Player
{
    public class PlayerManager : MonoBehaviour
    {
        // -------------------------------------------------
        // ССЫЛКИ ИЗ СЦЕНЫ
        // -------------------------------------------------

        [Header("UI (paper-doll)")]
        [Tooltip("Сюда перетащи компонент из Canvas/HUD/PANDA/CharacterEquipmentView")]
        [SerializeField] private CharacterEquipmentView eqView;

        [Header("Стартовые ассеты")]
        [Tooltip("Шаблон героя со стартовыми атрибутами/правилами")]
        public HeroData defaultHero;          // DefaultHero.asset
        [Tooltip("Каталог всех WeaponData, чтобы разрешать id -> WeaponData")]
        public WeaponCatalog weaponCatalog;   // WeaponCatalog.asset

        [Header("Стартовые настройки")]
        [Tooltip("Стартовое золото, если сохранения ещё нет")]
        public long startGold = 5000;

        [Header("Runtime (только чтение)")]
        public PlayerData Player { get; private set; }

        // -------------------------------------------------
        // LIFECYCLE
        // -------------------------------------------------

        private void Awake()
        {
            // Создаём "живые" данные игрока на базе шаблона героя.
            Player = new PlayerData(defaultHero);

            // Подтягиваем сохранение (или инициализируем первый запуск).
            Player.LoadOrInit(startGold);

            // Разрешаем экипт из сохранённых id через каталог оружия.
            Player.ResolveEquipped(weaponCatalog);
        }

        private void Start()
        {
            // Обновим paper-doll на старте (если ссылка есть).
            var view = GetEqView();
            if (view != null) view.Refresh();

            // Немного телеметрии в консоль.
            Debug.Log($"[PlayerManager] Loaded. " +
                      $"Gold={Player.Gold}, Inv={Player.InventoryWeaponIds.Count}, " +
                      $"Right={Player.RightHandWeaponId}, Left={Player.LeftHandWeaponId}");
        }

        // -------------------------------------------------
        // ВНУТРЕННЕЕ: безопасно получить ссылку на CharacterEquipmentView
        // (Если поле не заполнено в инспекторе — попробуем найти 1 раз)
        // -------------------------------------------------
        private CharacterEquipmentView GetEqView()
        {
            if (eqView != null) return eqView;

#if UNITY_2023_1_OR_NEWER
            eqView = FindFirstObjectByType<CharacterEquipmentView>();
#else
            eqView = FindObjectOfType<CharacterEquipmentView>();
#endif
            return eqView;
        }

        // -------------------------------------------------
        // SHOP API
        // -------------------------------------------------
        /// <summary>Покупка оружия: списываем золото, кладём id в инвентарь, сохраняем.</summary>
        public bool TryBuyWeapon(WeaponData weapon)
        {
            if (weapon == null) return false;
            if (Player.Gold < weapon.priceGold) return false;

            Player.Gold -= weapon.priceGold;
            Player.AddToInventory(weapon.id);
            Player.Save();
            return true;
        }

        // -------------------------------------------------
        // EQUIPMENT API
        // -------------------------------------------------
        /// <summary>Экипировать оружие в правую руку (или обе, если двуручное) по id.</summary>
        public bool TryEquipRight(WeaponData weapon)
        {
            if (weapon == null) return false;

            var ok = Player.EquipRightById(weapon.id, weapon);
            if (ok)
            {
                Player.Save();
                var view = GetEqView();
                if (view != null) view.Refresh();
            }
            return ok;
        }

        /// <summary>Экипировать оружие в левую руку (если одноручное) по id.</summary>
        public bool TryEquipLeft(WeaponData weapon)
        {
            if (weapon == null) return false;

            var ok = Player.EquipLeftById(weapon.id, weapon);
            if (ok)
            {
                Player.Save();
                var view = GetEqView();
                if (view != null) view.Refresh();
            }
            return ok;
        }
    }
}

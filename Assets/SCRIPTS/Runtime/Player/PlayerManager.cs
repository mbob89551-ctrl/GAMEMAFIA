// =======================================================
// PlayerManager — точка входа игрока в сцене.
// - Создаёт "живые" данные игрока (PlayerData) на старте.
// - Подтягивает сохранение/стартовый баланс.
// - Разрешает экип из инвентаря (по id) и обновляет paper-doll.
// - Предоставляет методы для SHOP/EQUIPMENT UI.
// =======================================================
using UnityEngine;
using PandaMafia.Data.Heroes;
using PandaMafia.Data.Weapons;
using PandaMafia.Data.Shared;        // HandlingType
using PandaMafia.Runtime.UI;         // CharacterEquipmentView
using PandaMafia.Runtime.UI.Hero;    // HUDLevelUI, HeroPageUI

namespace PandaMafia.Runtime.Player
{
    public class PlayerManager : MonoBehaviour
    {
        [Header("UI (paper-doll)")]
        [SerializeField] private CharacterEquipmentView eqView; // виджет панды с руками на главном экране

        [Header("Стартовые ассеты")]
        public HeroData defaultHero;        // DefaultHero.asset
        public WeaponCatalog weaponCatalog; // WeaponCatalog.asset

        [Header("Стартовые настройки")]
        public long startGold = 5000;

        [Header("Runtime (только чтение)")]
        public PlayerData Player { get; private set; }

        // ---------- Жизненный цикл ----------
        private void Awake()
        {
            Player = new PlayerData(defaultHero);
            Player.LoadOrInit(startGold);             // загрузка/инициализация сохранений
            Player.ResolveEquipped(weaponCatalog);    // подтянуть ссылки по Id
        }

        private void Start()
        {
            var view = GetEqView();
            if (view != null) view.Refresh();         // первичная отрисовка панды

            Debug.Log($"[PlayerManager] Loaded. Gold={Player.Gold}, " +
                      $"Inv={Player.InventoryWeaponIds.Count}, " +
                      $"Right={Player.RightHandWeaponId}, Left={Player.LeftHandWeaponId}");
        }

        // Ленивая выдача ссылки на виджет панды (если в инспекторе не проставлен)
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

        // ---------- Общий нотификатор обновлений экипировки ----------
        // Вызывается после любого экипа/снятия/покупки, чтобы синхронно
        // перерисовать: панду, нижние слоты рук, HUD и панель HERO.
        private void NotifyEquipmentChanged()
        {
            // 1) Paper-doll (панда на пьедестале)
            var view = GetEqView();
            if (view != null) view.Refresh();

            // 2) Нижние иконки рук (EquipmentHandsUI) — на сцене может быть несколько
#if UNITY_2023_1_OR_NEWER
            foreach (var ui in FindObjectsByType<PandaMafia.Runtime.UI.Equipment.EquipmentHandsUI>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ui) ui.Refresh();
            }
#else
            foreach (var ui in FindObjectsOfType<PandaMafia.Runtime.UI.Equipment.EquipmentHandsUI>(true))
            {
                if (ui) ui.Refresh();
            }
#endif

            // 3) Отладочный список инвентаря (если присутствует)
#if UNITY_2023_1_OR_NEWER
            foreach (var dbg in FindObjectsByType<PandaMafia.Runtime.UI.Equipment.EquipmentDebugUI>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (dbg) dbg.Rebuild();
            }
#else
            foreach (var dbg in FindObjectsOfType<PandaMafia.Runtime.UI.Equipment.EquipmentDebugUI>(true))
            {
                if (dbg) dbg.Rebuild();
            }
#endif

            // 4) HUD — уровень слева сверху
#if UNITY_2023_1_OR_NEWER
            foreach (var hud in FindObjectsByType<HUDLevelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (hud) hud.Refresh();
#else
            foreach (var hud in FindObjectsOfType<HUDLevelUI>(true))
                if (hud) hud.Refresh();
#endif

            // 5) Панель HERO (сам экран характеристик)
#if UNITY_2023_1_OR_NEWER
            foreach (var hero in FindObjectsByType<HeroPageUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (hero) hero.Refresh();
#else
            foreach (var hero in FindObjectsOfType<HeroPageUI>(true))
                if (hero) hero.Refresh();
#endif
        }

        // ======================================================================
        // SHOP (покупка)
        // ======================================================================

        /// <summary>Покупка оружия: списываем золото, кладём id в инвентарь, сохраняем.</summary>
        public bool TryBuyWeapon(WeaponData weapon)
        {
            if (weapon == null) return false;
            if (Player.Gold < weapon.priceGold) return false;

            Player.Gold -= weapon.priceGold;
            Player.AddToInventory(weapon.id);
            Player.Save();
            // Покупка сама по себе не меняет эквип, поэтому Notify не обязателен.
            // Если нужно мгновенно увидеть предмет в правой панели — можно вызвать:
            // NotifyEquipmentChanged();
            return true;
        }

        // ======================================================================
        // EQUIPMENT — экип/снятие (две формы: по Id и по WeaponData)
        // ======================================================================

        // -------- Эквип по строковому id (удобно вызывать из UI списка инвентаря) --------

        public bool TryEquipRightById(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (!Player.EquipRightById(id)) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        public bool TryEquipLeftById(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (!Player.EquipLeftById(id)) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        // -------- Эквип по WeaponData (когда уже есть ссылка на ассет) --------

        public bool TryEquipRight(WeaponData weapon)
        {
            if (weapon == null) return false;
            if (!Player.EquipRightById(weapon.id, weapon)) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        public bool TryEquipLeft(WeaponData weapon)
        {
            if (weapon == null) return false;
            if (!Player.EquipLeftById(weapon.id, weapon)) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        // -------- Снятие --------

        public bool TryUnequipRight()
        {
            if (!Player.UnequipRight()) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        public bool TryUnequipLeft()
        {
            if (!Player.UnequipLeft()) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }

        // -------- Авто-экип одной кнопкой --------
        /// <summary>
        /// Авто-экип:
        /// - TwoHand → кладём в правую (что автоматически займёт обе руки).
        /// - OneHand → сперва правая, если занята — левая.
        /// </summary>
        public bool TryEquipAuto(WeaponData weapon)
        {
            if (weapon == null) return false;

            bool ok;
            if (weapon.handling == HandlingType.TwoHand)
            {
                ok = Player.EquipRightById(weapon.id, weapon);
            }
            else
            {
                var rightEmpty = string.IsNullOrEmpty(Player.RightHandWeaponId);
                ok = rightEmpty
                    ? Player.EquipRightById(weapon.id, weapon)
                    : Player.EquipLeftById(weapon.id, weapon);
            }

            if (!ok) return false;

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            return true;
        }
    }
}

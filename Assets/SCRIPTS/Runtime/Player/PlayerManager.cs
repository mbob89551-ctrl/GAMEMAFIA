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

        // === ВСПОМОГАТЕЛЬНОЕ: текущий вес экипа ===
        private int GetCurrentCarryWeight()
        {
            int w = 0;
            var r = Player?.GetEquippedRight(weaponCatalog);
            var l = Player?.GetEquippedLeft(weaponCatalog);
            if (r) w += Mathf.Max(0, r.weight);
            if (l && l != r) w += Mathf.Max(0, l.weight);
            return w;
        }

        // Пояснение причины отказа (для лога)
        private string ExplainEquipFailure(WeaponData w, PandaMafia.Runtime.Player.HandSlot hand)
        {
            if (w == null) return "weapon is NULL";

            // Требования
            if (!Player.MeetsWeaponRequirements(w)) return "requirements not met";

            // Вес
            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();
            // если в этот слот уже что-то надето, учтем «замену»
            var replacing = hand == PandaMafia.Runtime.Player.HandSlot.Right
                ? Player.GetEquippedRight(weaponCatalog)
                : Player.GetEquippedLeft(weaponCatalog);
            if (replacing) newWeight -= Mathf.Max(0, replacing.weight);

            newWeight += Mathf.Max(0, w.weight);
            if (newWeight > maxCarry) return $"carry limit: {newWeight}/{maxCarry}";

            // Инвентарь (для EquipById сценариев)
            if (!string.IsNullOrEmpty(w.id))
            {
                int copies = Player.CountInInventory(w.id);
                bool sameAsOtherHand =
                    (hand == PandaMafia.Runtime.Player.HandSlot.Right && Player.LeftHandWeaponId == w.id) ||
                    (hand == PandaMafia.Runtime.Player.HandSlot.Left  && Player.RightHandWeaponId == w.id);

                if (sameAsOtherHand && copies <= 0) return "no copy in inventory for second hand";
                if (!sameAsOtherHand && copies <= 0 && (Player.RightHandWeaponId != w.id && Player.LeftHandWeaponId != w.id))
                    return "no item in inventory";
            }

            return "unknown reason";
        }

        // -------- Эквип по ID (правый) --------
        public bool TryEquipRightById(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var w = weaponCatalog ? weaponCatalog.FindById(id) : null;
            if (w == null) { Debug.LogWarning("[Equip] RightById: weapon not found: " + id); return false; }

            // вес
            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();
            var replacing = Player.GetEquippedRight(weaponCatalog);
            if (replacing) newWeight -= Mathf.Max(0, replacing.weight);
            newWeight += Mathf.Max(0, w.weight);
            if (newWeight > maxCarry) { Debug.Log($"[Equip] DENIED (right): carry {newWeight}/{maxCarry}"); return false; }

            if (!Player.MeetsWeaponRequirements(w)) { Debug.Log("[Equip] DENIED (right): requirements"); return false; }

            if (!Player.EquipRightById(id, w))
            {
                Debug.Log("[Equip] DENIED (right): " + ExplainEquipFailure(w, PandaMafia.Runtime.Player.HandSlot.Right));
                return false;
            }

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            Debug.Log($"[Equip] OK right: {w.displayName}  carry={GetCurrentCarryWeight()}/{maxCarry}");
            return true;
        }

        // -------- Эквип по ID (левый) --------
        public bool TryEquipLeftById(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var w = weaponCatalog ? weaponCatalog.FindById(id) : null;
            if (w == null) { Debug.LogWarning("[Equip] LeftById: weapon not found: " + id); return false; }

            // вес
            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();
            var replacing = Player.GetEquippedLeft(weaponCatalog);
            if (replacing) newWeight -= Mathf.Max(0, replacing.weight);
            newWeight += Mathf.Max(0, w.weight);
            if (newWeight > maxCarry) { Debug.Log($"[Equip] DENIED (left): carry {newWeight}/{maxCarry}"); return false; }

            if (!Player.MeetsWeaponRequirements(w)) { Debug.Log("[Equip] DENIED (left): requirements"); return false; }

            if (!Player.EquipLeftById(id, w))
            {
                Debug.Log("[Equip] DENIED (left): " + ExplainEquipFailure(w, PandaMafia.Runtime.Player.HandSlot.Left));
                return false;
            }

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            Debug.Log($"[Equip] OK left: {w.displayName}  carry={GetCurrentCarryWeight()}/{maxCarry}");
            return true;
        }

        // -------- Эквип по ссылке (правый) --------
        public bool TryEquipRight(WeaponData w)
        {
            if (w == null) return false;

            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();
            var replacing = Player.GetEquippedRight(weaponCatalog);
            if (replacing) newWeight -= Mathf.Max(0, replacing.weight);
            newWeight += Mathf.Max(0, w.weight);
            if (newWeight > maxCarry) { Debug.Log($"[Equip] DENIED (right): carry {newWeight}/{maxCarry}"); return false; }

            if (!Player.MeetsWeaponRequirements(w)) { Debug.Log("[Equip] DENIED (right): requirements"); return false; }

            if (!Player.EquipRightById(w.id, w))
            {
                Debug.Log("[Equip] DENIED (right): " + ExplainEquipFailure(w, PandaMafia.Runtime.Player.HandSlot.Right));
                return false;
            }

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            Debug.Log($"[Equip] OK right: {w.displayName}  carry={GetCurrentCarryWeight()}/{maxCarry}");
            return true;
        }

        // -------- Эквип по ссылке (левый) --------
        public bool TryEquipLeft(WeaponData w)
        {
            if (w == null) return false;

            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();
            var replacing = Player.GetEquippedLeft(weaponCatalog);
            if (replacing) newWeight -= Mathf.Max(0, replacing.weight);
            newWeight += Mathf.Max(0, w.weight);
            if (newWeight > maxCarry) { Debug.Log($"[Equip] DENIED (left): carry {newWeight}/{maxCarry}"); return false; }

            if (!Player.MeetsWeaponRequirements(w)) { Debug.Log("[Equip] DENIED (left): requirements"); return false; }

            if (!Player.EquipLeftById(w.id, w))
            {
                Debug.Log("[Equip] DENIED (left): " + ExplainEquipFailure(w, PandaMafia.Runtime.Player.HandSlot.Left));
                return false;
            }

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            Debug.Log($"[Equip] OK left: {w.displayName}  carry={GetCurrentCarryWeight()}/{maxCarry}");
            return true;
        }

        // -------- Авто-экип --------
        public bool TryEquipAuto(WeaponData w)
        {
            if (w == null) return false;

            bool rightEmpty = string.IsNullOrEmpty(Player.RightHandWeaponId);
            // Сначала проверим вес (если будем надевать в правую/левую)
            int maxCarry = Mathf.RoundToInt(Player.GetMaxCarryWeight());
            int newWeight = GetCurrentCarryWeight();

            if (w.handling == HandlingType.TwoHand)
            {
                // двуручное — заменит обе руки
                var r = Player.GetEquippedRight(weaponCatalog);
                var l = Player.GetEquippedLeft(weaponCatalog);
                if (r) newWeight -= Mathf.Max(0, r.weight);
                if (l && l != r) newWeight -= Mathf.Max(0, l.weight);
                newWeight += Mathf.Max(0, w.weight);
            }
            else
            {
                var replacing = rightEmpty ? Player.GetEquippedRight(weaponCatalog)
                                           : Player.GetEquippedLeft(weaponCatalog);
                if (replacing) newWeight -= Mathf.Max(0, replacing.weight);
                newWeight += Mathf.Max(0, w.weight);
            }

            if (newWeight > maxCarry) { Debug.Log($"[Equip] DENIED (auto): carry {newWeight}/{maxCarry}"); return false; }
            if (!Player.MeetsWeaponRequirements(w)) { Debug.Log("[Equip] DENIED (auto): requirements"); return false; }

            bool ok = rightEmpty ? Player.EquipRightById(w.id, w)
                                 : Player.EquipLeftById(w.id, w);

            if (!ok)
            {
                var hand = rightEmpty ? PandaMafia.Runtime.Player.HandSlot.Right
                                      : PandaMafia.Runtime.Player.HandSlot.Left;
                Debug.Log("[Equip] DENIED (auto): " + ExplainEquipFailure(w, hand));
                return false;
            }

            Player.ResolveEquipped(weaponCatalog);
            Player.Save();
            NotifyEquipmentChanged();
            Debug.Log($"[Equip] OK auto: {w.displayName}  carry={GetCurrentCarryWeight()}/{maxCarry}");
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
    }
}

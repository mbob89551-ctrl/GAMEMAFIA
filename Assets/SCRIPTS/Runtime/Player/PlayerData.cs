// =======================================================
// PlayerData — "живое" состояние игрока во время игры.
// НЕ ScriptableObject. Создаётся из HeroData.
// - Атрибуты/уровень/XP/очки
// - HP/Энергия
// - Инвентарь по ID + экип на руки
// - Простые сохранения в PlayerPrefs (локальный тест)
// =======================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using PandaMafia.Data.Shared;
using PandaMafia.Data.Progression;
using PandaMafia.Data.Heroes;
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.Player
{
    public enum HandSlot { Left = 0, Right = 1 }

    public sealed class PlayerData
    {
        // ---- Ссылки на правила/таблицы ----
        private readonly LevelProgression _levels;
        private readonly CombatStats _stats;
        private readonly GameRules _rules;

        // ---- База/атрибуты ----
        public AttributeSet Attributes;
        public int  Level;
        public long Xp;
        public int  UnspentAttributePoints;

        // ---- Ресурсы ----
        public int CurrentHp;
        public int CurrentEnergy;

        // ---- Валюта ----
        public long Gold;

        // ---- Экип (ссылки) ----
        public WeaponData LeftHandWeapon;
        public WeaponData RightHandWeapon;

        // ---- Инвентарь/экип по ID ----
        public readonly List<string> InventoryWeaponIds = new();
        public string RightHandWeaponId = null;
        public string LeftHandWeaponId  = null;

        // ====== НАСТРОЙКА HP ======
        public const int HpPerHealthPoint = 6; // 1 Health = 6 HP

        // Ключ сохранения
        private const string SaveKey = "pm_player_save_v3";

        // ---------- Конструктор ----------
        public PlayerData(HeroData hero)
        {
            _levels = hero.levelProgression;
            _stats  = hero.statRules;
            _rules  = hero.gameRules;

            Attributes = hero.baseAttributes;
            Level   = Mathf.Max(0, hero.startLevel);
            Xp      = Math.Max(0, hero.startXp);
            UnspentAttributePoints = Mathf.Max(0, hero.unspentAttributePoints);

            CurrentEnergy = Mathf.Max(0, hero.startEnergy);

            // HP считаем только из статов (полные HP на старте)
            CurrentHp = GetMaxHp();
        }

        // ---------- Производные ----------
        public int   GetMaxHp()                     => Mathf.Max(0, Attributes.Health * HpPerHealthPoint);
        public float GetMaxCarryWeight()            => _stats.GetMaxCarryWeight(Attributes.Strength);
        public float GetAccuracyBonus()             => _stats.GetAccuracyBonus(Attributes.Accuracy);
        public float GetIncomingDamageMultiplier()  => _stats.GetIncomingDamageMultiplier(Attributes.Stamina);

        // ---------- Уровни/XP ----------
        // ЕДИНСТВЕННАЯ версия AddXp (устраняет CS0111)
        public void AddXp(long amount)
        {
            if (amount <= 0) return;
            Xp += amount;

            while (_levels != null && _levels.TryGetLevel(Level + 1, out var next))
            {
                long totalToNext = _levels.GetTotalXpToReachLevel(Level + 1);
                if (Xp < totalToNext) break;

                Level += 1;

                // Награды за уровень
                Gold += next.goldReward;
                UnspentAttributePoints += next.attributePoints;

                // +1 единица текущего HP за ап (не атрибут, верх ограничен MaxHP)
                CurrentHp = Mathf.Min(GetMaxHp(), CurrentHp + 1);
            }
        }

        // ---------- Требования / Экип ----------
        public bool MeetsWeaponRequirements(WeaponData weapon)
        {
            if (weapon == null) return false;
            var reqs = weapon.requirements;
            for (int i = 0; i < reqs.Count; i++)
            {
                int have = reqs[i].stat switch
                {
                    StatType.Strength => Attributes.Strength,
                    StatType.Health   => Attributes.Health,
                    StatType.Stamina  => Attributes.Stamina,
                    StatType.Accuracy => Attributes.Accuracy,
                    _ => 0
                };
                if (have < reqs[i].value) return false;
            }
            return true;
        }

        public bool CanEquip(WeaponData weapon, HandSlot hand)
        {
            if (weapon == null) return false;
            if (!MeetsWeaponRequirements(weapon)) return false;

            if (weapon.handling == HandlingType.OneHand)
            {
                return (hand == HandSlot.Left  && LeftHandWeapon  == null)
                    || (hand == HandSlot.Right && RightHandWeapon == null);
            }
            else // TwoHand
            {
                return LeftHandWeapon == null && RightHandWeapon == null;
            }
        }

        public bool Equip(WeaponData weapon, HandSlot preferredHand)
        {
            if (!CanEquip(weapon, preferredHand)) return false;

            if (weapon.handling == HandlingType.OneHand)
            {
                if (preferredHand == HandSlot.Left) LeftHandWeapon = weapon;
                else RightHandWeapon = weapon;
            }
            else
            {
                LeftHandWeapon  = weapon;
                RightHandWeapon = weapon;
            }
            return true;
        }

        public void Unequip(HandSlot hand)
        {
            if (hand == HandSlot.Left)
            {
                var w = LeftHandWeapon;
                LeftHandWeapon = null;
                if (w != null && w.handling == HandlingType.TwoHand && RightHandWeapon == w)
                    RightHandWeapon = null;
            }
            else
            {
                var w = RightHandWeapon;
                RightHandWeapon = null;
                if (w != null && w.handling == HandlingType.TwoHand && LeftHandWeapon == w)
                    LeftHandWeapon = null;
            }
        }

        public bool HasAnyWeaponEquipped()
            => LeftHandWeapon != null || RightHandWeapon != null;

        public bool MeetsEquippedWeaponsRequirements()
        {
            WeaponData checkedRef = null;

            if (LeftHandWeapon != null)
            {
                checkedRef = LeftHandWeapon;
                if (!MeetsWeaponRequirements(LeftHandWeapon)) return false;
            }
            if (RightHandWeapon != null && RightHandWeapon != checkedRef)
            {
                if (!MeetsWeaponRequirements(RightHandWeapon)) return false;
            }
            return true;
        }

        public bool CanEnterPvP()
        {
            int maxHp = GetMaxHp();
            if (maxHp <= 0) return false;
            float frac = (float)CurrentHp / maxHp;
            if (frac < _rules.pvpMinHealthPercent) return false;
            if (!HasAnyWeaponEquipped()) return false;
            if (!MeetsEquippedWeaponsRequirements()) return false;
            return true;
        }

        // ---------- PvE энергия ----------
        public bool CanEnterPvE(int energyCost = 10) => CurrentEnergy >= energyCost;
        public bool SpendEnergyForPvE(int energyCost = 10)
        {
            if (!CanEnterPvE(energyCost)) return false;
            CurrentEnergy -= energyCost;
            return true;
        }

        // ---------- Сохранения / Инвентарь ----------
        [Serializable]
        private class SaveModel
        {
            public long gold;
            public int  level;
            public long xp;
            public int  unspent;

            public AttributeSet attrs;
            public int hp;
            public int energy;

            public List<string> inv = new();
            public string rightId;
            public string leftId;
        }

        public void LoadOrInit(long startGold)
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                var json = PlayerPrefs.GetString(SaveKey);
                var data = JsonUtility.FromJson<SaveModel>(json);

                Gold  = data.gold;
                Level = data.level;
                Xp    = data.xp;
                UnspentAttributePoints = data.unspent;

                Attributes    = data.attrs;
                CurrentHp     = data.hp;
                CurrentEnergy = data.energy;

                InventoryWeaponIds.Clear();
                if (data.inv != null) InventoryWeaponIds.AddRange(data.inv);

                RightHandWeaponId = data.rightId;
                LeftHandWeaponId  = data.leftId;
            }
            else
            {
                Gold = startGold;
                Save(); // создать пустое сохранение
            }
        }

        public void Save()
        {
            var model = new SaveModel
            {
                gold    = Gold,
                level   = Level,
                xp      = Xp,
                unspent = UnspentAttributePoints,

                attrs   = Attributes,
                hp      = CurrentHp,
                energy  = CurrentEnergy,

                inv     = new List<string>(InventoryWeaponIds),
                rightId = RightHandWeaponId,
                leftId  = LeftHandWeaponId
            };

            var json = JsonUtility.ToJson(model);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public void ResolveEquipped(WeaponCatalog catalog)
        {
            LeftHandWeapon  = null;
            RightHandWeapon = null;
            if (catalog == null) return;

            if (!string.IsNullOrEmpty(RightHandWeaponId))
                RightHandWeapon = catalog.FindById(RightHandWeaponId);
            if (!string.IsNullOrEmpty(LeftHandWeaponId))
                LeftHandWeapon  = catalog.FindById(LeftHandWeaponId);

            // если двуручное — продублируем
            if (RightHandWeapon != null && RightHandWeapon.handling == HandlingType.TwoHand)
                LeftHandWeapon = RightHandWeapon;
            if (LeftHandWeapon != null && LeftHandWeapon.handling == HandlingType.TwoHand)
                RightHandWeapon = LeftHandWeapon;
        }

        public void AddToInventory(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return;
            InventoryWeaponIds.Add(weaponId);
        }

        // --- Снятие ---
        public bool UnequipRight()
        {
            if (string.IsNullOrEmpty(RightHandWeaponId)) return false;
            InventoryWeaponIds.Add(RightHandWeaponId);
            RightHandWeaponId = string.Empty;
            return true;
        }

        public bool UnequipLeft()
        {
            if (string.IsNullOrEmpty(LeftHandWeaponId)) return false;
            InventoryWeaponIds.Add(LeftHandWeaponId);
            LeftHandWeaponId = string.Empty;
            return true;
        }

        // Удобные геттеры
        public WeaponData GetEquippedRight(WeaponCatalog catalog)
        {
            if (string.IsNullOrEmpty(RightHandWeaponId) || catalog == null) return null;
            return catalog.FindById(RightHandWeaponId);
        }
        public WeaponData GetEquippedLeft(WeaponCatalog catalog)
        {
            if (string.IsNullOrEmpty(LeftHandWeaponId) || catalog == null) return null;
            return catalog.FindById(LeftHandWeaponId);
        }

        // --- Helpers инвентаря ---
        public int CountInInventory(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || InventoryWeaponIds == null) return 0;
            int c = 0;
            for (int i = 0; i < InventoryWeaponIds.Count; i++)
                if (InventoryWeaponIds[i] == weaponId) c++;
            return c;
        }

        public bool RemoveOneFromInventory(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || InventoryWeaponIds == null) return false;
            var idx = InventoryWeaponIds.IndexOf(weaponId);
            if (idx < 0) return false;
            InventoryWeaponIds.RemoveAt(idx);
            return true;
        }

        public void AddOneToInventory(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            InventoryWeaponIds.Add(weaponId);
        }

        // --- EQUIP с учётом копий ---
        public bool EquipRightById(string weaponId, WeaponData weaponData = null)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;

            bool sameAsLeft = LeftHandWeaponId == weaponId;
            int copies = CountInInventory(weaponId);
            if (sameAsLeft && copies <= 0) return false;

            string prev = RightHandWeaponId;
            if (prev == weaponId) return false;

            if (!RemoveOneFromInventory(weaponId)) return false;

            if (!string.IsNullOrEmpty(prev)) AddOneToInventory(prev);

            RightHandWeaponId = weaponId;

            if (weaponData != null && weaponData.handling == HandlingType.TwoHand)
                LeftHandWeaponId = weaponId;

            return true;
        }

        public bool EquipLeftById(string weaponId, WeaponData weaponData = null)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;

            bool sameAsRight = RightHandWeaponId == weaponId;
            int copies = CountInInventory(weaponId);
            if (sameAsRight && copies <= 0) return false;

            string prev = LeftHandWeaponId;
            if (prev == weaponId) return false;

            if (!RemoveOneFromInventory(weaponId)) return false;

            if (!string.IsNullOrEmpty(prev)) AddOneToInventory(prev);

            LeftHandWeaponId = weaponId;

            if (weaponData != null && weaponData.handling == HandlingType.TwoHand)
                RightHandWeaponId = weaponId;

            return true;
        }

        // === Трата поинтов на атрибуты ===
        public bool TrySpendPointOn(StatType stat)
        {
            if (UnspentAttributePoints <= 0) return false;

            switch (stat)
            {
                case StatType.Strength:
                    Attributes.Strength += 1;
                    break;
                case StatType.Stamina:
                    Attributes.Stamina  += 1;
                    break;
                case StatType.Health:
                    Attributes.Health   += 1;
                    CurrentHp += HpPerHealthPoint; // +6 текущих HP
                    CurrentHp  = Mathf.Min(CurrentHp, GetMaxHp());
                    break;
                case StatType.Accuracy:
                    Attributes.Accuracy += 1;
                    break;
                default:
                    return false;
            }

            UnspentAttributePoints -= 1;
            return true;
        }

        // === Прогресс до следующего уровня (для UI) ===
        public (int level, long xp, long xpToNext, float progress) GetLevelProgress()
        {
            if (_levels == null) return (Level, Xp, 1, 1f);

            int nextLevel = Level + 1;
            long totalToNext    = _levels.GetTotalXpToReachLevel(nextLevel);
            long totalToCurrent = _levels.GetTotalXpToReachLevel(Level);

            long gainedThisLevel = Mathf.Max(0, (int)(Xp - totalToCurrent));
            long span            = Mathf.Max(1, (int)(totalToNext - totalToCurrent));
            float p = Mathf.Clamp01((float)gainedThisLevel / span);

            return (Level, Xp, totalToNext, p);
        }

        // === XP за бой ===
        public void AddBattleXp(long damageDone, int enemyLevel)
        {
            if (damageDone <= 0) return;

            // База: 50% при одинаковых уровнях
            float factor = 0.5f;
            int delta = enemyLevel - Level;
            if (delta > 0)      factor += 0.05f * delta; // +5% за уровень врага
            else if (delta < 0) factor += 0.10f * delta; // -10% за уровень (delta отриц.)

            factor = Mathf.Clamp(factor, 0.1f, 2.0f);
            long gain = (long)Mathf.Round(damageDone * factor);
            AddXp(gain);
        }
    }
}

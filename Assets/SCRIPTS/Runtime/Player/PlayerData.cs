// =======================================================
// PlayerData — "живое" состояние игрока во время игры.
// НЕ ScriptableObject. Создаётся из HeroData.
//
// Что умеет:
// - Текущие атрибуты, HP/энергия/XP/уровень/голда.
// - Инвентарь оружия (список ID).
// - Экипировка на две руки через ID (+ разрешение в WeaponData).
// - Проверки допуска в PvP/PvE.
// - Простые сохранения в PlayerPrefs (для локального теста).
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
        private readonly StatRules _stats;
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

        // ---- Экипировка (разрешённые объекты) ----
        public WeaponData LeftHandWeapon;
        public WeaponData RightHandWeapon;

        // ---- Инвентарь/экипировка по ID (для сохранений) ----
        public readonly List<string> InventoryWeaponIds = new();
        public string RightHandWeaponId = null;
        public string LeftHandWeaponId  = null;

        private const string SaveKey = "pm_player_save_v1";

        // ---------- Конструктор ----------
        public PlayerData(HeroData hero)
        {
            _levels = hero.levelProgression;
            _stats  = hero.statRules;
            _rules  = hero.gameRules;

            Attributes             = hero.baseAttributes;
            Level                  = Mathf.Max(0, hero.startLevel);
            Xp                     = Math.Max(0, hero.startXp);
            UnspentAttributePoints = Mathf.Max(0, hero.unspentAttributePoints);

            CurrentEnergy = Mathf.Max(0, hero.startEnergy);
            CurrentHp     = Mathf.Clamp(hero.startLives, 0, GetMaxHp());
        }

        // ---------- Производные ----------
        public int   GetMaxHp()                    => _stats.GetMaxHp(Attributes.Health);
        public float GetMaxCarryWeight()           => _stats.GetMaxCarryWeight(Attributes.Strength);
        public float GetAccuracyBonus()            => _stats.GetAccuracyBonus(Attributes.Accuracy);
        public float GetIncomingDamageMultiplier() => _stats.GetIncomingDamageMultiplier(Attributes.Stamina);

        // ---------- Уровни/XP ----------
        public void AddXp(long amount)
        {
            if (amount <= 0) return;
            Xp += amount;

            while (_levels.TryGetLevel(Level + 1, out var next))
            {
                long totalToNext = _levels.GetTotalXpToReachLevel(Level + 1);
                if (Xp < totalToNext) break;

                Level += 1;
                Gold  += next.goldReward;
                UnspentAttributePoints += next.attributePoints;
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
            public int level;
            public long xp;
            public int unspent;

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
                LeftHandWeapon = catalog.FindById(LeftHandWeaponId);

            // если двуручное — продублируем
            if (RightHandWeapon != null && RightHandWeapon.handling == HandlingType.TwoHand)
                LeftHandWeapon = RightHandWeapon;
            if (LeftHandWeapon != null && LeftHandWeapon.handling == HandlingType.TwoHand)
                RightHandWeapon = LeftHandWeapon;
        }

        public void AddToInventory(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return;
            if (!InventoryWeaponIds.Contains(weaponId))
                InventoryWeaponIds.Add(weaponId);
        }

        public bool EquipRightById(string weaponId, WeaponData resolved)
        {
            if (string.IsNullOrWhiteSpace(weaponId) || resolved == null) return false;
            if (!InventoryWeaponIds.Contains(weaponId)) return false;
            if (!CanEquip(resolved, HandSlot.Right)) return false;

            if (resolved.handling == HandlingType.OneHand)
            {
                RightHandWeapon   = resolved;
                RightHandWeaponId = weaponId;
            }
            else
            {
                RightHandWeapon   = resolved;
                LeftHandWeapon    = resolved;
                RightHandWeaponId = weaponId;
                LeftHandWeaponId  = weaponId;
            }
            return true;
        }

        public bool EquipLeftById(string weaponId, WeaponData resolved)
        {
            if (string.IsNullOrWhiteSpace(weaponId) || resolved == null) return false;
            if (!InventoryWeaponIds.Contains(weaponId)) return false;
            if (!CanEquip(resolved, HandSlot.Left)) return false;

            if (resolved.handling == HandlingType.OneHand)
            {
                LeftHandWeapon   = resolved;
                LeftHandWeaponId = weaponId;
            }
            else
            {
                LeftHandWeapon   = resolved;
                RightHandWeapon  = resolved;
                LeftHandWeaponId  = weaponId;
                RightHandWeaponId = weaponId;
            }
            return true;
        }
    }
}

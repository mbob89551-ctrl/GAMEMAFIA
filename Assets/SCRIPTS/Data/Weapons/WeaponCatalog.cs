// =======================================================
// WeaponCatalog — список всех оружий в проекте + быстрый поиск по id.
// =======================================================
using System.Collections.Generic;
using UnityEngine;

namespace PandaMafia.Data.Weapons
{
    [CreateAssetMenu(
        fileName = "WeaponCatalog",
        menuName = "PandaMafia/Weapons/WeaponCatalog")]
    public class WeaponCatalog : ScriptableObject
    {
        [Tooltip("Сюда перетаскиваем все WeaponData ассеты (пистолеты, автоматы и т.д.).")]
        public List<WeaponData> allWeapons = new List<WeaponData>();

        // Кеш для быстрого поиска по id
        private Dictionary<string, WeaponData> _byId;

        // Собираем кеш при загрузке ассета и при изменении в инспекторе
        private void OnEnable()  => Rebuild();
#if UNITY_EDITOR
        private void OnValidate() => Rebuild();
#endif

        private void Rebuild()
        {
            _byId = new Dictionary<string, WeaponData>();
            if (allWeapons == null) return;

            foreach (var w in allWeapons)
            {
                if (w == null || string.IsNullOrWhiteSpace(w.id)) continue;
                // на случай дубликатов id — последний перезапишет
                _byId[w.id.Trim().ToLowerInvariant()] = w;
            }
        }

                // Вернуть оружие по его строковому id (или null, если не нашли).
        public WeaponData GetById(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return null;
            if (allWeapons == null) return null;

            foreach (var w in allWeapons)
                if (w != null && w.id == weaponId)
                    return w;

            return null;
        }




        /// <summary>Найти оружие по строковому id. Вернет null, если не найдено.</summary>
        public WeaponData FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (_byId == null || _byId.Count == 0) Rebuild();

            _byId.TryGetValue(id.Trim().ToLowerInvariant(), out var weapon);
            return weapon;
        }
    }
}

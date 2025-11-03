// =======================================================
// EquipmentDebugUI — список оружия игрока в панели Equipment.
// Строит элементы из инвентаря и даёт кнопку авто-экипа.
// Безопасен к незаполненным ссылкам: вместо падения пишет предупреждение.
// =======================================================
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.UI.Equipment
{
    public class EquipmentDebugUI : MonoBehaviour
    {
        [Header("Ссылки")]
        public PlayerManager playerManager;
        public WeaponCatalog weaponCatalog;
        public RectTransform content;
        public EquipmentItemUI itemPrefab;

        [Header("Заголовок (опционально)")]
        public TMPro.TMP_Text titleTmp;
        public Text titleLegacy;

        void Awake()
        {
            // Авто-поиск, если забыли назначить
            if (!playerManager)
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            if (!weaponCatalog && playerManager)
                weaponCatalog = playerManager.weaponCatalog;
        }

        void OnEnable()
        {
            Build();
        }

        public void Build()
        {
            // Жёсткая проверка обязательных ссылок
            if (!playerManager || !content || !itemPrefab)
            {
                Debug.LogWarning("[EquipmentDebugUI] Заполните ссылки (PlayerManager, Content, ItemPrefab).");
                return;
            }
            if (!weaponCatalog)
            {
                Debug.LogWarning("[EquipmentDebugUI] WeaponCatalog не назначен. Возьму из PlayerManager, если есть.");
                weaponCatalog = playerManager.weaponCatalog;
                if (!weaponCatalog) return;
            }

            // Очистка контейнера
            for (int i = content.childCount - 1; i >= 0; i--)
                Destroy(content.GetChild(i).gameObject);

            // Обновим заголовок (если надо)
            var count = playerManager.Player?.InventoryWeaponIds?.Count ?? 0;
            if (titleTmp) titleTmp.text = $"Inventory: {count}";
            if (titleLegacy) titleLegacy.text = $"Inventory: {count}";

            if (count == 0)
            {
                // Нечего выводить — но это не ошибка
                return;
            }

            // Построение списка из инвентаря
            foreach (var id in playerManager.Player.InventoryWeaponIds)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;

                var weapon = weaponCatalog.GetById(id) ?? weaponCatalog.FindById(id);
                if (!weapon) continue; // если вдруг id нет в каталоге — пропускаем

                var item = Instantiate(itemPrefab, content);
                // Поддержка одной кнопки авто-экипа или старого варианта с правой/левой
                if (item.TryGetComponent<EquipmentItemUI>(out var ui))
                {
                    // Если у тебя в EquipmentItemUI есть InitAuto — зови его, иначе Init
                    var initAuto = ui.GetType().GetMethod("InitAuto");
                    if (initAuto != null)
                        initAuto.Invoke(ui, new object[] { weapon, playerManager });
                    else
                        ui.Init(weapon, playerManager);
                }
            }
        }
                public void Rebuild()
        {
            // у тебя уже есть метод Build(), который строит список — просто переиспользуем.
            Build();
        }

    }
}

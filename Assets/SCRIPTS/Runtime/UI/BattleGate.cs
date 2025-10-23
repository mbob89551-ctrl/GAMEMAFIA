// =======================================================
// BattleGate — проверка допуска в PvP при нажатии на кнопку Battle.
// Вызывается из OnClick() кнопки.
// Показывает понятное сообщение игроку, если допуск не пройден.
// =======================================================
using UnityEngine;
using UnityEngine.UI;
using TMPro; // если используешь TextMeshPro
using PandaMafia.Runtime.Player;  // PlayerData
using PandaMafia.Data.Weapons;     // WeaponData

public class BattleGate : MonoBehaviour
{
    [Header("Ссылки")]
    public PlayerManager playerManager;     // перетащи объект с PlayerManager
    public GameObject popupPanel;           // панель предупреждения (SetActive)
    public TMP_Text popupText;              // текст предупреждения (TextMeshProUGUI)
    // Если нет TMP, можно: public Text uiText;

    // Вызови этот метод из OnClick() кнопки "Battle"
    public void OnBattlePressed()
    {
        if (playerManager == null || playerManager.Player == null)
        {
            Debug.LogError("BattleGate: нет PlayerManager или Player.");
            return;
        }

        var p = playerManager.Player;

        // Проверка допуска
        if (p.CanEnterPvP())
        {
            // TODO: тут загрузка сцены боя или переход в экран матча
            Debug.Log("PvP OK → переходим в бой!");
            HidePopup();
            return;
        }

        // Если нельзя — соберём понятное сообщение
        string reason = GetFailReason(p);
        ShowPopup(reason);
    }

    private string GetFailReason(PandaMafia.Runtime.Player.PlayerData p)
    {
        // 1) HP-порог
        int maxHp = p.GetMaxHp();
        float frac = (maxHp > 0) ? (float)p.CurrentHp / maxHp : 0f;
        if (frac < 0.8f) // можно спросить GameRules, но фикс 0.8 визуально ок
            return $"Недостаточно здоровья для PvP.\nТекущие HP: {p.CurrentHp}/{maxHp} ({(int)(frac*100)}%). Нужно ≥ 80%.";

        // 2) Оружие
        if (!p.HasAnyWeaponEquipped())
            return "Нужно экипировать оружие.";

        // 3) Требования оружия
        if (!p.MeetsEquippedWeaponsRequirements())
            return "Атрибуты не соответствуют требованиям экипированного оружия.";

        // На всякий случай
        return "Невозможно войти в бой. Проверьте экипировку и здоровье.";
    }

    private void ShowPopup(string msg)
    {
        if (popupPanel != null) popupPanel.SetActive(true);
        if (popupText != null) popupText.text = msg;
        // если используешь обычный Text:
        // if (uiText != null) uiText.text = msg;
    }

    public void HidePopup()
    {
        if (popupPanel != null) popupPanel.SetActive(false);
    }
}

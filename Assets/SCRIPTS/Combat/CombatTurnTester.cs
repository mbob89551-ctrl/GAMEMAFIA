using UnityEngine;
using PandaMafia.Runtime.Player;
using PandaMafia.Runtime.Combat;
using PandaMafia.Data.Weapons;
using PandaMafia.Data.Shared;

public class CombatTurnTester : MonoBehaviour
{
    [Header("Links")]
    public PlayerManager playerManager;   // перетащи из Canvas
    public CombatStats rules;             // перетащи CombatStats.asset

    [Header("Enemy (dummy)")]
    [Min(0)] public int enemyLevel = 1;
    [Min(0)] public int enemyStamina = 4;
    [Min(0)] public int enemyHp = 50;

    [Header("Geometry")]
    public float distance = 6f;
    public Vector2 aimDir = new Vector2(1, 0);
    public Vector2 dodgeDir = new Vector2(-1, 0);

    [Header("Debug")]
    public int randomSeed = 12345;

    [ContextMenu("Simulate Turn")]
    public void SimulateTurn()
    {
        if (!playerManager || rules == null)
        {
            Debug.LogWarning("[TurnTest] Нет ссылок на PlayerManager или CombatStats.");
            return;
        }

        var p = playerManager.Player;
        var w = p.GetEquippedRight(playerManager.weaponCatalog);
        if (w == null)
        {
            Debug.LogWarning("[TurnTest] В правой руке нет оружия.");
            return;
        }

        var rng = new System.Random(randomSeed);
        var burst = CombatMath.FireBurst(
            rules,
            w,
            shooterAccuracy: p.Attributes.Accuracy,
            distance: distance,
            aimDir: aimDir,
            dodgeDir: dodgeDir,
            targetStamina: enemyStamina,
            rng: rng
        );

        // наносим урон боту
        enemyHp = Mathf.Max(0, enemyHp - burst.damageTotal);

        // начисляем XP за бой из нанесённого урона
        p.AddBattleXp(burst.damageTotal, enemyLevel);
        p.Save();

        Debug.Log($"[TurnTest] {w.displayName}: shots={burst.shots} hits={burst.hits} dmg={burst.damageTotal}  " +
                  $"(head={burst.headHits}, torso={burst.torsoHits}, legs={burst.legHits})  EnemyHP={enemyHp}");

        // Обновим UI уровней/поинтов/HP
        playerManager.SendMessage("NotifyEquipmentChanged", SendMessageOptions.DontRequireReceiver);
    }
}

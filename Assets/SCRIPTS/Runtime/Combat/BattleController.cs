// =======================================================
// BattleController — раунд/таймер + кнопки стрельбы/уворота.
// - 60→40→30 сек на ходы (слайдер + текст)
// - Кнопки: Shoot Left/Center/Right и Dodge Left/Center/Right
// - Если у игрока два пистолета — по нажатию стреляет обеими руками.
// - Работает, даже если враг создаётся позднее (через SetEnemy).
// Требуются: CombatStats, WeaponData, EnemyDummy, CombatMath.FireBurst
// =======================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

using PandaMafia.Data.Shared;      // CombatStats
using PandaMafia.Data.Weapons;     // WeaponData
using PandaMafia.Runtime.Player;   // PlayerManager
using PandaMafia.Runtime.Combat;   // CombatMath

namespace PandaMafia.Runtime.Combat
{
    public class BattleController : MonoBehaviour
    {
        [Header("Ссылки на данные")]
        [SerializeField] private CombatStats rules;             // CombatStats.asset
        [SerializeField] private WeaponData  fallbackWeapon;    // на случай отсутствия PlayerManager

        [Header("Сцена / участники")]
        [SerializeField] private EnemyDummy enemy;              // может прийти позже через SetEnemy()

        [Header("UI: HP (необязательно)")]
        [SerializeField] private Slider           playerHpBar;
        [SerializeField] private Slider           enemyHpBar;
        [SerializeField] private TextMeshProUGUI  logText;

        [Header("UI: Таймер хода")]
        [SerializeField] private Slider           turnTimerBar;     // 0..1
        [SerializeField] private TextMeshProUGUI  turnTimerText;    // секунды

        [Header("UI: Кнопки стрельбы")]
        [SerializeField] private Button shootLeftBtn;
        [SerializeField] private Button shootCenterBtn;
        [SerializeField] private Button shootRightBtn;

        [Header("UI: Кнопки уворота")]
        [SerializeField] private Button dodgeLeftBtn;
        [SerializeField] private Button dodgeCenterBtn;
        [SerializeField] private Button dodgeRightBtn;

        [Header("UI: Прочие кнопки (опционально)")]
        [SerializeField] private Button fireNowBtn;
        [SerializeField] private Button clearBtn;

        [Header("UI: Плюсики у стрелков (опционально)")]
        [SerializeField] private TextMeshProUGUI shootLeftPlus;
        [SerializeField] private TextMeshProUGUI shootCenterPlus;
        [SerializeField] private TextMeshProUGUI shootRightPlus;

        [Header("Параметры ходов (сек)")]
        [SerializeField] private float firstTurnSeconds  = 60f;
        [SerializeField] private float secondTurnSeconds = 40f;
        [SerializeField] private float otherTurnSeconds  = 30f;

        [Header("Стрельба из двух рук")]
        [SerializeField] private bool fireBothHandsIfPossible = true;

        private PlayerManager _pm;
        private System.Random _rng;

        // Примитивный HP игрока (для индикатора)
        private int _playerHpMax = 36;
        private int _playerHpCur = 36;

        // Состояние таймера
        private int   _turnIndex   = 0;    // 0,1,2...
        private float _turnTime    = 0f;   // длительность текущего хода
        private float _timeLeft    = 0f;   // осталось сек
        private bool  _turnRunning = false;

        // Текущее направление прицеливания / уворота
        private Vector2 _aimDir   = Vector2.right;
        private Vector2 _dodgeDir = Vector2.zero;

        private void Awake()
        {
#if UNITY_2023_1_OR_NEWER
            _pm = FindFirstObjectByType<PlayerManager>();
#else
            _pm = FindObjectOfType<PlayerManager>();
#endif
            _rng = new System.Random(12345);

            // Инициализация HP баров (если заданы)
            if (playerHpBar)
            {
                playerHpBar.minValue = 0;
                playerHpBar.maxValue = _playerHpMax;
                playerHpBar.value    = _playerHpCur;
            }
            // enemyHpBar синхронизируем сразу, если враг уже в сцене/назначен
            TrySyncEnemyHpBar();

            // Подпишем кнопки
            if (shootLeftBtn)   shootLeftBtn.onClick.AddListener(() => OnShootDir(Vector2.left));
            if (shootCenterBtn) shootCenterBtn.onClick.AddListener(() => OnShootDir(Vector2.right));
            if (shootRightBtn)  shootRightBtn.onClick.AddListener(() => OnShootDir(new Vector2(1f, 0.25f)));

            if (dodgeLeftBtn)   dodgeLeftBtn.onClick.AddListener(() => OnDodgeDir(Vector2.left));
            if (dodgeCenterBtn) dodgeCenterBtn.onClick.AddListener(() => OnDodgeDir(Vector2.zero));
            if (dodgeRightBtn)  dodgeRightBtn.onClick.AddListener(() => OnDodgeDir(Vector2.right));

            if (fireNowBtn) fireNowBtn.onClick.AddListener(FireNow);
            if (clearBtn)   clearBtn.onClick.AddListener(ClearSelections);

            UpdateInteractable();
        }

        private void Start()
        {
            // Если враг уже существует в сцене (например, заспавнен внешним кодом до нас) — подцепим.
            if (enemy == null)
                enemy = FindObjectOfType<EnemyDummy>();

            TrySyncEnemyHpBar();
            StartTurn(); // запуск первого хода
        }

        private void Update()
        {
            if (!_turnRunning) return;

            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                UpdateTurnUI();
                EndTurn();
                return;
            }
            UpdateTurnUI();
        }

        // === Публичный хук: назначение врага после спавна ===
        public void SetEnemy(EnemyDummy e)
        {
            enemy = e;
            TrySyncEnemyHpBar();
            UpdateInteractable();
        }

        private void TrySyncEnemyHpBar()
        {
            if (!enemyHpBar || enemy == null) return;

            enemyHpBar.minValue = 0;
            enemyHpBar.maxValue = enemy.maxHp;
            enemyHpBar.value    = enemy.currentHp;
        }

        private void UpdateInteractable()
        {
            bool hasEnemy = enemy != null;

            if (shootLeftBtn)   shootLeftBtn.interactable   = hasEnemy;
            if (shootCenterBtn) shootCenterBtn.interactable = hasEnemy;
            if (shootRightBtn)  shootRightBtn.interactable  = hasEnemy;

            if (dodgeLeftBtn)   dodgeLeftBtn.interactable   = hasEnemy;
            if (dodgeCenterBtn) dodgeCenterBtn.interactable = hasEnemy;
            if (dodgeRightBtn)  dodgeRightBtn.interactable  = hasEnemy;

            if (fireNowBtn) fireNowBtn.interactable = hasEnemy;
        }

        // === Таймер ===
        private void StartTurn()
        {
            _turnTime = (_turnIndex == 0) ? firstTurnSeconds
                      : (_turnIndex == 1) ? secondTurnSeconds
                      : otherTurnSeconds;

            _timeLeft = _turnTime;
            _turnRunning = true;
            UpdateTurnUI();
        }

        private void EndTurn()
        {
            _turnRunning = false;
            _turnIndex++;

            // Автоматически новый ход.
            StartTurn();
        }

        private void ResetTurnTimer()
        {
            _timeLeft = _turnTime;
            UpdateTurnUI();
        }

        private void UpdateTurnUI()
        {
            if (turnTimerBar)
                turnTimerBar.value = (_turnTime <= 0.0001f) ? 0f : (_timeLeft / _turnTime);

            if (turnTimerText)
                turnTimerText.text = Mathf.CeilToInt(_timeLeft).ToString();
        }

        // === Кнопки выбора ===
        public void OnShootDir(Vector2 dir)
        {
            _aimDir = dir.normalized;
            MarkPlusForDir(_aimDir); // “+” на нужной кнопке
        }

        public void OnDodgeDir(Vector2 dir)
        {
            _dodgeDir = dir.normalized;
            if (enemy) enemy.dodgeDir = _dodgeDir;
        }

        private void FireNow()
        {
            if (!enemy) { AppendLog("<color=#f66>Нет цели</color>"); return; }
            DoPlayerBurst(_aimDir);

            // Сброс выделений и таймера под новый ход
            ClearSelections();
            ResetTurnTimer();
        }

        private void ClearSelections()
        {
            _aimDir = Vector2.right;
            _dodgeDir = Vector2.zero;

            if (shootLeftPlus)   shootLeftPlus.text   = "L+";
            if (shootCenterPlus) shootCenterPlus.text = "C+";
            if (shootRightPlus)  shootRightPlus.text  = "R+";
        }

        private void MarkPlusForDir(Vector2 dir)
        {
            if (!shootLeftPlus && !shootCenterPlus && !shootRightPlus) return;

            // По умолчанию — сброс
            if (shootLeftPlus)   shootLeftPlus.text   = "L+";
            if (shootCenterPlus) shootCenterPlus.text = "C+";
            if (shootRightPlus)  shootRightPlus.text  = "R+";

            // Помечаем выбранную
            Vector2 d = dir.normalized;
            if (Vector2.Dot(d, Vector2.left) > 0.9f && shootLeftPlus)        shootLeftPlus.text   = "L++";
            else if (Vector2.Dot(d, Vector2.right) > 0.9f && shootCenterPlus) shootCenterPlus.text = "C++";
            else if (shootRightPlus)                                           shootRightPlus.text  = "R++";
        }

        // === Логика выстрела ===
        private void DoPlayerBurst(Vector2 aimDir)
        {
            if (rules == null) { Debug.LogError("[BattleController] Rules (CombatStats) не назначены."); return; }
            if (enemy == null) { AppendLog("<color=#f66>Цель ещё не готова</color>"); return; }

            var weapons = GetWeaponsForShot();
            if (weapons.Count == 0)
            {
                AppendLog("<color=#f66>Нет оружия для выстрела</color>");
                return;
            }

            float dist  = enemy.distance;
            Vector2 dodge = (_dodgeDir.sqrMagnitude > 0.0001f) ? _dodgeDir : enemy.dodgeDir;
            int shooterAcc = GetPlayerAccuracy();

            int totalDmg = 0, totalHits = 0, head=0, torso=0, legs=0;

            foreach (var w in weapons)
            {
                var res = CombatMath.FireBurst(
                    rules,
                    w,
                    shooterAcc,
                    dist,
                    aimDir,
                    dodge,
                    enemy.stamina,
                    _rng
                );

                totalDmg  += res.damageTotal;
                totalHits += res.hits;
                head += res.headHits; torso += res.torsoHits; legs += res.legHits;

                AppendLog($"[Burst] {w.displayName} dir={DirName(aimDir)} hits={res.hits} dmg={res.damageTotal} (H{res.headHits}/T{res.torsoHits}/L{res.legHits})");
            }

            enemy.ApplyDamage(totalDmg);
            if (enemyHpBar) enemyHpBar.value = enemy.currentHp;

            AppendLog($"⇒ TOTAL: hits={totalHits}, dmg={totalDmg}  HP={enemy.currentHp}/{enemy.maxHp}  (H{head}/T{torso}/L{legs})");

            if (enemy.IsDead)
                AppendLog("<color=#ff5555>Враг повержен!</color>");
        }

        private static string DirName(Vector2 d)
        {
            d = d.normalized;
            if (Vector2.Dot(d, Vector2.left)  > 0.9f) return "Left";
            if (Vector2.Dot(d, Vector2.right) > 0.9f) return "Center";
            return "Right";
        }

        // Список оружий (обе руки, если можно) + лимит по количеству выстрелов за ход
        private List<WeaponData> GetWeaponsForShot()
        {
            var list = new List<WeaponData>(2);

            if (_pm != null && _pm.Player != null)
            {
                var right = _pm.Player.GetEquippedRight(_pm.weaponCatalog);
                var left  = _pm.Player.GetEquippedLeft (_pm.weaponCatalog);

                if (fireBothHandsIfPossible)
                {
                    if (right != null) list.Add(right);
                    if (left  != null && left != right) list.Add(left);
                }
                else
                {
                    if (right != null) list.Add(right);
                    else if (left != null) list.Add(left);
                }
            }

            if (list.Count == 0 && fallbackWeapon != null)
                list.Add(fallbackWeapon);

            // Ограничим число «стволов выстрела» логикой будущих ходов (пока = 2 максимум)
            int maxShots = Mathf.Max(1, 2);
            if (list.Count > maxShots) list.RemoveRange(maxShots, list.Count - maxShots);

            return list;
        }

        private int GetPlayerAccuracy()
        {
            if (_pm != null && _pm.Player != null)
                return Mathf.Max(0, _pm.Player.Attributes.Accuracy);
            return 10;
        }

        private void AppendLog(string line)
        {
            Debug.Log(line);
            if (!logText) return;

            if (logText.text.Length > 900)
                logText.text = string.Empty;

            logText.text += line + "\n";
        }
    }
}

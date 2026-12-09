using UnityEngine;

// Баланс Skeleton Shieldbearer (Финал, Tamerlan). Ассет: Assets/Team/Tamerlan/Shieldbearer.asset.
// Здоровье, урон касанием, очки и зрение — из EnemyStats; здесь числа патруля, щита и удара.
[CreateAssetMenu(menuName = "Dungeon Knight/Shieldbearer Stats", fileName = "Shieldbearer")]
public class ShieldbearerStats : EnemyStats
{
    [Header("Patrol")]
    public float patrolSpeed;
    [Tooltip("Сколько стоит на краю платформы перед разворотом (сек).")]
    public float waitAtPoint;

    [Header("Guard / Advance")]
    [Tooltip("Увидел игрока — сколько стоит на месте щитом к нему (сек).")]
    public float guardTime;
    [Tooltip("Скорость, с которой идёт на игрока со щитом.")]
    public float advanceSpeed;
    [Tooltip("Сколько секунд помнит игрока, которого больше не видит.")]
    public float loseSightTime;
    [Tooltip("Игрок перепрыгнул за спину — через сколько секунд развернётся. Это окно для выстрела сзади.")]
    public float turnTime;
    [Tooltip("С какого расстояния по X начинает замах.")]
    public float attackRange;

    [Header("Attack")]
    [Tooltip("Замах: щит опущен, мигает красным, «!» (сек). 0 = нечестный удар без предупреждения.")]
    public float windUp;
    [Tooltip("Сколько длится удар (сек).")]
    public float swingTime;
    [Tooltip("Дальность удара от центра врага.")]
    public float swingReach;
    public int swingDamage;
    [Tooltip("После удара стоит открытым — окно для игрока (сек).")]
    public float recoverTime;
}

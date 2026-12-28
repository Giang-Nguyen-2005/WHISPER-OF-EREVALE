using UnityEngine;

[CreateAssetMenu(fileName ="NewEnemyData", menuName= "Combat/EnemyData")]
public class EnemyData : ActorData
{
    [Header("Combat Stats")]
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;
    public int contactDamage = 10;
    [Tooltip("Off for fodder that must die in the same number of shots on every stage.")]
    public bool healthScalesWithStage = true;
     public CameraShakeData shakeData;
}
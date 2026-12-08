using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    public int animationID;
    public Sprite weaponIcon;
    public abstract void Attack();
    public abstract void Setup(PlayerManager player);
    public virtual void StopAttack() { }
    public virtual void OnUnequip() => StopAttack();
    public virtual void OnAnimationAttackEvent() { }
}

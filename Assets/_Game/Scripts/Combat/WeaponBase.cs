using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    public int animationID;
    public Sprite weaponIcon;
    public abstract void Attack();
    public abstract void Setup(PlayerManager player);
    public virtual void StopAttack() { }
    public virtual void OnUnequip() => StopAttack();
    /// <summary>Put away for, or right after, a dash thrust. Unlike OnUnequip, work in progress may carry on.</summary>
    public virtual void OnDashSwap() => OnUnequip();
    public virtual void OnAnimationAttackEvent() { }
}

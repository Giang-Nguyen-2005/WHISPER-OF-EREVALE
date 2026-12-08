using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Bullet : MonoBehaviour, IPoolable
{
    
    private float totalDamage;
    private float bulletSpeed;
    private float lifeTime;
    private LayerMask ignoreLayer;
    private CameraShakeData shakeData;
    private VongAmCombat markOwner;
    private bool hostile;

    public void Init(float damage, float speed,LayerMask target, float life,CameraShakeData shake = null, VongAmCombat markSource = null)
    {   
        this.bulletSpeed =speed;
        this.totalDamage =damage;
        this.ignoreLayer=target;
        this.lifeTime =life;
        this.shakeData = shake;
        markOwner = markSource;
        hostile = (target.value & LayerMask.GetMask("TargetSpear")) != 0;
        CancelInvoke();
        Invoke("Deactivate", lifeTime);
    }
    public void OnSpawn()
    {
        CancelInvoke();
        bulletSpeed = totalDamage = 0f;
        shakeData = null;
        markOwner = null;
        hostile = false;
    }
    private void OnDisable() => CancelInvoke();
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!GameManager.AllowsGameplay) return;
        if (((1 << other.gameObject.layer) & ignoreLayer) != 0) return;
        if (other.TryGetComponent(out IDamageable hitTarget))// nếu trúng đứa có IDamageable thì true
        {
            if (other.CompareTag("Player") && shakeData != null)
            {
                PlayerEvents.OnPlayerHit?.Invoke(shakeData);
            }
            hitTarget.TakeDamage(Mathf.RoundToInt(totalDamage));
            EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
            if (markOwner != null) markOwner.GetComponent<ElementalSkills>()?.PlayEffect("GunHit", other.ClosestPoint(transform.position));
            if (markOwner != null && enemy != null && !enemy.IsDead) markOwner.ApplyMark(enemy);
            Deactivate();
        }
        
    }
    void Deactivate()
    {
        CancelInvoke();// // hủy lệnh đếm ngược Invoke ở trên (để tránh thu hồi nhầm lần nữa)
        gameObject.SetActive(false);//đồng thời tắt active của viên đạn
    }


    // Update is called once per frame
    void Update()
    {
        if (!GameManager.AllowsGameplay) return;
        float multiplier = hostile && AmmoLoadout.Instance != null ? AmmoLoadout.Instance.SteamMultiplier(transform.position) : 1f;
        transform.position += transform.right * bulletSpeed * multiplier * Time.deltaTime;
    }
}

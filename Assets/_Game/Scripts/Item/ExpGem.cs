using UnityEngine;

public class ExpGem : MonoBehaviour, IPoolable
{
    public int expAmount = 10;
    public float moveSpeed = 5f;
    private Transform targetPlayer;
    private bool isBeingPulled;
    private int defaultExperience;
    private void Awake() => defaultExperience = expAmount;
    public void OnSpawn() { isBeingPulled = false; targetPlayer = null; expAmount = defaultExperience; }
    public void SetReward(int amount) => expAmount = Mathf.Max(0, amount);
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.AllowsGameplay && other.CompareTag("Player"))
        { BeginPull(other.transform); }
    }
    public void BeginPull(Transform target)
    {
        if (!GameManager.AllowsGameplay || target == null || isBeingPulled) return;
        targetPlayer = target; isBeingPulled = true;
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay || !isBeingPulled || targetPlayer == null) return;
        transform.position = Vector2.MoveTowards(transform.position, targetPlayer.position, moveSpeed * Time.deltaTime);
        if (Vector2.Distance(transform.position, targetPlayer.position) < 0.15f) Collect();
    }
    private void Collect()
    {
        if (!GameManager.AllowsGameplay) return;
        isBeingPulled = false;
        if (targetPlayer.TryGetComponent(out UltimateController ultimate)) ultimate.AddMana(5);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.gemCollectSFX);
        gameObject.SetActive(false);
        // XP may open the upgrade panel; complete the rest of this pickup first.
        ExperienceManager.Instance.AddExperience(expAmount);
    }
}

using UnityEngine;

public class CampHub : MonoBehaviour
{
    public CampaignCatalog campaign;
    public Rigidbody2D avatar;
    public Animator animator;
    public Transform shop, gate;
    public AudioSource music, sound;
    public CampArtistWorld artistWorld;
    public bool useInteractionAreas;
    public Rect shopArea, gateArea;
    public Vector2 initialFacing = Vector2.down;
    private CampHubUI ui;
    private bool gateActivating;
    private Vector2 facing = Vector2.down;
    private void Start()
    {
        Time.timeScale = 1f; ui = GetComponent<CampHubUI>();
        facing = initialFacing;
        PlayerProfile.ApplyDisplay(PlayerProfile.Current.fullscreen);
        if (animator != null) animator.SetInteger("WeaponType", 0);
        ApplyAudio();
    }
    private void Update()
    {
        bool guideOpen = HowToPlayGuideUI.IsOpen;
        if (!guideOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            if (gateActivating) { gateActivating = false; artistWorld.CancelPortal(); }
            else if (ui.Open) ui.Close(); else ui.ShowSettings();
        }
        bool blocked = ui.Open || guideOpen || gateActivating;
        Vector2 input = blocked ? Vector2.zero : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        if (input.sqrMagnitude > 0f) facing = input;
        if (animator != null)
        {
            animator.SetFloat("Speed", input.magnitude * 3.3f); animator.SetFloat("InputX", facing.x * 0.5f); animator.SetFloat("InputY", facing.y * 0.5f);
        }
        float shopDistance = Vector2.Distance(avatar.position, shop.position), gateDistance = Vector2.Distance(avatar.position, gate.position);
        bool nearShop = useInteractionAreas ? shopArea.Contains(avatar.position) : shopDistance <= 1.8f && shopDistance <= gateDistance;
        bool nearGate = !nearShop && (useInteractionAreas ? gateArea.Contains(avatar.position) : gateDistance <= 1.8f);
        if (artistWorld != null) artistWorld.MerchantNearby(nearShop);
        ui.SetPrompt(ui.Open || guideOpen ? "" : gateActivating ? "THE GATE IS OPENING...  |  ESC CANCEL" : nearShop ? "E  -  TALK TO THE CAMP MERCHANT" : nearGate ? "E  -  CHOOSE YOUR DESTINATION" : "WASD  MOVE   |   E  INTERACT   |   H  GUIDE   |   ESC  SETTINGS");
        if (!blocked && Input.GetKeyDown(KeyCode.E))
        {
            if (nearShop) ui.ShowShop();
            else if (nearGate)
            {
                if (artistWorld == null) ui.ShowStages();
                else { gateActivating = true; artistWorld.ActivatePortal(() => { gateActivating = false; ui.ShowStages(); }); }
            }
        }
    }
    private void FixedUpdate()
    {
        if (avatar == null || ui == null) return;
        avatar.linearVelocity = ui.Open || HowToPlayGuideUI.IsOpen || gateActivating ? Vector2.zero : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized * 3.3f;
    }
    public void ApplyAudio()
    {
        var profile = PlayerProfile.Current; AudioListener.volume = profile.masterVolume;
        PlayerProfile.ApplyAudio(profile.masterVolume, profile.musicVolume, profile.sfxVolume);
        if (music != null) music.volume = profile.musicVolume;
        if (sound != null) sound.volume = profile.sfxVolume;
    }
    public void PurchaseSound() { if (sound != null && campaign.purchaseSound != null) sound.PlayOneShot(campaign.purchaseSound); }
}

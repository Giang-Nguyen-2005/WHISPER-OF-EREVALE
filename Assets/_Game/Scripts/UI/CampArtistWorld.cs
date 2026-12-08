using System;
using UnityEngine;

public class CampArtistWorld : MonoBehaviour
{
    public CampSpriteAnimation merchant, portalActivation;
    public Vector2 nativeSize = new Vector2(896, 576);
    public int sourceInstanceCount;
    private bool greeted;
    public void MerchantNearby(bool nearby)
    {
        if (merchant != null && greeted != nearby) merchant.Play(nearby ? "merchant_npc_greet" : "merchant_npc_idle");
        greeted = nearby;
    }
    public void ActivatePortal(Action finished)
    {
        if (portalActivation == null) { finished(); return; }
        portalActivation.PlayOnce("portal_activate", finished);
    }
    public void CancelPortal() { if (portalActivation != null) portalActivation.CancelOnce(); }
}

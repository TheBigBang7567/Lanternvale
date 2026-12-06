using UnityEngine;

/// <summary>
/// A volume of canopy shade. Shade blocks day regen (design doc §4, §20.2).
///
/// Nothing reads it yet. The day/night and campfire systems will call Contains(position)
/// in later build steps. Shade is atmosphere, not a cost — it changes what you see,
/// not what you have (§4).
///
/// SETUP
///   Add to any GameObject. It adds a box trigger, which you can resize in the Inspector.
///   KapreTree adds one automatically under its crown.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ShadeZone : MonoBehaviour
{
    private BoxCollider box;

    private void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    /// <summary>
    /// True if a world-space point is inside this shade volume.
    /// A plain maths check: no physics query, so it is cheap to call every frame.
    /// </summary>
    public bool Contains(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint) - box.center;
        Vector3 half = box.size * 0.5f;

        return Mathf.Abs(local.x) <= half.x
            && Mathf.Abs(local.y) <= half.y
            && Mathf.Abs(local.z) <= half.z;
    }
}

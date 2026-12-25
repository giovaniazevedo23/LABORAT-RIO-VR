using UnityEngine;

public class CombatZoneManager : MonoBehaviour
{
    private void Awake()
    {
        LabVR_HUDBuilder.PurgeAllLegacyStructures();
        Destroy(this);
    }

    public static GameObject BuildCombatZone(GameObject root = null)
    {
        return null;
    }
}

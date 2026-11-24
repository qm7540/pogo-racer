using UnityEngine;

[CreateAssetMenu(fileName = "GunData", menuName = "Pogo/Gun Data")]
public class GunData : ScriptableObject
{
    public float fireRate = 2f;     // shots per second
    public float damage = 50f;
    public int   maxBullets = 5;
}

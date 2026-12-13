using UnityEngine;

[CreateAssetMenu(menuName = "Tower of Desire/Boss")]
public class BossDefinition : ScriptableObject
{
    public string displayName;
    public string universe;
    public Color accent = Color.white;
    public float speed = 1.2f;
    public float maxHealth = 1000;
    public int baseDamage = 1;
    public float framesPerSecond = 9;
    public bool nativeFacingLeft;
    public float visualScale = .6f;
    public Sprite[] walkFrames;
}

using UnityEngine;

public class BossWalker : MonoBehaviour
{
    public BossDefinition definition;
    public SpriteRenderer visual;
    public float Health { get; private set; }
    public int NextWaypoint { get; private set; }
    public float DistanceTravelled { get; private set; }
    public bool Finished { get; private set; }
    public int FrameIndex { get; private set; }
    public BossAbilityController Ability { get; private set; }
    public Vector3[] RoutePoints => points;
    Vector3[] points;
    float animationTime;
    PrototypeGame game;
    public void Initialize(BossDefinition data, Vector3[] route, PrototypeGame owner)
    {
        definition = data; points = route; game = owner;
        Health = data.maxHealth; NextWaypoint = 1;
        transform.position = points[0];
        visual.sprite = data.walkFrames[0];
        visual.transform.localScale = Vector3.one * data.visualScale;
        var shadow=transform.Find("Shadow");
        if(shadow)shadow.localScale=Vector3.one*(.55f*data.visualScale/.6f);
        visual.flipX = data.nativeFacingLeft;
        var profile=owner?BossAbilityCatalog.For(data):null;
        if(profile!=null)
        {
            Ability=gameObject.AddComponent<BossAbilityController>();Ability.Initialize(this,owner,profile);
        }
    }
    public void Tick(float dt)
    {
        if (Finished || dt <= 0) return;
        float movementTime = game ? game.TowerMovementDelta(this, dt) : dt;
        float budget = Ability && Ability.BlocksMovement ? 0 : definition.speed * movementTime;
        while (budget > 0 && NextWaypoint < points.Length)
        {
            var delta = points[NextWaypoint] - transform.position;
            float distance = delta.magnitude;
            if (Mathf.Abs(delta.x) > .001f) visual.flipX = (delta.x < 0) ^ definition.nativeFacingLeft;
            float step = Mathf.Min(budget, distance);
            transform.position = Vector3.MoveTowards(transform.position, points[NextWaypoint], step);
            DistanceTravelled += step; budget -= step;
            if (distance <= step + .00001f) NextWaypoint++;
        }
        animationTime += dt;
        FrameIndex = (int)(animationTime * definition.framesPerSecond) % definition.walkFrames.Length;
        visual.sprite = definition.walkFrames[FrameIndex];
        if(Ability && Ability.OverrideSprite)visual.sprite=Ability.OverrideSprite;
        visual.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 20);
        if (NextWaypoint >= points.Length)
        {
            Finished = true;
            if (game) game.ReachTower(this);
        }
    }
    public void Damage(float amount)
    {
        if (Finished) return;
        if(Ability)amount=Ability.FilterDamage(Mathf.Max(0,amount));
        Health = Mathf.Max(0, Health - amount);
        if(Health>0 && Ability)Ability.OnHealthChanged();
        if (Health <= 0) { Finished = true; if (game) game.Defeat(this); }
    }
    void Update()
    {
        if(!game || !game.Running)return;
        float dt=game.Paused?0:Time.deltaTime*game.Speed;
        if(Ability)Ability.Tick(dt);Tick(dt);
    }
}

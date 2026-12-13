using UnityEngine;

public class AizenDecoy : MonoBehaviour
{
    public BossAbilityController owner;
    public SpriteRenderer visual;
    public bool Alive { get; private set; }=true;
    public int HitsAbsorbed { get; private set; }
    public float RemainingLifetime=>Mathf.Max(0,owner.Profile.cloneLifetime-elapsed);
    PrototypeGame game;
    BossWalker original;
    Vector3[] route;
    int next;
    float elapsed,side;
    public void Initialize(BossAbilityController ability,PrototypeGame controller,float offset)
    {
        owner=ability;game=controller;original=ability.Owner;route=original.RoutePoints;next=original.NextWaypoint;side=offset;
        transform.position=original.transform.position+Offset;
        visual=PrototypeArt.Renderer("Illusion sprite",transform,original.definition.walkFrames[0],original.visual.sortingOrder,new Color(.75f,.7f,1,.8f));
        visual.transform.localScale=Vector3.one*original.definition.visualScale;
        game.Decoys.Add(this);
    }
    void Update()
    {
        if(!Alive || !game || !game.Running || game.Paused || !original)return;
        float dt=Time.deltaTime*game.Speed;elapsed+=dt;
        if(RemainingLifetime<=0){Dismiss();return;}
        if(next<route.Length)
        {
            Vector3 goal=route[next]+Offset;
            if(Mathf.Abs(goal.x-transform.position.x)>.001f)visual.flipX=(goal.x<transform.position.x)^original.definition.nativeFacingLeft;
            transform.position=Vector3.MoveTowards(transform.position,goal,original.definition.speed*dt);
            if(Vector3.Distance(transform.position,goal)<.001f)next++;
        }
        visual.sprite=original.definition.walkFrames[(int)(elapsed*original.definition.framesPerSecond)%original.definition.walkFrames.Length];
        visual.sortingOrder=1000-Mathf.RoundToInt(transform.position.y*20);
    }
    Vector3 Offset=>Vector3.right*side+Vector3.up*(side>0?.12f:-.12f);
    public void Hit()
    {
        if(!Alive)return;
        HitsAbsorbed++;
    }
    public void Dismiss()
    {
        if(!Alive)return;
        Alive=false;if(game)game.Decoys.Remove(this);if(owner)owner.DecoyDestroyed(this);Destroy(gameObject);
    }
    void OnDestroy(){if(game)game.Decoys.Remove(this);}
}

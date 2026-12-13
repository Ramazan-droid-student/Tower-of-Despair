using System.Collections.Generic;
using TeamGame.TowerDefense;
using UnityEngine;

public class PrototypeTower : MonoBehaviour
{
    public PrototypeGame game;
    public static readonly int[] Costs = { TowerCombat.Price(Hero.Rapid), TowerCombat.Price(Hero.Area), TowerCombat.Price(Hero.Stun) };
    public int PadIndex { get; private set; }
    public int Kind { get; private set; }
    public int ShotCount { get; private set; }
    public float damage = 1;
    internal TowerCombat.Tower Combat { get; private set; }
    readonly HashSet<BossAbilityController> bindings = new();

    public float FireRateMultiplier
    {
        get
        {
            bindings.RemoveWhere(source => !source);
            float result = 1;
            foreach (var source in bindings) result = Mathf.Min(result, source.Profile.slowMultiplier);
            return result;
        }
    }

    public void Initialize(PrototypeGame controller, int pad = 0, int kind = 0)
    {
        game = controller;
        PadIndex = pad;
        Kind = kind;
        Combat = new TowerCombat.Tower((Hero)kind) { World = game.TowerWorld };
        transform.position = controller.route.mapSource.BuildPads[pad];
    }

    public void Bind(BossAbilityController source) { bindings.Add(source); }
    public void Release(BossAbilityController source) { bindings.Remove(source); }
    internal void RecordShot() { ShotCount++; }
    public void ResetForWave()
    {
        bindings.Clear();
        ShotCount = 0;
    }
}

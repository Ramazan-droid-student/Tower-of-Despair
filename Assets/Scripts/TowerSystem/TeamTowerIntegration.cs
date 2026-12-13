using System;
using TeamGame.Maps;
using TeamGame.TowerDefense;
using UnityEngine;

public partial class PrototypeGame
{
    private TowerCombat towerCombat;
    private TowerPresentation towerPresentation;
    private float towerTime;
    private AudioSource towerAudio;
    public float TowerEffectsVolume { get; private set; }
    public PrototypeTower FocusedTower { get; internal set; }
    public int SelectedBuildPad { get; private set; }=-1;
    public void SelectBuildPad(int pad)
    {
        if(!Running || Paused || pad<0 || pad>=route.mapSource.BuildPads.Count || Towers.Exists(t=>t && t.PadIndex==pad))return;
        FocusedTower=null;SelectedBuildPad=pad;
    }
    public void FocusTower(PrototypeTower tower)
    {
        if(!Running || Paused || !tower || !Towers.Contains(tower))return;
        SelectedBuildPad=-1;FocusedTower=tower;
    }
    public void CloseTowerPanel(){SelectedBuildPad=-1;FocusedTower=null;}
    internal int TowerWorld => Theme == MapTheme.LeafVillage ? 0 : Theme == MapTheme.SoulCity ? 1 : 2;

    private void InitializeTowerSystem()
    {
        towerCombat = new TowerCombat(TowerWorld);
        TowerEffectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("ToD.TowerEffectsVolume",.65f));
        var effects = towerAudio = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        towerPresentation = new TowerPresentation(Theme, effects);
        towerCombat.AttackPlayed += OnTowerAttack;
    }

    private void OnTowerAttack(bool special, AttackKind? attack) =>
        towerPresentation.Play(special, attack, .55f*TowerEffectsVolume);

    public void SetTowerEffectsVolume(float value)
    {
        TowerEffectsVolume=Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("ToD.TowerEffectsVolume",TowerEffectsVolume);
    }
    void PauseTowerSound(bool value){if(!towerAudio)return;if(value)towerAudio.Pause();else towerAudio.UnPause();}

    private void TickTowerSystem(float time)
    {
        towerTime += time;
        towerCombat.Tick(time, this);
    }

    private void ResetTowerSystem()
    {
        FocusedTower = null;
        SelectedBuildPad=-1;
        towerTime = 0;
        towerCombat?.Reset();
        if(towerAudio)towerAudio.Stop();
    }

    internal float TowerMovementDelta(BossWalker actor, float time) => towerCombat?.MoveDelta(actor, time) ?? time;

    internal void DrawTowers(Func<Vector2, Vector2> project) =>
        towerPresentation?.Draw(this, towerCombat, project, towerTime);

    internal void DrawTowerPortrait(Rect rect, int kind) => towerPresentation?.DrawPortrait(rect, kind);

    internal bool CanUpgradeTower(PrototypeTower tower) =>
        Running && !Paused && tower && Towers.Contains(tower) && tower.Combat.Level < 3 &&
        tower.Combat.EvolutionTime <= 0 && Gold >= tower.Combat.UpgradePrice;

    internal void UpgradeTower(PrototypeTower tower)
    {
        if (!CanUpgradeTower(tower)) return;
        var combat = tower.Combat;
        int price = combat.UpgradePrice;
        Gold -= price;
        combat.Invested += price;
        if (TowerWorld > 0)
        {
            combat.EvolutionFrom = combat.Level;
            combat.EvolutionTime = TowerCombat.SoulEvolutionDuration;
        }
        combat.Level++;
    }

    internal void SellTower(PrototypeTower tower)
    {
        if (!Running || Paused || !tower || !Towers.Remove(tower)) return;
        Gold += tower.Combat.SellPrice;
        if (FocusedTower == tower) FocusedTower = null;
        tower.gameObject.SetActive(false);
        Destroy(tower.gameObject);
    }

    void OnDestroy()
    {
        ResetAd();SetBanner(false);
        if (towerCombat != null) towerCombat.AttackPlayed -= OnTowerAttack;
        towerPresentation?.Dispose();
    }
}

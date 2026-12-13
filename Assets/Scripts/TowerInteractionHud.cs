using UnityEngine;
using TeamGame.TowerDefense;

public sealed partial class CampaignHud
{
    int salePad=-1;PrototypeTower lastFocus;
    public static Rect MobileSheet(bool upgrade)=>new Rect(16,upgrade?430:462,1248,upgrade?274:242);
    Rect TowerPanelRect(PrototypeGame game,float scale,float ox,float oy)=>MobileSheet(game.FocusedTower);
    bool PanelContains(PrototypeGame game,float scale,float ox,float oy,Vector2 mouse)=>(game.FocusedTower || game.SelectedBuildPad>=0) && TowerPanelRect(game,scale,ox,oy).Contains(mouse);
    bool BuildPadButton(Vector2 point,bool selected,bool allowInput)
    {
        Rect hit=new Rect(point.x-48,point.y-48,96,96);
        Color halo=selected?new Color(1,.63f,.1f,.8f):new Color(0,0,0,.47f);
        R(new Rect(point.x-26,point.y-21,52,42),halo);
        R(new Rect(point.x-20,point.y-27,40,6),halo);
        R(new Rect(point.x-20,point.y+21,40,6),halo);
        Color plus=new Color(1,1,.94f,.93f);
        R(new Rect(point.x-16,point.y-4,32,8),plus);
        R(new Rect(point.x-4,point.y-16,8,32),plus);
        return allowInput && GUI.Button(hit,GUIContent.none,GUIStyle.none);
    }
    void TowerInteraction(PrototypeGame game,float scale,float ox,float oy)
    {
        if(!game.FocusedTower && game.SelectedBuildPad<0)return;
        if(lastFocus!=game.FocusedTower){salePad=-1;lastFocus=game.FocusedTower;}
        Rect r=TowerPanelRect(game,scale,ox,oy);Frame(r,WorldColors[WorldIndex(game)]);
        if(Button(new Rect(r.xMax-92,r.y+10,80,76),"×",false,30)){game.CloseTowerPanel();salePad=-1;return;}
        if(game.FocusedTower)UpgradePanel(game,game.FocusedTower,r);else PlacementPanel(game,r);
    }
    void PlacementPanel(PrototypeGame game,Rect r)
    {
        Text(new Rect(r.x+22,r.y+13,1100,40),"ВЫБЕРИ ГЕРОЯ · ПЛОЩАДКА "+(game.SelectedBuildPad+1),24,ivory);
        for(int kind=0;kind<3;kind++)
        {
            float x=r.x+16+kind*407;Rect card=new Rect(x,r.y+92,397,134);
            int owned=game.HeroCount(kind);
            bool capped=owned>=PrototypeGame.HeroLimit;
            bool affordable=game.Gold>=PrototypeTower.Costs[kind];Frame(card,WorldColors[WorldIndex(game)]);
            R(new Rect(x+4,r.y+96,389,6),TowerPresentation.Tint(game.TowerWorld,kind));
            game.DrawTowerPortrait(new Rect(x+10,r.y+100,100,110),kind);
            Text(new Rect(x+314,r.y+103,74,30),owned+"/"+PrototypeGame.HeroLimit,19,capped?gold:muted,true);
            Text(new Rect(x+120,r.y+99,192,36),TowerPresentation.HeroNames[game.TowerWorld][kind],24,ivory);
            Text(new Rect(x+120,r.y+137,264,20),new[]{"БЫСТРЫЕ АТАКИ","ПЛОЩАДЬ + ПРОБОЙ","ЗАМЕДЛЕНИЕ + МЕТКА"}[kind],14,muted);
            Text(new Rect(x+120,r.y+174,264,37),capped?"ЛИМИТ":affordable?"ВЫБРАТЬ · "+PrototypeTower.Costs[kind]:"НУЖНО "+PrototypeTower.Costs[kind],24,affordable?gold:muted);
            if(!capped)GUI.DrawTexture(new Rect(x+354,r.y+177,28,28),coin);
            bool enabled=GUI.enabled;GUI.enabled=enabled && affordable && !capped;
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){var tower=game.BuildTower(game.SelectedBuildPad,kind);if(tower)game.FocusTower(tower);}
            GUI.enabled=enabled;
        }
    }
    void UpgradePanel(PrototypeGame game,PrototypeTower tower,Rect r)
    {
        R(new Rect(r.x+5,r.y+4,r.width-10,6),TowerPresentation.Tint(game.TowerWorld,tower.Kind));
        var data=tower.Combat;var next=new TowerCombat.Tower((Hero)tower.Kind){World=game.TowerWorld,Level=Mathf.Min(3,data.Level+1)};
        game.DrawTowerPortrait(new Rect(r.x+16,r.y+8,86,86),tower.Kind);
        Text(new Rect(r.x+115,r.y+14,850,36),TowerPresentation.HeroNames[game.TowerWorld][tower.Kind]+" · УРОВЕНЬ "+data.Level,24,ivory);
        Text(new Rect(r.x+115,r.y+54,850,28),TowerPresentation.AttackName(data.Attack),17,gold);
        bool max=data.Level>=3;
        string[] labels={"УРОН","РАДИУС","ИНТЕРВАЛ, С"};
        string[] values={data.Damage.ToString("0"),data.Range.ToString("0.0"),data.Interval.ToString("0.00")};
        string[] future={next.Damage.ToString("0"),next.Range.ToString("0.0"),next.Interval.ToString("0.00")};
        for(int i=0;i<3;i++)
        {
            float x=r.x+18+i*272;Frame(new Rect(x,r.y+104,256,74),muted);
            Text(new Rect(x+12,r.y+110,232,22),labels[i],14,muted);
            Text(new Rect(x+12,r.y+136,232,31),max?values[i]:values[i]+" → "+future[i],24,ivory);
        }
        bool enabled=GUI.enabled;GUI.enabled=enabled && game.CanUpgradeTower(tower);
        string label=max?"МАКС. УРОВЕНЬ":data.EvolutionTime>0?"ПРЕОБРАЖЕНИЕ":"УЛУЧШИТЬ · "+data.UpgradePrice;
        if(Button(new Rect(r.x+850,r.y+104,380,78),label,true,24)){game.UpgradeTower(tower);salePad=-1;}
        if(!max && data.EvolutionTime<=0)GUI.DrawTexture(new Rect(r.x+1180,r.y+127,30,30),coin);
        GUI.enabled=enabled;
        string[] priorities={"ПЕРВЫЙ","ПОСЛЕДНИЙ","БОСС","МАКС. HP"};
        if(Button(new Rect(r.x+18,r.y+194,340,64),"ЦЕЛЬ: "+priorities[(int)data.Priority],false,18))data.Priority=(TargetPriority)(((int)data.Priority+1)%4);
        Text(new Rect(r.x+378,r.y+195,454,62),max?"ГЕРОЙ ДОСТИГ ПОЛНОЙ СИЛЫ":game.Gold<data.UpgradePrice?"НЕ ХВАТАЕТ "+(data.UpgradePrice-game.Gold):"ДАЛЕЕ: "+TowerPresentation.AttackName(next.Attack),16,gold);
        if(Button(new Rect(r.x+850,r.y+194,380,64),salePad==tower.PadIndex?"ПОДТВЕРДИТЬ ПРОДАЖУ":"ПРОДАТЬ · "+data.SellPrice,false,18))
        {if(salePad==tower.PadIndex){game.SellTower(tower);salePad=-1;}else salePad=tower.PadIndex;}
        if(salePad!=tower.PadIndex)GUI.DrawTexture(new Rect(r.x+1180,r.y+211,28,28),coin);
    }
}

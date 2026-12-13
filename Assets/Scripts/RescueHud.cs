using UnityEngine;
public sealed partial class CampaignHud
{
    void RescuePanel(PrototypeGame game){
        R(new Rect(0,0,1280,720),new Color(0,0,0,.56f));
        Frame(new Rect(225,165,830,390),gold);
        var phase=game.Chance;
        bool granted=phase==PrototypeGame.Rescue.Granted;
        bool failed=phase==PrototypeGame.Rescue.Failed;
        bool busy=phase==PrototypeGame.Rescue.Loading || phase==PrototypeGame.Rescue.Showing;
        Text(new Rect(255,206,770,54),granted?"+2 ЖИЗНИ":"ВТОРОЙ ШАНС",30,gold,true);
        Text(new Rect(277,278,726,98),granted?"ПРИГОТОВЬСЯ":busy?"ЗАГРУЗКА…":failed?"РЕКЛАМА НЕДОСТУПНА":"ПОСМОТРИ РЕКЛАМУ И ПОЛУЧИ 2 ЖИЗНИ. ОДИН РАЗ ЗА ПОПЫТКУ.",22,ivory,true);
        if(granted){
            if(Night(new Rect(445,405,390,86),"ПРОДОЛЖИТЬ"))game.ResumeRescue();
            return;
        }
        if(phase!=PrototypeGame.Rescue.Showing && Night(new Rect(266,405,350,86),"ЗАВЕРШИТЬ БОЙ"))game.EndAttempt();
        if(!busy && Night(new Rect(647,405,367,86),failed?"ПОВТОРИТЬ":"СМОТРЕТЬ · +2",true))game.RequestRescue();
    }
}

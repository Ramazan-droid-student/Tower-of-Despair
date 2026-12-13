using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using TeamGame.Maps;

public class CampaignEditorWindow : EditorWindow
{
    const string Path="Assets/Resources/Levels/Campaign.asset";
    CampaignDefinition data;int worldIndex,levelIndex;Vector2 scroll;
    [MenuItem("Tower of Desire/Настройщик уровней")]
    static void Open()=>GetWindow<CampaignEditorWindow>("Уровни Tower of Desire");
    public static CampaignDefinition EnsureAsset()
    {
        var asset=AssetDatabase.LoadAssetAtPath<CampaignDefinition>(Path);
        if(asset)return asset;
        Directory.CreateDirectory("Assets/Resources/Levels");asset=CampaignDefinition.CreateDefaults();
        AssetDatabase.CreateAsset(asset,Path);AssetDatabase.SaveAssets();return asset;
    }
    void OnEnable(){data=EnsureAsset();}
    void OnGUI()
    {
        if(!data)data=EnsureAsset();
        string[] worlds={"Мир Naruto","Мир One Piece","Мир Bleach"};
        worldIndex=GUILayout.Toolbar(worldIndex,worlds);
        var world=data.World((MapTheme)worldIndex);
        if(world==null){EditorGUILayout.HelpBox("Мир отсутствует в конфигурации.",MessageType.Error);return;}
        Undo.RecordObject(data,"Изменение уровней");EditorGUI.BeginChangeCheck();
        EditorGUILayout.BeginHorizontal();
        string[] labels=new string[world.levels.Count];for(int i=0;i<labels.Length;i++)labels[i]=(i+1)+". "+world.levels[i].title;
        levelIndex=Mathf.Clamp(levelIndex,0,world.levels.Count-1);levelIndex=EditorGUILayout.Popup("Уровень",levelIndex,labels);
        if(GUILayout.Button("+ Уровень",GUILayout.Width(95))){world.levels.Add(new CampaignLevel());levelIndex=world.levels.Count-1;}
        EditorGUILayout.EndHorizontal();
        var level=world.levels[levelIndex];scroll=EditorGUILayout.BeginScrollView(scroll);
        level.title=EditorGUILayout.TextField("Название",level.title);
        level.description=EditorGUILayout.TextField("Описание",level.description);
        level.lives=EditorGUILayout.IntField("Здоровье базы",level.lives);level.gold=EditorGUILayout.IntField("Начальное золото",level.gold);
        level.killReward=EditorGUILayout.IntField("Золото за врага",level.killReward);level.preparation=EditorGUILayout.FloatField("Подготовка, сек",level.preparation);
        EditorGUILayout.Space();EditorGUILayout.LabelField("Босс этого уровня",EditorStyles.boldLabel);
        level.bossHealth=EditorGUILayout.FloatField("HP босса",level.bossHealth);level.bossSpeed=EditorGUILayout.FloatField("Скорость босса",level.bossSpeed);
        level.bossBaseDamage=EditorGUILayout.IntField("Урон босса базе",level.bossBaseDamage);
        if(worldIndex==0){level.shieldPoints=EditorGUILayout.FloatField("Прочность Сусаноо",level.shieldPoints);level.armorReduction=EditorGUILayout.Slider("Снижение урона",level.armorReduction,0,.9f);}
        if(worldIndex==1){level.threadTargets=EditorGUILayout.IntSlider("Связанных турелей",level.threadTargets,1,4);level.threadSlow=EditorGUILayout.Slider("Множитель стрельбы",level.threadSlow,.05f,1);}
        if(worldIndex==2){level.cloneCount=EditorGUILayout.IntSlider("Двойников",level.cloneCount,1,4);level.cloneLifetime=EditorGUILayout.FloatField("Жизнь двойника, сек",level.cloneLifetime);EditorGUILayout.LabelField("Двойники появляются один раз за бой.",EditorStyles.miniLabel);}
        EditorGUILayout.Space();EditorGUILayout.LabelField("Волны — идут автоматически",EditorStyles.boldLabel);
        int removeWave=-1;
        for(int w=0;w<level.waves.Count;w++)
        {
            var wave=level.waves[w];EditorGUILayout.BeginVertical("box");EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Волна "+(w+1),EditorStyles.boldLabel);
            if(w>0 && GUILayout.Button("↑",GUILayout.Width(28))){level.waves[w]=level.waves[w-1];level.waves[w-1]=wave;}
            if(GUILayout.Button("Удалить",GUILayout.Width(65)))removeWave=w;
            EditorGUILayout.EndHorizontal();wave.title=EditorGUILayout.TextField("Название волны",wave.title);
            wave.breakAfter=EditorGUILayout.FloatField("Пауза после, сек",wave.breakAfter);
            int removeGroup=-1;
            for(int g=0;g<wave.groups.Count;g++)
            {
                var group=wave.groups[g];EditorGUILayout.BeginVertical("helpbox");EditorGUILayout.BeginHorizontal();
                int role=EditorGUILayout.Popup("Враг",(int)group.role,new[]{"Обычный","Быстрый","Бронированный","Босс"});
                if(role!=(int)group.role){group.health=role==3?0:role==2?240:role==1?54:96;group.speed=role==3?0:role==2?.675f:role==1?1.665f:1.035f;}
                group.role=(EnemyRole)role;
                if(GUILayout.Button("×",GUILayout.Width(25)))removeGroup=g;EditorGUILayout.EndHorizontal();
                group.count=EditorGUILayout.IntField("Количество",group.count);group.interval=EditorGUILayout.FloatField("Интервал появления, сек",group.interval);
                group.startDelay=EditorGUILayout.FloatField("Выход от начала волны, сек",group.startDelay);
                group.health=EditorGUILayout.FloatField("HP (0 = базовое)",group.health);group.speed=EditorGUILayout.FloatField("Скорость (0 = базовая)",group.speed);
                EditorGUILayout.EndVertical();
            }
            if(removeGroup>=0)wave.groups.RemoveAt(removeGroup);
            if(GUILayout.Button("+ Группа врагов"))wave.groups.Add(new EnemyGroup());
            EditorGUILayout.EndVertical();
        }
        if(removeWave>=0)level.waves.RemoveAt(removeWave);
        if(GUILayout.Button("+ Волна"))level.waves.Add(new CampaignWave());
        if(GUILayout.Button("Удалить этот уровень") && world.levels.Count>1){world.levels.RemoveAt(levelIndex);levelIndex=0;}
        EditorGUILayout.EndScrollView();
        if(EditorGUI.EndChangeCheck())EditorUtility.SetDirty(data);
        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("Проверить и сохранить"))
        {
            try{data.Validate();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();ShowNotification(new GUIContent("Уровни сохранены"));}
            catch(Exception error){EditorUtility.DisplayDialog("Проверь настройки",error.Message,"ОК");}
        }
        if(GUILayout.Button("Показать файл"))EditorGUIUtility.PingObject(data);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("Босс появляется только в группе «Босс». Чтобы он вышел вместе с последними мобами, укажи время его выхода внутри последней волны. Изменения применяются при новом запуске уровня.",MessageType.Info);
    }
}

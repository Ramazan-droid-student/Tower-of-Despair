using UnityEngine;
using System.Collections.Generic;
public static class GameLanguage
{
    public enum Language { Russian, English, Kazakh }
    static Language? current;
    static readonly Dictionary<string,string> cache=new Dictionary<string,string>();
    public static Language Current {
        get {
            if(!current.HasValue){
                int saved=PlayerPrefs.GetInt("ToD.Language",PlayerPrefs.GetInt("ToD.English",0));
                current=saved>=0 && saved<=2?(Language)saved:Language.Russian;
            }
            return current.Value;
        }
        set { Preview(value);PlayerPrefs.SetInt("ToD.Language",(int)value);PlayerPrefs.Save(); }
    }
    internal static void Preview(Language value){current=value;cache.Clear();}
    const string pairs=@"СТАРТ|START|БАСТАУ
ВЫХОД|EXIT|ШЫҒУ
ВЫЙТИ ИЗ ИГРЫ?|EXIT GAME?|ОЙЫННАН ШЫҒАСЫҢ БА?
НАСТРОЙКИ|SETTINGS|БАПТАУЛАР
ВЫБЕРИ СВОЙ МИР|CHOOSE YOUR WORLD|ӨЗ ӘЛЕМІҢДІ ТАҢДА
ГЛАВНАЯ|HOME|БАСТЫ БЕТ
ДЕРЕВНЯ ЛИСТА|LEAF VILLAGE|ЖАПЫРАҚ АУЫЛЫ
ПИРАТСКИЙ ОСТРОВ|PIRATE ISLAND|ҚАРАҚШЫЛАР АРАЛЫ
ОБЩЕСТВО ДУШ|SOUL SOCIETY|ЖАНДАР ҚОҒАМЫ
ВЫБОР МИРА|WORLDS|ӘЛЕМ ТАҢДАУ
ВЫБЕРИ УРОВЕНЬ. ВОЛНЫ НАЧНУТСЯ АВТОМАТИЧЕСКИ.|CHOOSE A LEVEL. WAVES START AUTOMATICALLY.|ДЕҢГЕЙДІ ТАҢДА. ШАБУЫЛ АВТОМАТТЫ ТҮРДЕ БАСТАЛАДЫ.
ПРОЙДЕН|CLEARED|ӨТІЛДІ
ДОСТУПЕН|OPEN|АШЫҚ
ПЕРВЫЙ РУБЕЖ|FIRST LINE|АЛҒАШҚЫ ШЕП
НАРАСТАЮЩАЯ УГРОЗА|RISING THREAT|ҚАУІП КҮШЕЙДІ
ПРИБЫТИЕ БОССА|BOSS ARRIVAL|БОСС КЕЛДІ
ОБЫЧНЫЕ ВРАГИ. В КОНЦЕ — БРОНИРОВАННОЕ ПОДКРЕПЛЕНИЕ.|BASIC ENEMIES. ARMORED REINFORCEMENTS ARRIVE LAST.|АЛДЫМЕН ҚАРАПАЙЫМ ЖАУЛАР, СОҢЫНДА САУЫТТЫ ЖАУЛАР КЕЛЕДІ.
ТЕМП РАСТЁТ. С СЕРЕДИНЫ НАСТУПАЮТ БЫСТРЫЕ БОЙЦЫ.|THE PACE PICKS UP. FAST ENEMIES JOIN HALFWAY THROUGH.|ҚАРҚЫН КҮШЕЙЕДІ. ОРТА ТҰСТА ЖЫЛДАМ ЖАУЛАР ҚОСЫЛАДЫ.
ОСТАНОВИ ОТРЯДЫ ВРАГОВ. БОСС ВЫЙДЕТ С ПОСЛЕДНИМ ПОДКРЕПЛЕНИЕМ.|STOP THE ENEMY. THE BOSS JOINS THE LAST WAVE.|ЖАУДЫ ТОҚТАТ. СОҢҒЫ ТОППЕН БІРГЕ БОСС КЕЛЕДІ.
БИТВА С БОССОМ|BOSS BATTLE|БОССПЕН ШАЙҚАС
В БОЙ|PLAY|ҰРЫСҚА
ВОЛН:|WAVES:|ТОЛҚЫН:
ЛУНЫ|MOONS|АЙЛАР
МУЗЫКА|MUSIC|МУЗЫКА
ГОЛОСА БОССОВ|BOSS VOICES|БОССТАРДЫҢ ДАУЫСЫ
ЗВУКОВЫЕ ЭФФЕКТЫ|SOUND EFFECTS|ДЫБЫС ӘСЕРЛЕРІ
ГОТОВО|DONE|ДАЙЫН
СБРОС УРОВНЕЙ|RESET LEVELS|НӘТИЖЕНІ ӨШІРУ
СБРОСИТЬ ПРОГРЕСС?|RESET PROGRESS?|НӘТИЖЕНІ ӨШІРЕСІҢ БЕ?
ТЕКУЩИЙ БОЙ ЗАВЕРШИТСЯ|THE CURRENT BATTLE WILL END|ОСЫ ШАЙҚАС АЯҚТАЛАДЫ
ЯЗЫК И ГРОМКОСТЬ СОХРАНЯТСЯ|LANGUAGE AND VOLUME WILL STAY THE SAME|ТІЛ МЕН ДЫБЫС БАПТАУЛАРЫ САҚТАЛАДЫ
ОТМЕНА|CANCEL|БАС ТАРТУ
СБРОСИТЬ|RESET|ӨШІРУ
ЗВУК|AUDIO|ДЫБЫС
ПОЛИТИКА КОНФИДЕНЦИАЛЬНОСТИ|PRIVACY POLICY|ҚҰПИЯЛЫЛЫҚ САЯСАТЫ
ПЕРЕЙТИ НА САЙТ|OPEN WEBSITE|САЙТҚА ӨТУ
НАЗАД|BACK|АРТҚА
ПРИГОТОВЬСЯ|GET READY|ДАЙЫНДАЛ
СЛЕДУЮЩАЯ ВОЛНА|NEXT WAVE|КЕЛЕСІ ТОЛҚЫН
ПАУЗА|PAUSED|ҮЗІЛІС
ПРОДОЛЖИТЬ|RESUME|ЖАЛҒАСТЫРУ
ВЫБОР УРОВНЯ|LEVELS|ДЕҢГЕЙ ТАҢДАУ
КОСНИСЬ ПЛОЩАДКИ + И ВЫБЕРИ ГЕРОЯ|TAP A + TO CHOOSE YOUR HERO|+ БЕЛГІСІН БАСЫП, КЕЙІПКЕРДІ ТАҢДА
МЕНЮ|MENU|МӘЗІР
УРОВЕНЬ ПРОЙДЕН|LEVEL CLEARED|ДЕҢГЕЙ ӨТІЛДІ
БОСС ПРОРВАЛСЯ|BOSS ESCAPED|БОСС ӨТІП КЕТТІ
БАЗА ПАЛА|BASE LOST|БАЗА ҚҰЛАДЫ
ЧТОБЫ ПРОЙТИ УРОВЕНЬ, БОССА НУЖНО УНИЧТОЖИТЬ.|DEFEAT THE BOSS TO CLEAR THE LEVEL.|ДЕҢГЕЙДЕН ӨТУ ҮШІН БОССТЫ ЖЕҢУ КЕРЕК.
СЛЕДУЮЩИЙ УРОВЕНЬ|NEXT LEVEL|КЕЛЕСІ ДЕҢГЕЙ
ПОВТОРИТЬ УРОВЕНЬ|RETRY|ҚАЙТА ОЙНАУ
ВЫБРАТЬ УРОВЕНЬ|LEVELS|ДЕҢГЕЙ ТАҢДАУ
ВОЛНА|WAVE|ТОЛҚЫН
ВЫБЕРИ ГЕРОЯ · ПЛОЩАДКА|CHOOSE HERO · PAD|КЕЙІПКЕР ТАҢДА · ОРЫН
БЫСТРЫЕ АТАКИ|RAPID ATTACKS|ЖЫЛДАМ ШАБУЫЛ
ТЕХНИКИ ПО ПЛОЩАДИ|AREA ATTACKS|АЙМАҚҚА ШАБУЫЛ
КОНТРОЛЬ ЦЕЛИ|CONTROL|НЫСАНАНЫ БАҚЫЛАУ
ЛИМИТ|LIMIT|ШЕК
ПЛОЩАДЬ + ПРОБОЙ|AREA + ARMOR BREAK|ТОПТЫҚ СОҚҚЫ + ТЕСУ
ЗАМЕДЛЕНИЕ + МЕТКА|SLOW + MARK|БАЯУЛАТУ + БЕЛГІ
ВЫБРАТЬ|BUILD|ТАҢДАУ
НУЖНО|NEED|ҚАЖЕТ
НЕ ХВАТАЕТ ЛУН|NOT ENOUGH MOONS|АЙ ЖЕТІСПЕЙДІ
УРОН|DAMAGE|ЗАҚЫМ
РАДИУС|RANGE|РАДИУС
ИНТЕРВАЛ, С|INTERVAL, S|АРАЛЫҚ, С
МАКС. УРОВЕНЬ|MAX LEVEL|ЕҢ ЖОҒАРЫ ДЕҢГЕЙ
УРОВЕНЬ|LEVEL|ДЕҢГЕЙ
ПРЕОБРАЖЕНИЕ|EVOLVING|ТҮРЛЕНУ
УЛУЧШИТЬ|UPGRADE|КҮШЕЙТУ
ПЕРВЫЙ|FIRST|БІРІНШІ
ПОСЛЕДНИЙ|LAST|СОҢҒЫ
МАКС. HP|MAX HP|ЕҢ КӨП HP
ЦЕЛЬ:|TARGET:|НЫСАНА:
ГЕРОЙ ДОСТИГ ПОЛНОЙ СИЛЫ|FULL POWER|КЕЙІПКЕР ТОЛЫҚ КҮШІНЕ ЖЕТТІ
НЕ ХВАТАЕТ|NEED|ЖЕТІСПЕЙДІ
ДАЛЕЕ:|NEXT:|КЕЛЕСІ:
ПОДТВЕРДИТЬ ПРОДАЖУ|CONFIRM SALE|САТУДЫ РАСТАУ
ПРОДАТЬ|SELL|САТУ
БОСС|BOSS|БОСС
НАРУТО|NARUTO|НАРУТО
САСКЕ|SASUKE|САСКЕ
КАКАШИ|KAKASHI|КАКАШИ
ЛУФФИ|LUFFY|ЛУФФИ
САНДЖИ|SANJI|САНДЖИ
ЗОРО|ZORO|ЗОРО
ИЧИГО|ICHIGO|ИЧИГО
РУКИЯ|RUKIA|РУКИЯ
УРЮ|URYU|УРЮ
ДОБРО ПОЖАЛОВАТЬ В МОЁ ОБЩЕСТВО ДУШ.|WELCOME TO MY SOUL SOCIETY.|МЕНІҢ ЖАНДАР ҚОҒАМЫМА ҚОШ КЕЛДІҢ.
ВЗГЛЯНИ НА РЕАЛЬНОСТЬ…|WAKE UP TO REALITY…|ШЫНДЫҚҚА КӨЗІҢДІ АШ…
Я ПРИШЁЛ СПАСТИ ЭТУ СТРАНУ… МОЁ ИМЯ — ДОНКИХОТ ДОФЛАМИНГО!|I CAME TO SAVE THIS COUNTRY… MY NAME IS DONQUIXOTE DOFLAMINGO!|БҰЛ ЕЛДІ ҚҰТҚАРУҒА КЕЛДІМ… МЕНІҢ АТЫМ — ДОНКИХОТ ДОФЛАМИНГО!
МАДАРА|MADARA|МАДАРА
ДОФЛАМИНГО|DOFLAMINGO|ДОФЛАМИНГО
АЙЗЕН|AIZEN|АЙЗЕН
ВЫБЕРИ СВОЙ ПУТЬ|CHOOSE YOUR PATH|ЖОЛЫҢДЫ ТАҢДА
F1 · ТЕСТОВЫЙ УРОН КЛИКОМ: 200 HP|F1 · TEST HIT: 200 HP|F1 · СЫНАҚ СОҚҚЫСЫ: 200 HP
СНЯТЬ ОТМЕТКИ О ПРОХОЖДЕНИИ ВО ВСЕХ ТРЁХ МИРАХ? ОТМЕНИТЬ СБРОС НЕЛЬЗЯ.|CLEAR COMPLETED LEVELS IN ALL THREE WORLDS? THIS CANNOT BE UNDONE.|ҮШ ӘЛЕМДЕГІ ӨТІЛГЕН ДЕҢГЕЙЛЕРДІҢ БЕЛГІЛЕРІН ӨШІРЕСІҢ БЕ? ОЛАРДЫ ҚАЙТАРУ МҮМКІН ЕМЕС.
ПРОГРЕСС, ЯЗЫК И ГРОМКОСТЬ ХРАНЯТСЯ НА УСТРОЙСТВЕ.|PROGRESS, LANGUAGE AND VOLUME ARE STORED ON THIS DEVICE.|ОЙЫН НӘТИЖЕСІ, ТІЛ ЖӘНЕ ДЫБЫС ДЕҢГЕЙІ ҚҰРЫЛҒЫДА САҚТАЛАДЫ.
НА ANDROID GOOGLE ADMOB ПОКАЗЫВАЕТ ТЕСТОВУЮ РЕКЛАМУ. SDK МОЖЕТ ПЕРЕДАВАТЬ ДАННЫЕ УСТРОЙСТВА И СЕТИ.|ON ANDROID GOOGLE ADMOB SHOWS TEST ADS. THE SDK MAY SEND DEVICE AND NETWORK DATA.|ANDROID ЖҮЙЕСІНДЕ GOOGLE ADMOB СЫНАҚ ЖАРНАМАСЫН КӨРСЕТЕДІ. SDK ҚҰРЫЛҒЫ МЕН ЖЕЛІ ДЕРЕКТЕРІН ЖІБЕРУІ МҮМКІН.
ДЛЯ УДАЛЕНИЯ СОХРАНЕНИЙ И НАСТРОЕК ОЧИСТИ ДАННЫЕ ПРИЛОЖЕНИЯ.|CLEAR APP DATA TO REMOVE PROGRESS AND SETTINGS.|НӘТИЖЕЛЕР МЕН БАПТАУЛАРДЫ ӨШІРУ ҮШІН ҚОЛДАНБА ДЕРЕКТЕРІН ТАЗАЛА.
ВТОРОЙ ШАНС|SECOND CHANCE|ЕКІНШІ МҮМКІНДІК
ПОСМОТРИ РЕКЛАМУ И ПОЛУЧИ 2 ЖИЗНИ. ОДИН РАЗ ЗА ПОПЫТКУ.|WATCH AN AD FOR 2 LIVES. ONCE PER ATTEMPT.|ЖАРНАМАНЫ КӨРІП, 2 ЖАН АЛ. ӘР ӘРЕКЕТТЕ БІР РЕТ ҚАНА.
СМОТРЕТЬ · +2|WATCH · +2|КӨРУ · +2
ЗАВЕРШИТЬ БОЙ|END BATTLE|ШАЙҚАСТЫ АЯҚТАУ
ЗАГРУЗКА…|LOADING…|ЖҮКТЕЛУДЕ…
РЕКЛАМА НЕДОСТУПНА|AD UNAVAILABLE|ЖАРНАМА ҚОЛЖЕТІМСІЗ
ПОВТОРИТЬ|RETRY|ҚАЙТАЛАУ
+2 ЖИЗНИ|+2 LIVES|+2 ЖАН
AIR FIST|AIR FIST|АУА СОҚҚЫСЫ
LIGHTNING THROW|LIGHTNING THROW|НАЙЗАҒАЙ ЛАҚТЫРУ
PARTY TABLE KICK|PARTY TABLE KICK|АЙНАЛМА ТЕБІС
IFRIT: FIRE RING|IFRIT: FIRE RING|ИФРИТ: ОТ ШЕҢБЕРІ
KING OF HELL|KING OF HELL|ТОЗАҚ ПАТШАСЫ
BLACK GETSUGA|BLACK GETSUGA|ҚАРА ГЕЦУГА
НА ANDROID GOOGLE ADMOB МОЖЕТ ПЕРЕДАВАТЬ IP, ИДЕНТИФИКАТОРЫ, ДИАГНОСТИКУ И СОБЫТИЯ ДЛЯ ТЕСТОВОЙ РЕКЛАМЫ, АНАЛИТИКИ И ЗАЩИТЫ ОТ ОБМАНА.|ON ANDROID GOOGLE ADMOB MAY SHARE IP, IDS, DIAGNOSTICS AND EVENTS FOR TEST ADS, ANALYTICS AND FRAUD PREVENTION.|ANDROID ЖҮЙЕСІНДЕ GOOGLE ADMOB СЫНАҚ ЖАРНАМАСЫ, ТАЛДАУ ЖӘНЕ АЛАЯҚТЫҚТАН ҚОРҒАУ ҮШІН IP, ИДЕНТИФИКАТОРЛАР, ДИАГНОСТИКА ЖӘНЕ ОҚИҒА ДЕРЕКТЕРІН ЖІБЕРУІ МҮМКІН.
ПОЛНЫЙ ТЕКСТ|FULL POLICY|ТОЛЫҚ МӘТІН
PURGATORY ONIGIRI|PURGATORY ONIGIRI|ТОЗАҚ ОНИГИРИІ";
    static readonly List<string[]> entries=new List<string[]>();
    static GameLanguage(){
        foreach(var line in pairs.Split('\n'))entries.Add(line.Trim().Split('|'));
        entries.Sort((a,b)=>b[0].Length.CompareTo(a[0].Length));
    }
    internal static void Validate(){
        foreach(var row in entries)
            if(row.Length!=3 || !PixelGameFont.Supports(row[2]))throw new System.Exception("Missing glyph: "+row[0]);
    }
    public static string Translate(string text){
        if(Current==Language.Russian)return text;
        if(cache.TryGetValue(text,out var value))return value;
        var source=text.ToUpperInvariant();
        var result=new System.Text.StringBuilder(source.Length);
        for(int i=0;i<source.Length;){
            string[] match=null;
            if(char.IsLetter(source[i]) && (i==0 || !char.IsLetter(source[i-1])))
                foreach(var entry in entries){
                    int end=i+entry[0].Length;
                    if(end>source.Length || source[i]!=entry[0][0] || (end<source.Length && char.IsLetter(source[end])))continue;
                    if(string.CompareOrdinal(source,i,entry[0],0,entry[0].Length)==0){match=entry;break;}
                }
            if(match==null)result.Append(source[i++]);
            else {result.Append(match[(int)Current]);i+=match[0].Length;}
        }
        if(cache.Count>=1024)cache.Clear();
        return cache[text]=result.ToString();
    }
}

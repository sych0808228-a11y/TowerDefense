using UnityEngine;
namespace Relay
{
    // За первую победу даётся одно очко. Points вычитает стоимость изученных
    // технологий из числа пройденных миссий, поэтому повторная победа не даёт очков.
    [System.Serializable]
    public sealed class Front
    {
        public const int Count=21;
        [System.NonSerialized] public bool sandbox;
        public bool CanPlay(int index)=>index>=0&&index<Count&&(sandbox||index<=cleared);
        // Глубокая копия отделяет массивы комплекта и наград от обычного профиля.
        public Front UnlockedCopy()
        {
            var copy=JsonUtility.FromJson<Front>(JsonUtility.ToJson(this));
            copy.sandbox=true;copy.tech=(1<<Research.Length)-1;
            return copy;
        }
        public int cleared,tech,record,medals;
        public int[] stars=new int[Count+9];
        public int ScoreIndex(Operation o)=>o.mission>=0?o.mission:Count+(o.map<0?o.sector:3+o.map);
        public void Award(Operation o)
        {
            if(o.bossKills>0)medals|=1;
            if(o.kills>=100)medals|=2;
            if(o.stage!=Stage.Won)return;
            medals|=4;
            if(o.Stars==3)medals|=8;
            if(o.mission==20)medals|=16;
            int index=ScoreIndex(o);
            stars[index]=Mathf.Max(stars[index],o.Stars);
        }
        public int[] records={0,0,0};
        public int[] kit={0,1,2};
        const string Key="RelayFront_v1";
        public static readonly string[] Names={
            "Пыльный тракт","Пустой эфир","Караван","Слепая зона","Станция 12","Вскрытие","Красный обрыв",
            "Линия шлака","Горячий цех","Переплавка","Чёрный ящик","Утечка","Кольцо","Сердце печи",
            "Белый шум","Старый радар","Полярная ночь","Протокол ноль","Мост связи","Эхо","Последний сигнал"};
        public static readonly string[] Brief={
            "Караван буровиков потерял связь с шахтой. Прикрой узел, пока диспетчер ищет их маяк.",
            "В эфире слышен наш позывной. Кто-то передаёт координаты колонн с заброшенной вышки.",
            "Буровики нашли вышку. За ними идут машины с заводской маркировкой.",
            "Сканеры глохнут. Удержи развилку, пока инженеры переводят антенны на ручное управление.",
            "На станции нашли карту грузовых маршрутов. Все они ведут к одному заводу.",
            "Механики вскрыли трофейный передатчик. Завод получает приказы от нашего штаба.",
            "Пропусти последний конвой через перевал. После боя группа уходит к литейной.",
            "Печи снова запущены. Удержи станцию охлаждения, чтобы разведчики вошли в цех.",
            "Из печей выходят новые корпуса. Перехвати их до отправки на север.",
            "Под бронёй нашли фрагменты наших ретрансляторов. Кто-то собирает из них целую сеть.",
            "В архиве лежит запись пропавшего диспетчера. Защити питание, пока идёт расшифровка.",
            "Сообщение подделано. Источник сигнала меняет частоту после каждого перехвата.",
            "Триангуляция почти завершена. Продержись до конца передачи.",
            "Останови конвейер. След ведёт под лёд, к резервному центру управления.",
            "За перевалом метель. Прикрой запуск поисковой антенны.",
            "Старый радар обнаружил дублирующий канал под ледником.",
            "В темноте слышен голос диспетчера. На этот раз он называет верный код.",
            "Оборонительная сеть приняла спасателей за захватчиков. Нужен ручной сброс.",
            "Передай ключ на соседнюю станцию. Продержись, пока открывается резервный канал.",
            "Осталась одна копия ложного сигнала. Машины собираются у главной антенны.",
            "Сдержи последнюю колонну до сброса сети. Буровики ждут команды на возвращение."};
        public static readonly string[] Research={"Снабжение","Арсенал","Логистика","Конденсатор","Наведение","Форсаж","Термит","Пусковая","Оптика","Ремонт","Контур ПВО","Резерв"};
        public static readonly string[] Notes={"+20 стартовых кредитов","+8% урона","+25 стартовых кредитов","+25 энергии на старте","+10% урона по боссам","+2 секунды разгона","Открывает огнемёт","Открывает ракетницу","Открывает лазер","Открывает ремстанцию","Открывает зенитку","Остановка на 1 с дольше"};
        public bool Has(int i)=>(tech&(1<<i))!=0;
        public int Points
        {
            get{if(sandbox)return 0;int n=cleared;for(int i=0;i<12;i++)if(Has(i))n-=Cost(i);return n;}
        }
        public static int Cost(int i)=>i%3==0?1:2;
        static readonly int[] Unlock={6,7,10,8,9};
        public bool Available(int i)=>i>=0&&i<8&&(i<3||Has(Unlock[i-3]));
        public bool Learn(int i)
        {
            if(i<0||i>=12||Has(i)||Points<Cost(i)||(i%3!=0&&!Has(i-1)))return false;
            tech|=1<<i;return true;
        }
        public bool Win(int mission)
        {
            if(mission!=cleared||mission>=Count)return false;
            cleared++;return true;
        }
        public static Front Load()
        {
            var f=JsonUtility.FromJson<Front>(PlayerPrefs.GetString(Key,"{}"))??new Front();
            if(f.stars==null||f.stars.Length!=Count+9)System.Array.Resize(ref f.stars,Count+9);
            if(f.records==null||f.records.Length!=3)f.records=new int[3];
            if(f.kit==null||f.kit.Length!=3)f.kit=new[]{0,1,2};
            return f;
        }
        public void Save(){if(sandbox)return;PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));PlayerPrefs.Save();}
        public static string Rule(int id)=>(id%7) switch
        {
            0=>"Защита узла  •  6 волн",
            1=>"Сбой сети  •  старт без энергии",
            2=>"Ночной конвой  •  +40 кредитов, больше целей",
            3=>"Блокада  •  построй не больше шести башен",
            4=>"Осада  •  усиленная броня танков",
            5=>"Повреждённый реактор  •  старт с 6 прочности",
            _=>"Прорыв  •  10 волн, три босса"
        };
    }
}

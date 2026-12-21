using UnityEngine;
namespace Relay
{
    public sealed partial class Command
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(!FindFirstObjectByType<Command>())new GameObject("Рубеж").AddComponent<Command>();
        }

        AudioSource feedback;
        AudioClip click,alarm;
        bool Muted=>PlayerPrefs.GetInt("RealmMute")==1;
        void InitAudio()
        {
            Application.targetFrameRate=60;
            if(!FindFirstObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
            feedback=gameObject.AddComponent<AudioSource>();
            AudioClip Signal(float frequency,float length)
            {
                var samples=new float[(int)(22050*length)];
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/22050f;
                    samples[i]=.13f*Mathf.Sin(2*Mathf.PI*frequency*t)*Mathf.Exp(-6*t/length)*Mathf.Min(1,t*400);
                }
                var clip=AudioClip.Create("Signal",samples.Length,1,22050,false);
                clip.SetData(samples,0);return clip;
            }
            click=Signal(470,.11f);alarm=Signal(92,.5f);
        }
        void Tone(int code){if(!Muted)feedback.PlayOneShot(code==3?alarm:click);}
        void ToggleAudio()
        {
            PlayerPrefs.SetInt("RealmMute",Muted?0:1);PlayerPrefs.Save();Tone(0);
        }

        bool resetPrompt,shortcutHeld;
        bool God=>front.sandbox;
        void ToggleGod()
        {
            front=God?Front.Load():front.UnlockedCopy();
            mission=Mathf.Min(20,front.cleared);slot=0;
            Tone(0);
        }
        void ResetProgress()
        {
            front=new Front();mission=slot=0;
            PlayerPrefs.DeleteKey(SaveKey);
            for(int i=0;i<3;i++)PlayerPrefs.DeleteKey("RelayScore"+i);
            front.Save();resetPrompt=false;
        }
        bool ProfileKeys(Event ev)
        {
            if(ev.type==EventType.KeyUp&&(ev.keyCode==KeyCode.G||ev.keyCode==KeyCode.R))shortcutHeld=false;
            if(!menu||page!=0||options||hangar)return false;
            if(resetPrompt)
            {
                if(ev.type==EventType.KeyDown)
                {
                    if(ev.keyCode==KeyCode.Escape)resetPrompt=false;
                    ev.Use();return true;
                }
                if(ev.type==EventType.KeyUp)return true;
                Dim();
                Panel(new Rect(395,265,810,370),0x21221f);
                Label(new Rect(420,298,760,65),"Сбросить прогресс?",34);
                Label(new Rect(450,375,700,95),"Будут удалены результаты боёв, исследования, достижения и сохранённая волна. Настройки останутся.",21,0xd3cfc5);
                if(Button(new Rect(448,515,340,65),"Отмена",true))
                    resetPrompt=false;
                else if(Button(new Rect(812,515,340,65),"Удалить прогресс"))ResetProgress();
                return true;
            }
            if(ev.type!=EventType.KeyDown||!ev.control||!ev.shift||(ev.keyCode!=KeyCode.G&&ev.keyCode!=KeyCode.R))return false;
            if(!shortcutHeld)
            {
                if(ev.keyCode==KeyCode.G)ToggleGod();else resetPrompt=true;
                shortcutHeld=true;
            }
            ev.Use();return true;
        }

        // Only the interface is recoloured. World materials retain their own signal colours.
        static int Ink(int color)=>color switch
        {
            Cyan=>0xd6c197,Amber=>0xd3a775,Red=>0xd98b75,Alloy=>0xbdb9ae,
            Dark or 0x07121b or 0x071520 or 0x091823 or 0x071720 or 0x071723=>0x191b19,
            Steel or 0x263e4d or 0x204353=>0x484b43,
            0x142935 or 0x102632 or 0x0f202c=>0x30332e,
            0x194643=>0x414838,0xe7f0f3 or 0xeaf0f3 or 0xffffff=>0xf2eee3,
            0xffca74 or 0xff7048 or 0xc0adff or 0x88ceff or 0xf785cd or 0x80e49d=>0xd4cbb5,
            0xc0d4db or 0xc4d8e2 or 0xc3d1db or 0xc0cfd6 or 0xc0d1d8 or 0xdbe6e8=>0xcac8bf,
            _=>color
        };

        void Menu()
        {
            Dim();
            Panel(new Rect(82,60,525,780),0x191b19,.96f);
            Label(new Rect(130,100,430,36),"ТАКТИЧЕСКАЯ ОБОРОНА",16,Alloy,true);
            Label(new Rect(123,128,460,113),"РУБЕЖ",82,0xffffff,true);
            Panel(new Rect(130,249,429,2),Steel);
            Label(new Rect(130,258,429,56),God?"РЕЖИМ БОГА    /    ВСЁ ОТКРЫТО":$"Пройдено    {front.cleared} из 21     •     Очки    {front.Points}",18,Amber,true);
            bool saved=!God&&PlayerPrefs.HasKey(SaveKey);
            Rect Row(int row)=>new Rect(130,320+row*68,429,56);
            int i=0;
            if(saved&&Button(Row(i++),"Продолжить бой",true)){Resume();return;}
            if(Button(Row(i++),"Кампания",!saved)){page=1;return;}
            if(Button(Row(i++),"Быстрый бой")){page=4;return;}
            if(Button(Row(i++),"Арсенал и выживание")){page=3;return;}
            if(Button(Row(i++),"Досье")){page=5;return;}
            if(Button(Row(i++),"Настройки")){options=true;return;}
            if(Button(Row(i),"Выход"))Application.Quit();
            Label(new Rect(130,785,429,34),"Ctrl+Shift+G   Режим бога      Ctrl+Shift+R   Сброс",15,Alloy,true);
        }
    }
}

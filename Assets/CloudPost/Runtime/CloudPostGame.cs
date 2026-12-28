using System;
using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace CK.CloudPost
{
    [RequireComponent(typeof(Canvas), typeof(AtlasProvider))]
    public sealed partial class CloudPostGame : MonoBehaviour
    {
        static readonly Color Navy = RGB(18,57,77), Ink = RGB(20,60,76), Paper = RGB(255,240,196),
            White = RGB(255,250,228), Gold = RGB(255,197,86), Red = RGB(195,61,24),
            Teal = RGB(14,123,107), Pale = RGB(152,230,211);
        static Color RGB(byte r,byte g,byte b) => new Color32(r,g,b,255);
        readonly Image[] shelf = new Image[16], order = new Image[3], holds = new Image[3];
        readonly Text[] names = new Text[3];
        readonly GameObject[] marks = new GameObject[16];
        readonly HashSet<int> loaded = new HashSet<int>();
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        Text pageLabel, coins, bubble, destination, shipLabel, header, muteLabel;
        Image ship, focus, requestFocus;
        Text autoLabel, speedLabel;
        static readonly int[] Speeds={1,2,5,10,20};
        int speedIndex;
        public int AutoSpeed=>Speeds[speedIndex];
        Text cellNumber, orderNumber;
        readonly List<(Text label,string zh,string en)> translations=new List<(Text,string,string)>();
        readonly OrderDeck orders=new OrderDeck(Environment.TickCount);
        int selected=-1;
        float nextAction, waitUntil;
        public bool English { get; private set; }
        public bool AutoShipping { get; private set; }
        public int RequestedItem(int index)=>manifest[index];
        public int HighlightedSlot=>selected<0 ? -1 : manifest[selected]%16;
        public bool PageReady=>ImagesReady(shelf);

        static bool ImagesReady(Image[] images)
        {
            foreach(var image in images)
                if(!image || !image.sprite || image.CurrentImage!=image.TargetImage) return false;
            return true;
        }

        RawImage harbor;
        AudioSource music, fx;
        Font font;
        RectTransform stage;
        bool muted;
        int page, completed;
        float messageUntil;
        AtlasProvider provider;
        readonly int[] manifest = new int[3];
        int chapter => completed % Cargo.Orders.Length;
        public int Page => page;
        public int Delivered => completed;
        public int Loaded => loaded.Count;
        public int Flying => active;
        public int TotalLaunched => emitted;
        public Image FirstSlot => shelf[0];

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
            return r;
        }

        static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color,string skin=null)
        {
            var g=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            g.color=color;
            g.raycastTarget=false;
            if(skin!=null)
            {
                g.type=Image.Type.Sliced;
                g.TargetImage="skin/"+skin;
            }
            return g;
        }

        Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=Rect(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font; t.fontSize=size; t.color=color; t.alignment=align;
            t.resizeTextForBestFit=true; t.resizeTextMinSize=Mathf.Max(15,size/2); t.resizeTextMaxSize=size;
            t.raycastTarget=false; t.supportRichText=false; t.text=value;
            return t;
        }

        static void Connect(Graphic g,UnityAction action)
        {
            g.raycastTarget=true;
            var button=g.gameObject.AddComponent<Button>();
            button.targetGraphic=g;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(action);
        }

        string L(string zh,string en)=>English?en:zh;

        Text Caption(Transform p,string zh,string en,float x,float y,float w,float h,int size,Color color,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=Label(p,L(zh,en),x,y,w,h,size,color,align);
            translations.Add((t,zh,en));
            return t;
        }

        Text ButtonLabel(Transform parent,string zh,string en,float x,float y,float w,float h,Color fill,Color color,UnityAction click,int size=29)
        {
            var bg=Box(parent,en,x,y,w,h,fill,"keycap");
            Connect(bg,click);
            return Caption(bg.transform,zh,en,10,-1,w-20,h,size,color);
        }

        static Image Icon(Transform p,string name,float x,float y,float size,float minScale=.78f)
        {
            var image=Rect(p,name,x,y,size,size).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.preserveAspect=true;
            // Read the actual published sprite, including after an async swap or
            // repack. Keep the hit area on the parent and scale only the artwork.
            var rect=image.rectTransform;
            image.RegisterDirtyVerticesCallback(()=>
            {
                var sprite=image.sprite;
                if(!sprite) return;
                var pixels=sprite.rect;
                float t=Mathf.InverseLerp(56,160,Mathf.Max(pixels.width,pixels.height));
                rect.localScale=Vector3.one*Mathf.Lerp(minScale,1,t);
            });
            return image;
        }

        Text Pin(Image frame)
        {
            var badge=Box(frame.transform,"Pin",-7,-7,49,49,Red,"keycap");
            return Label(badge.transform,"",0,-2,49,49,32,White);
        }

        void Fit()
        {
            var area=((RectTransform)transform).rect;
            float scale=Mathf.Min(area.width/1920f,area.height/1080f);
            if (scale>0 && !Mathf.Approximately(stage.localScale.x,scale)) stage.localScale=Vector3.one*scale;
            if(warmup) warmup.localScale=stage.localScale;
        }

        void BuildDock()
        {
            var title=Caption(stage,"云港速递","Cloud Post",35,18,330,94,73,White,TextAnchor.MiddleLeft);
            title.fontStyle=FontStyle.Bold;
            var shade=title.gameObject.AddComponent<Shadow>();
            shade.effectColor=Navy;shade.effectDistance=new Vector2(3,-5);
            ButtonLabel(stage,"EN","中文",375,32,90,80,Paper,Navy,ToggleLanguage);
            autoLabel=ButtonLabel(stage,"自动发货","Auto ship",477,32,182,80,Teal,White,()=>SetAuto(!AutoShipping));
            speedLabel=ButtonLabel(stage,"X1","X1",671,32,108,80,Gold,Navy,CycleSpeed,33);
            bubble=Label(Box(stage,"Bird",791,29,646,86,Color.white,"paper").transform,"",17,0,612,86,32,Ink);
            coins=Label(Box(stage,"Balance",1455,32,231,80,Color.white,"enamel").transform,"",22,0,187,80,33,Gold);
            muteLabel=ButtonLabel(stage,"声音 开","Audio on",1700,32,180,80,Navy,Paper,()=>
            {
                muted=!muted; music.mute=fx.mute=muted;
                UpdateControls();
            });
            var ledger=Box(stage,"Ledger",27,134,676,899,Color.white,"ledger");
            var stock=Rect(ledger.transform,"Warehouse",7,7,662,885);
            header=Label(Box(stock,"Section",16,16,630,74,Color.white,"enamel").transform,"",25,0,580,74,35,White);
            for(int i=0;i<16;i++)
            {
                int index=i;
                var frame=Box(stock,"Bin "+i,17+(i%4)*159,106+(i/4)*159,151,151,Color.white,"socket");
                Connect(frame,()=>Pick(index));
                shelf[i]=Icon(frame.transform,"Goods",10,10,131);
                var tag=Box(frame.transform,"Loaded",77,100,74,49,Teal,"keycap");
                Caption(tag.transform,"已装","In",0,-1,74,49,23,White);
                marks[i]=tag.gameObject;
                marks[i].SetActive(false);
            }
            focus=Box(stock,"Locator",0,0,157,157,Color.white,"locator");
            cellNumber=Pin(focus);
            ButtonLabel(stock,"上页","Prev",19,755,132,66,Navy,Paper,()=>ShowPage(page-1));
            pageLabel=Label(stock,"",156,755,350,66,32,Ink);
            ButtonLabel(stock,"下页","Next",511,755,132,66,Navy,Paper,()=>ShowPage(page+1));
            ButtonLabel(stock,"随机翻一箱","Random",20,825,222,49,RGB(239,207,148),Navy,()=>ShowPage(page+Random.Range(1,Cargo.Pages)),24);
            Caption(stock,"4,096 件货物   /   点订单定位","4,096 items   /   Tap order to find",247,825,398,49,24,Ink);

            var ticket=Box(stage,"Ticket",736,710,1148,324,Color.white,"ticket");
            var paper=Rect(ticket.transform,"Paper",7,7,1134,310);
            destination=Label(paper,"",30,7,845,71,40,Ink,TextAnchor.MiddleLeft);
            Caption(paper,"+80 金币","+80 coins",890,7,205,71,35,Red);
            Box(paper,"Rule",29,80,1074,2,RGB(204,148,69));
            for(int i=0;i<3;i++)
            {
                int index=i;
                var slot=Box(paper,"Request "+i,20+i*249,93,238,202,Color.white,"paper");
                Connect(slot,()=>FindItem(index));
                order[i]=Icon(slot.transform,"Wanted",60,10,118);
                names[i]=Label(slot.transform,"",10,132,218,59,25,Ink);
                holds[i]=Box(slot.transform,"Hold",160,10,73,45,Teal,"keycap");
                Caption(holds[i].transform,"已装","OK",0,-1,73,45,22,White);
                holds[i].gameObject.SetActive(false);
            }
            requestFocus=Box(paper,"Order locator",0,0,244,208,Color.white,"locator");
            orderNumber=Pin(requestFocus);
            ship=Box(paper,"Launch",789,126,309,122,Red,"keycap");
            Connect(ship,Depart);
            shipLabel=Label(ship.transform,"",8,-2,293,122,46,White);
            ButtonLabel(stage,"再塞一件！","One more!",1567,583,310,94,Red,White,()=>{ Burst(); Say("谁把箱子底儿拆了？！","Who took the bottom off the box?!"); },38);
            var hit=Box(stage,"Airship",774,152,717,430,Color.clear);
            Connect(hit,Burst);
        }

        public void ToggleLanguage()
        {
            English=!English;
            foreach(var row in translations) row.label.text=L(row.zh,row.en);
            UpdateControls();
            UpdateOrderText();
            RefreshFlightText();
            Mark();
            nextSample=0;
        }

        void UpdateControls()
        {
            speedLabel.text="X"+AutoSpeed;
            muteLabel.text=muted?L("声音 关","Audio off"):L("声音 开","Audio on");
            autoLabel.text=AutoShipping?L("停止自动","Stop auto"):L("自动发货","Auto ship");
            autoLabel.transform.parent.GetComponent<Image>().color=AutoShipping?Red:Teal;
        }

        void UpdateOrderText()
        {
            var job=Cargo.Orders[chapter];
            for(int i=0;i<3;i++) names[i].text=Cargo.Name(manifest[i],English);
            coins.text=L("金币 ","Coins ")+(120+completed*80);
            destination.text=L($"第 {completed+1} 单   /   {job.island}",$"Order {completed+1}   /   {job.port}");
            bubble.text=L(job.request,job.note);
            messageUntil=0;
        }

        void NewOrder()
        {
            loaded.Clear();
            for(int i=0;i<3;i++)
            {
                manifest[i]=orders.Draw();
                order[i].TargetImage=Cargo.Keys[manifest[i]];
                names[i].color=Ink;
                holds[i].gameObject.SetActive(false);
            }
            UpdateOrderText();
            UpdateControls();
            Locate(0,false);
        }

        public void ShowPage(int number, bool sound=true)
        {
            page=(number%Cargo.Pages+Cargo.Pages)%Cargo.Pages;
            selected=-1;
            if(sound) Play("Page",.32f);
            for(int i=0;i<16;i++) shelf[i].TargetImage=Cargo.Keys[page*16+i];
            pageLabel.text=$"{page+1}  /  {Cargo.Pages}";
            Mark();
        }

        void Mark()
        {
            for(int i=0;i<16;i++) marks[i].SetActive(loaded.Contains(page*16+i));
            ship.color=loaded.Count==3?Red:RGB(84,117,115);
            shipLabel.text=loaded.Count==3?L("起  航  >","Ship now >"):L("已装 ","In ")+$"{loaded.Count} / 3";
            header.text=L("港口仓库   /   ","Depot   /   ")+(page<4?L("正经百货","Essentials"):page<8?
                L("不太对劲","Oddities"):L("拼单包裹","Bundles")+$"  {page/8:00}");
            focus.color=requestFocus.color=selected<0 ? Color.clear : Color.white;
            orderNumber.transform.parent.gameObject.SetActive(selected>=0);
            cellNumber.transform.parent.gameObject.SetActive(selected>=0);
            if(selected<0) return;
            cellNumber.text=orderNumber.text=(selected+1).ToString();
            int cell=HighlightedSlot;
            focus.rectTransform.anchoredPosition=((RectTransform)shelf[cell].transform.parent).anchoredPosition;
            requestFocus.rectTransform.anchoredPosition=((RectTransform)order[selected].transform.parent).anchoredPosition;
        }

        void Locate(int slot,bool sound=true)
        {
            int id=manifest[slot];
            ShowPage(id/16,sound);
            selected=slot;
            map.Selected=Cargo.Keys[id];
            Mark();
            Schedule(.88f);
        }

        public void FindItem(int slot)
        {
            Locate(slot);
            int cell=HighlightedSlot;
            Say($"第 {cell/4+1} 排，第 {cell%4+1} 格。别拿错啦！",$"Row {cell/4+1}, column {cell%4+1}. That's the one!");
        }

        int NextMissing()=>Array.FindIndex(manifest,id=>!loaded.Contains(id));

        public void Pick(int slot)
        {
            int id=page*16+slot;
            if (shelf[slot].CurrentImage!=Cargo.Keys[id])
            {
                if(shelf[slot].LoadFailed) shelf[slot].TargetImage=Cargo.Keys[id];
                Say("仓管还在翻箱倒柜……","Still digging through the crates...");
                return;
            }
            int i=Array.IndexOf(manifest,id);
            map.Selected=Cargo.Keys[id];
            if(i<0){ Say(Cargo.Name(id,false)+"？这是隔壁的单！",Cargo.Name(id,true)+"? Wrong order!"); Play("Wrong_Bird",.3f); return; }
            bool add=loaded.Add(id);
            if(!add) loaded.Remove(id);
            holds[i].gameObject.SetActive(add);
            names[i].color=add?Teal:Ink;
            Play(add?"Pick_"+loaded.Count:"Undo",.52f);
            if(loaded.Count==3) Say("别问重量，快起航！","Don't weigh it. Just ship it!");
            else Say(Cargo.Name(id,false)+(add?"，上船！":"，放回仓库。"),Cargo.Name(id,true)+(add?" aboard!":" returned."));
            if(add && loaded.Count<3) Locate(NextMissing());
            else
            {
                selected=add?-1:i;
                Mark();
                Schedule(1.1f);
            }
        }

        void Schedule(float seconds)
        {
            nextAction=Time.unscaledTime+seconds/AutoSpeed;
            waitUntil=Time.unscaledTime+10f;
        }

        public void CycleSpeed()
        {
            int previous=AutoSpeed;
            speedIndex=(speedIndex+1)%Speeds.Length;
            // Preserve progress through the current step without scaling IO timeouts.
            float now=Time.unscaledTime;
            if(AutoShipping && nextAction>now)
                nextAction=now+(nextAction-now)*previous/AutoSpeed;
            UpdateControls();
        }

        public void SetAuto(bool enabled)
        {
            AutoShipping=enabled;
            UpdateControls();
            if(!enabled) return;
            if(loaded.Count<3) Locate(NextMissing());
            else Schedule(.6f);
        }

        void TickAuto()
        {
            if(!AutoShipping || Time.unscaledTime<nextAction) return;
            if(loaded.Count==3) { Depart(); return; }
            if(selected<0 || loaded.Contains(manifest[selected])) { Locate(NextMissing()); return; }
            if(PageReady && ImagesReady(order)) Pick(HighlightedSlot);
            else if(Time.unscaledTime>waitUntil)
            {
                SetAuto(false);
                Say("等货超时，自动发货已暂停。","Loading timed out. Auto ship paused.");
            }
        }

        public void Depart()
        {
            if(loaded.Count!=3){Say("点下面的小图，我帮你找货！","Tap an order item to find it!");return;}
            var job=Cargo.Orders[chapter];
            completed++;
            Play("Stamp",.5f);
            if(!AutoShipping || AutoSpeed<=2)
            {
                Invoke(nameof(Horn),.24f);
                Invoke(nameof(Reward),1.2f);
            }
            NewOrder();
            Say("签收！"+job.receipt,"Signed! "+job.reply,2.8f);
            CelebrateDelivery();
        }

        void Horn()=>Play("Depart",.32f);
        void Reward()=>Play("Cash",.4f);
        void Play(string key,float gain)
        {
            if(muted || !sounds.TryGetValue(key,out var clip)) return;
            if(AutoShipping && AutoSpeed>=5)
            {
                if(key=="Page" || key=="Pick_1" || key=="Pick_2" || key=="Pick_3") return;
                gain*=.55f;
            }
            fx.PlayOneShot(clip,gain);
        }
        void Say(string zh,string en,float hold=2)
        {
            bubble.text=L(zh,en);
            messageUntil=Time.unscaledTime+hold;
        }

        void Update()
        {
            Fit();
            if(!IsReady)
            {
                if(mail) mail.anchoredPosition=new Vector2(960,-320+10*Mathf.Sin(Time.unscaledTime*4));
                return;
            }
            if (messageUntil>0 && Time.unscaledTime>=messageUntil)
            {
                var job=Cargo.Orders[chapter];
                bubble.text=L(job.request,job.note);
                messageUntil=0;
            }
            if(selected>=0)
            {
                var cell=shelf[HighlightedSlot];
                bool ready=cell.CurrentImage==cell.TargetImage;
                focus.color=ready?Color.white:Color.clear;
                if(cellNumber.transform.parent.gameObject.activeSelf!=ready)
                    cellNumber.transform.parent.gameObject.SetActive(ready);
                focus.rectTransform.localScale=Vector3.one*(1+.026f*Mathf.Sin(Time.unscaledTime*6));
            }
            TickAuto();
            TickFlight();
            TickMonitor();
        }
    }
}

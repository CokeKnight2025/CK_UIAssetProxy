using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using UnityEngine;
using UnityEngine.UI;

namespace CK.CloudPost
{
    public sealed partial class CloudPostGame
    {
        const int Capacity=384, Batch=64;
        struct Parcel
        {
            internal Image Image;
            internal Vector2 Speed, Position;
            internal float Age, Spin, Lifetime;
            internal bool Active;
        }
        readonly Parcel[] pool=new Parcel[Capacity];
        readonly int[] deck=new int[Cargo.Count];
        static readonly string[] Pops={"Burst_1","Burst_2","Burst_3"};
        int next, active, emitted, remaining, cursor;
        bool single, lastSound, rewardStorm;
        float nextBatch, nextPop, nextSample;
        Text toggle, mode, status, numbers, picked, states, summary, sizeLabel;
        readonly HashSet<Vector2Int> cargoSizes=new HashSet<Vector2Int>();
        AtlasMap map;
        GameObject monitor;

        System.Collections.IEnumerator BuildFlightPool()
        {
            var layer=Rect(stage,"Air mail",0,0,1920,1080);
            layer.gameObject.SetActive(false);
            layer.gameObject.AddComponent<Canvas>();
            for(int i=0;i<Capacity;i++)
            {
                var image=Icon(layer,"Parcel "+i,0,0,100,.39f);
                image.gameObject.SetActive(false);
                pool[i].Image=image;
                if((i+1)%Batch==0)
                {
                    ShowProgress(.15f+.35f*(i+1)/Capacity);
                    yield return null;
                }
            }
            layer.gameObject.SetActive(true);
            Shuffle();
        }

        void Shuffle()
        {
            var random=new System.Random(41317);
            for(int i=0;i<deck.Length;i++)
            {
                int k=random.Next(i+1);
                deck[i]=deck[k]; deck[k]=i;
            }
            cursor=0;
        }

        public void StartStorm(int batches)
        {
            if(remaining==0) Play("Hatch",.4f);
            rewardStorm=false;
            remaining=batches;
            nextBatch=Time.unscaledTime;
            RefreshFlightText();
        }

        void CelebrateDelivery()
        {
            if(remaining==0)
            {
                if(completed%3==0)
                {
                    StartStorm(32);
                    rewardStorm=true;
                }
                else Burst();
            }
            // Each fast delivery still launches its own batch during the reward
            // shower. Never inject extra batches into a user-initiated sweep.
            else if(rewardStorm && AutoShipping && AutoSpeed>1) Burst();
        }

        public void StartReplay()
        {
            single=false;

            Shuffle();
            StartStorm(Cargo.Count/Batch);
            Say("全港 4096 件，谁都别落下！","All 4,096 aboard. No exceptions!");
        }

        string repeatKey=Cargo.Keys[72];

        public void Burst()
        {
            if (Time.unscaledTime>=nextPop)
            {
                Play(Pops[(emitted/Batch)%3],active<128?.34f:.18f);
                nextPop=Time.unscaledTime+.21f;
            }
            if(single && map.Selected!=null && map.Selected.StartsWith("post")) repeatKey=map.Selected;
            for(int i=0;i<Batch;i++)
            {
                ref Parcel item=ref pool[next];
                next=(next+1)%pool.Length;
                if(item.Active) Return(ref item);
                if(cursor==deck.Length) Shuffle();
                var key=single ? repeatKey : Cargo.Keys[deck[cursor++]];
                item.Image.TargetImage=key;
                item.Image.gameObject.SetActive(true);
                item.Active=true;
                item.Age=0;
                item.Lifetime=Random.Range(1.55f,2.3f);
                item.Spin=Random.Range(-265f,265f);
                item.Position=new Vector2(1124,-465);
                float angle=(i+Random.value)/Batch*2.55f+.29f;
                item.Speed=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Random.Range(495f,1080f);
                var rect=item.Image.rectTransform;
                rect.sizeDelta=Vector2.one*Random.Range(92,117);
                rect.anchoredPosition=item.Position;
                rect.localRotation=Quaternion.Euler(0,0,Random.Range(-40,40));
                active++;emitted++;
            }
            lastSound=true;
        }

        void Return(ref Parcel item)
        {
            item.Image.gameObject.SetActive(false);
            item.Image.TargetImage=null;
            item.Active=false;
            active--;
        }

        void TickFlight()
        {
            if (remaining!=0 && Time.unscaledTime>=nextBatch)
            {
                Burst();
                if(remaining>0 && --remaining==0) RefreshFlightText();
                nextBatch+=.25f;
            }
            if (active==0) return;
            float dt=Time.unscaledDeltaTime;
            for(int i=0;i<pool.Length;i++)
            {
                ref Parcel item=ref pool[i];
                if(!item.Active) continue;
                item.Age+=dt;
                item.Speed.y-=1130*dt;
                item.Position+=item.Speed*dt;
                if(item.Age>item.Lifetime || item.Position.y < -1130 || item.Position.x < -50 || item.Position.x >1970)
                {
                    Return(ref item);
                    continue;
                }
                var r=item.Image.rectTransform;
                r.anchoredPosition=item.Position;
                r.Rotate(0,0,item.Spin*dt);
            }
            if(active==0 && lastSound && remaining==0){Play("LastParcel",.48f);lastSound=false;}
        }

        void RefreshFlightText()
        {
            mode.text=single?L("同图连发","Repeat"):L("跨库随机","Shuffle");
            toggle.text=remaining==0?L("连续爆仓","Go wild"):L("停止爆仓","Stop burst");
        }

        void BuildMonitor()
        {
            var tray=Box(stage,"Flight controls",740,584,801,100,Color.white,"enamel").transform;
            toggle=ButtonLabel(tray,"连续爆仓","Go wild",18,15,190,70,Teal,White,()=>StartStorm(remaining!=0?0:-1));
            mode=ButtonLabel(tray,"跨库随机","Shuffle",215,15,185,70,Paper,Ink,()=>
            {
                single=!single;
                RefreshFlightText();
                Say(single?"全都要同一件？！":"谁订了一整仓？！",single?"All the same one?!":"Who ordered a whole warehouse?!");
            });
            ButtonLabel(tray,"图集","Atlas",410,15,123,70,Gold,Navy,ToggleMap);
            status=Label(tray,"",539,10,254,80,27,Pale);
            monitor=Box(stage,"Atlas inspector",1200,13,706,1052,Color.white,"enamel").gameObject;
            var t=monitor.transform;
            sizeLabel=Label(t,"",28,14,462,62,32,White,TextAnchor.MiddleLeft);
            ButtonLabel(t,"关闭  F2","Close  F2",511,20,167,57,Teal,White,ToggleMap,26);
            Box(t,"Unallocated",26,87,654,654,RGB(6,32,44));
            map=Rect(t,"Live atlas",26,87,654,654).gameObject.AddComponent<AtlasMap>();
            map.Source=provider;
            numbers=Label(t,"",26,746,652,45,25,Pale,TextAnchor.MiddleLeft);
            picked=Label(t,"",26,790,652,41,24,Gold,TextAnchor.MiddleLeft);
            states=Label(t,"",26,832,652,47,23,White,TextAnchor.MiddleLeft);
            summary=Label(t,"",26,882,652,49,22,Pale,TextAnchor.MiddleLeft);
            ButtonLabel(t,"重排","Repack",26,951,151,71,Gold,Navy,Repack);
            ButtonLabel(t,"遍历 4096","Run 4,096",190,951,238,71,Teal,White,StartReplay);
            ButtonLabel(t,"停止喷发","Stop burst",442,951,233,71,Teal,White,()=>StartStorm(0));
            monitor.SetActive(false);
        }

        public void ToggleMap()
        {
            monitor.SetActive(!monitor.activeSelf);
            nextSample=0;
        }

        public void Repack()
        {
            if(!provider.Manager.IsRepacking) provider.Manager.RepackImmediate();
        }

        void TickMonitor()
        {
            if(Input.GetKeyDown(KeyCode.F2)) ToggleMap();
            if(Input.GetKeyDown(KeyCode.Space)) Burst();
            if(Time.unscaledTime<nextSample)return;
            nextSample=Time.unscaledTime+.15f;
            status.text=active>0?L("飞行 ","Flying ")+$"{active} / {Capacity}":L("在用 ","Live ")+provider.UniqueIcons;
            if(!monitor.activeSelf)return;
            var manager=provider.Manager;
            var texture=manager.runtimeAtlas;
            // Sample counts and references from the same map snapshot. During
            // bursts the provider may already have advanced to the next batch.
            int skins=0,refs=0,cargoRefs=0;
            cargoSizes.Clear();
            foreach(var r in map.Regions)
            {
                if(r.Key.StartsWith("skin/")) { skins++; refs+=r.References; continue; }
                cargoRefs+=r.References;
                cargoSizes.Add(Vector2Int.RoundToInt(r.Pixels.size));
            }
            sizeLabel.text=L($"图集  /  货物 {cargoSizes.Count} 种尺寸",$"Atlas  /  {cargoSizes.Count} item sizes");
            numbers.text=$"{texture.width}²   {manager.GetActualUsagePercentage():P1}   UI {skins} / {refs} "+
                L("引用    货物 ","refs    Items ")+(map.Regions.Count-skins)+" / "+cargoRefs+L(" 引用"," refs");
            picked.text=map.Selected+L("  ·  已释放或等待中","  /  Released or pending");
            foreach(var r in map.Regions)
                if(r.Key==map.Selected)
                {
                    picked.text=$"{r.Key}   ×{r.References}   ({r.Pixels.x}, {r.Pixels.y})  {r.Pixels.width}×{r.Pixels.height}";
                    break;
                }
            var first=shelf[0];
            states.text=L("首格  目标 ","First  Target ")+Short(first.TargetImage)+L("   请求 ","   Loading ")+Short(first.LoadingImage)+L("   显示 ","   Current ")+Short(first.CurrentImage);
            summary.text=L("累计喷出 ","Sent ")+emitted+L("   重排换图 ","   Remapped ")+provider.RepackedRegions+
                L("   失败 ","   Errors ")+provider.Failures+L("   大图 ","   Raw ")+provider.TextureCount;
        }

        static string Short(string key) => string.IsNullOrEmpty(key)?"—":key.Substring(key.LastIndexOf('/')+1);
    }
}

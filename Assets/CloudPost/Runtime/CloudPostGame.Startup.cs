using System.Collections;
using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using UnityEngine;
using UnityEngine.UI;

namespace CK.CloudPost
{
    public sealed partial class CloudPostGame
    {
        public bool IsReady { get; private set; }
        RectTransform warmup, mail, fill;
        Text progress;
        bool retry;
        static readonly string[] AudioKeys={
            "Music","Burst_1","Burst_2","Burst_3","Cash","Depart","Hatch","LastParcel",
            "Page","Pick_1","Pick_2","Pick_3","Stamp","Undo","Wrong_Bird"
        };

        RectTransform ScreenLayer(string layerName)
        {
            var root=Rect(transform,layerName,0,0,1920,1080);
            root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
            root.anchoredPosition=Vector2.zero;
            return root;
        }

        // No Sprite or atlas dependency on this screen, including the retry button.
        void BuildWarmup()
        {
            warmup=ScreenLayer("Warmup");
            Box(warmup,"Sky",0,0,1920,1080,Navy).raycastTarget=true;
            for(int i=0;i<2;i++)
            {
                float y=i==0 ? 39 : 1034;
                Box(warmup,"Trim",48,y,1824,4,Gold);
                Box(warmup,"Trim",48,y+(i==0?11:-10),1824,2,Teal);
            }
            mail=Rect(warmup,"Air mail",840,244,240,152);
            for(int i=0;i<3;i++)
            {
                int w=110-26*i;
                Box(mail,"Wing",-18-w,28+i*33,w,17,Gold);
                Box(mail,"Wing",258,28+i*33,w,17,Gold);
            }
            Box(mail,"Envelope",0,0,240,152,Gold);
            Box(mail,"Letter",7,7,226,138,Paper);
            for(int i=0;i<2;i++)
                Box(mail,"Fold",i==0?-1:103,51,138,9,Navy).rectTransform.localRotation=
                    Quaternion.Euler(0,0,i==0?-36:36);
            Box(mail,"Seal",99,74,42,42,Red).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Box(mail,"Seal center",112,87,16,16,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Label(warmup,"云港速递",360,428,1200,114,90,White).fontStyle=FontStyle.Bold;
            Label(warmup,"C L O U D   P O S T",360,551,1200,56,37,Gold);
            Box(warmup,"Track",560,694,800,18,RGB(42,89,106));
            fill=Box(warmup,"Progress",560,694,800,18,Gold).rectTransform;
            fill.pivot=new Vector2(0,.5f);
            fill.anchoredPosition=new Vector2(560,-703);
            progress=Label(warmup,"",460,739,1000,65,32,Pale);
            ShowProgress(0);
        }

        void ShowProgress(float fraction)
        {
            fill.sizeDelta=new Vector2(800*fraction,18);
            progress.text=$"正在预热   /   Warming up     {Mathf.FloorToInt(100*fraction)}%";
        }

        IEnumerator Start()
        {
            provider=GetComponent<AtlasProvider>();
            font=Resources.Load<Font>("CloudPost/Fonts/UnitySkillsCN-Regular");
            stage=ScreenLayer("Cloud Post");
            var gate=stage.gameObject.AddComponent<CanvasGroup>();
            gate.alpha=0;
            gate.blocksRaycasts=gate.interactable=false;
            BuildWarmup();
            Fit();
            yield return null;

            harbor=Rect(stage,"Harbor",0,0,1920,1080).gameObject.AddComponent<RawImage>();
            harbor.raycastTarget=false;
            harbor.TargetTexture="CloudPost/Backdrop/harbor";
            var audio=new ResourceRequest[AudioKeys.Length];
            for(int i=0;i<audio.Length;i++)
                audio[i]=Resources.LoadAsync<AudioClip>("CloudPost/Audio/"+AudioKeys[i]);
            ShowProgress(.05f);
            yield return null;

            BuildDock();
            ShowProgress(.15f);
            yield return BuildFlightPool();
            BuildMonitor();
            NewOrder();

            // Snapshot active bindings only. Inactive pool and inspector controls
            // must never hold startup open or trigger loads of unused inventory.
            var required=new List<Image>();
            foreach(var image in stage.GetComponentsInChildren<Image>())
                if(!string.IsNullOrEmpty(image.TargetImage)) required.Add(image);
            float deadline=Time.realtimeSinceStartup+15f;
            Image retryButton=null;
            int total=required.Count+1+audio.Length;
            while(true)
            {
                int done=harbor.texture && harbor.TargetTexture==harbor.CurrentTexture ? 1 : 0;
                bool failed=harbor.LoadFailed;
                foreach(var image in required)
                {
                    if(image.sprite && image.CurrentImage==image.TargetImage) done++;
                    failed|=image.LoadFailed;
                }
                foreach(var request in audio) if(request.isDone) done++;
                if(done==total) break;
                if(failed || Time.realtimeSinceStartup>deadline)
                {
                    if(!retryButton)
                    {
                        retryButton=Box(warmup,"Retry",805,842,310,74,Gold);
                        Label(retryButton.transform,"重试 / Retry",0,0,310,74,30,Navy);
                        Connect(retryButton,()=>retry=true);
                    }
                    retryButton.gameObject.SetActive(true);
                    progress.text="资源加载遇到问题   /   Trouble loading assets";
                    if(retry)
                    {
                        retry=false;
                        retryButton.gameObject.SetActive(false);
                        if(harbor.LoadFailed) harbor.TargetTexture=harbor.TargetTexture;
                        foreach(var image in required)
                            if(image.LoadFailed) image.TargetImage=image.TargetImage;
                        deadline=Time.realtimeSinceStartup+15f;
                    }
                }
                else ShowProgress(.5f+.5f*done/total);
                yield return null;
            }
            if(retryButton) retryButton.gameObject.SetActive(false);
            music=gameObject.AddComponent<AudioSource>();
            fx=gameObject.AddComponent<AudioSource>();
            foreach(var request in audio)
                if(request.asset is AudioClip clip) sounds[clip.name]=clip;
            ShowProgress(1);
            yield return null;
            if(sounds.TryGetValue("Music",out var loop))
            {
                music.clip=loop; music.volume=.34f; music.loop=true; music.Play();
            }
            gate.alpha=1;
            gate.blocksRaycasts=gate.interactable=true;
            warmup.gameObject.SetActive(false);
            Destroy(warmup.gameObject);
            IsReady=true;
        }
    }
}

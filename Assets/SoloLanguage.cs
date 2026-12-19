#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
using System.Collections.Generic;

public partial class NightTable {
    int language;
    bool settingsOpen;
    static readonly string[] languageNames={"中文","English","日本語"};
    const string TableSizeKey="mr.table.percent.v2";
    const int DefaultTable=85;
    int SavedTableSize(){
        int old=PlayerPrefs.GetInt("mr.table.percent",100);
        return PlayerPrefs.GetInt(TableSizeKey,old==100?DefaultTable:old);
    }
    const int SmallTable=75,LargeTable=125,SizeStep=5;
    int tablePercent=DefaultTable;
    Transform scalePanel,scaleKnob;
    TextMesh sizeLabel,sizeNumber;

    // Keep the hand, wall and dealer's in-flight tile in their current
    // transforms. Only the near row changes while the game clock is stopped.
    const int TableSettingsKey=7;
    bool tableSettingsOpen,tableAligning;
    float tablePreviousScale;
    void TableSettingsButton(){
        if(!exitPending)MenuButton(TableSettingsKey,oracle.gameObject.activeSelf?-.321f:.321f,"设置");
    }
    void TableSettingsRow(){
        ResetSoloKeys();
        readout.gameObject.SetActive(true);
        callout.text=tableAligning?"双手握住桌边两秒 · 再碰取消":"牌桌大小";
        // Move both controls away from the hands gripping the table ends.
        MenuButton(0,tableAligning?-.07f:-.27f,tableAligning?"取消":"定位");
        MenuButton(5,tableAligning?.07f:.27f,"返回");
        if(tableAligning)return;
        MenuButton(1,-.18f,tracking.BrightnessLabel(language));
        MenuButton(3,-.09f,"-");
        MenuButton(2,0,"");
        labels[2].text=tablePercent+"%";
        MenuButton(4,.09f,"+");
        MenuButton(6,.18f,"还原");
    }
    void TableSettingsBarrier(){
        for(int h=0;h<2;h++){
            pointKnown[h]=downOnKey[h]=armed[h]=false;
            poked[h]=true;sweep[h]=0;
            hover[h].gameObject.SetActive(false);
        }
        nextButton=lockInput=Time.unscaledTime+.30f;
    }
    void EndTableSettings(){
        if(!tableSettingsOpen)return;
        if(tableAligning&&tracking.calibrating)tracking.Locate();
        tableSettingsOpen=tableAligning=false;
        Time.timeScale=tablePreviousScale;
        book.gameObject.SetActive(true);standDock.gameObject.SetActive(true);TabletClip();
        ResetSoloKeys();
        TableSettingsBarrier();
        bookLock=lockInput;
    }
    void CloseTableSettings(){
        EndTableSettings();
        if(Classic)ClassicButtons();else Draw();
    }
    void TableSettingsAction(int key){
        if(!tableSettingsOpen){
            if(key!=TableSettingsKey||IsMenu||bookOpen||exitPending||tracking.calibrating||
                tileHand>=0||waterHand>=0||wallMoving||endGrip[0]+endGrip[1]!=0||
                held[0]>=0||held[1]>=0)return;
            tablePreviousScale=Time.timeScale;
            Time.timeScale=0;
            tableSettingsOpen=true;
            book.gameObject.SetActive(false);standDock.gameObject.SetActive(false);
            oracle.gameObject.SetActive(false);tip.text="";
            marker.gameObject.SetActive(false);jumpMark.gameObject.SetActive(false);
            swiping=-1;scrollSpeed=0;
        }else if(key==5){
            CloseTableSettings();return;
        }else if(key==0){
            tracking.Locate();
            tableAligning=tracking.calibrating;
        }else if(tableAligning)return;
        else if(key==1)tracking.CycleBrightness();
        else if(key==3||key==4||key==6)
            SetTableSize(key==6?DefaultTable:tablePercent+(key==3?-SizeStep:SizeStep),true);
        else return;
        TableSettingsBarrier();
        TableSettingsRow();
    }
    void TableSettingsTick(){
        // The headset can finish positioning or time out without a key event.
        if(tracking.resetKey||(tableAligning&&!tracking.calibrating)){
            CloseTableSettings();return;
        }
        for(int h=0;h<2&&tableSettingsOpen;h++)NearSalon(h);
    }
    void SetTableSize(int percent,bool save){
        int clamped=Mathf.Clamp(percent,SmallTable,LargeTable);
        tablePercent=SizeStep*Mathf.RoundToInt((float)clamped/SizeStep);
        var edge=Vector3.back*NightTracking.FrontEdge;
        var anchor=desk.TransformPoint(edge);
        desk.localScale=Vector3.one*(tablePercent*.01f);
        desk.position+=anchor-desk.TransformPoint(edge);
        for(int h=0;h<2;h++){
            pointKnown[h]=armed[h]=downOnKey[h]=false;
            sweep[h]=0;
        }
        if(book)TabletClip();
        if(save&&Application.isPlaying){
            PlayerPrefs.SetInt(TableSizeKey,tablePercent);
            PlayerPrefs.Save();
        }
        Debug.Log("MR_SOLO table size "+tablePercent+"%");
    }
    void TableSizePanel(){
        if(!scalePanel){
            scalePanel=ChildOf(rack,"Table size");
            sizeLabel=TrialText(scalePanel,.022f);
            sizeLabel.transform.localPosition=new Vector3(0,.011f,-.178f);
            sizeNumber=TrialText(scalePanel,.033f);
            sizeNumber.transform.localPosition=new Vector3(0,.012f,-.254f);
            sizeNumber.color=seaInk;
            var gold=marker.GetChild(0).GetComponent<Renderer>().sharedMaterial;
            Surface(scalePanel,"Range",trim,new Vector3(0,.005f,-.29f),.176f,.002f,.001f,.001f);
            for(int i=-5;i<=5;i++)Surface(scalePanel,"Step",trim,new Vector3(i*.0176f,.006f,-.29f),.0015f,i==0?.014f:.007f,.001f,.0005f);
            scaleKnob=Surface(scalePanel,"Size",gold,Vector3.zero,.012f,.012f,.003f,.006f);
        }
        scalePanel.gameObject.SetActive(true);
        sizeLabel.text=SoloGameText.Translate("牌桌大小",language);
        sizeNumber.text=tablePercent+"%";
        scaleKnob.localPosition=new Vector3(.0176f*((tablePercent-100)/SizeStep),.008f,-.29f);
        MenuButton(3,-.142f,"-",-.258f);
        MenuButton(4, .142f,"+",-.258f);
        MenuButton(6,-.069f,"还原");
        MenuButton(5, .069f,"返回");
        labels[3].color=tablePercent==SmallTable?Color.gray:seaInk;
        labels[4].color=tablePercent==LargeTable?Color.gray:seaInk;
    }

    void SettingsMenu(){
        ResetSoloKeys();
        heading.text="设置";status.text="语言";
        tip.text=other.text=startLabel.text="";
        book.gameObject.SetActive(false);standDock.gameObject.SetActive(false);
        for(int i=0;i<3;i++)MenuButton(i,(i-1)*.099f,languageNames[i],-.099f);
        ColorLessonKeys(language);
        TableSizePanel();
        MenuButton(7,-.208f,tracking.BrightnessLabel(language));
    }
    void SettingsAction(int key){
        if(key==5){
            settingsOpen=false;
            scalePanel.gameObject.SetActive(false);
            ColorLessonKeys(0);
            labels[0].color=new Color(1,.88f,.63f);
            ResetSoloKeys();
            book.gameObject.SetActive(true);standDock.gameObject.SetActive(true);
        }else if(key==7){
            tracking.CycleBrightness();
        }else if(key==3||key==4||key==6){
            SetTableSize(key==6?DefaultTable:tablePercent+(key==3?-SizeStep:SizeStep),true);
        }else if(key>=0&&key<3){
            if(key==language)return;
            language=key;
            if(Application.isPlaying){
                PlayerPrefs.SetInt("ui.language",language);
                PlayerPrefs.Save();
            }
            // Different translations have different line counts.
            System.Array.Clear(offsets,0,offsets.Length);
            SelectGuide(chapter<0?selectedStyle:chapter);
        }else return;
        nextButton=lockInput=Time.unscaledTime+.28f;
        Draw();
    }

    // Legacy TextMesh sizes are in tenths of a local unit per font pixel.
    // Measure real advances so mixed Latin, CJK and numeric labels fit their
    // respective buttons without applying a blanket reduction to either font.
    static void FitTabletLine(TextMesh t,float height,float width){
        string value=t.text;
        var font=t.font;
        int size=t.fontSize;
        if(font&&value.Length!=0&&size>0){
            var style=t.fontStyle;
            if(font.dynamic)font.RequestCharactersInTexture(value,size,style);
            int longest=0,row=0;
            foreach(char c in value){
                if(c=='\n'){row=0;continue;}
                CharacterInfo glyph;
                row+=font.GetCharacterInfo(c,out glyph,size,style)?glyph.advance:size;
                longest=Mathf.Max(longest,row);
            }
            if(longest>0)height=Mathf.Min(height,width*size/longest);
        }
        t.characterSize=height*10f/Mathf.Max(1,size);
    }

    // Cache only the latest source and result for each surface. Repeated Draw()
    // calls can set the same original string again without remeasuring glyphs.
    sealed class Caption {
        public TextMesh target;
        public float width,height,fitted,maxHeight;
        public int key=-1,lastLanguage=-1;
        public string source,shown;

        public void Refresh(int lang){
            var t=target;
            if(!t.gameObject.activeInHierarchy)return;
            string current=t.text;
            if(current.Length==0){source=shown="";lastLanguage=-1;return;}
            if(current!=shown&&current!=source){
                source=current;lastLanguage=-1;
            }
            if(lastLanguage!=lang){
                shown=SoloGameText.Translate(source,lang);
                lastLanguage=lang;
                if(current!=shown)t.text=shown;
                if(!string.IsNullOrEmpty(shown)){
                    float limit=height;
                    // Keep multi-line breakdowns between the title and footer.
                    if(maxHeight>0){
                        int rows=1;
                        foreach(char c in shown)if(c=='\n')rows++;
                        limit=Mathf.Min(limit,maxHeight/rows);
                    }
                    FitTabletLine(t,limit,width);
                    fitted=t.characterSize;
                }
            }else{
                if(current!=shown)t.text=shown;
                if(fitted>0&&t.characterSize!=fitted)t.characterSize=fitted;
            }
        }
    }
    readonly List<Caption> captions=new List<Caption>();
    readonly TextMesh[] optionViews=new TextMesh[10];
    int appliedLanguage=-1;
    void WatchCaption(TextMesh t,float width,int key=-1,float maxHeight=0){
        captions.Add(new Caption{target=t,width=width,height=t.characterSize*6.4f,key=key,maxHeight=maxHeight});
    }
    void BindCaptions(){
        WatchCaption(heading,.423f);WatchCaption(status,.423f);WatchCaption(other,.423f);
        WatchCaption(tip,.435f);WatchCaption(startLabel,.076f);WatchCaption(callout,.396f);
        WatchCaption(sheetTitle,.397f,-1,.026f);WatchCaption(sheetNote,.397f,-1,.051f);WatchCaption(sheetScore,.397f);
        WatchCaption(seal,.036f);
        for(int k=0;k<labels.Length;k++)WatchCaption(labels[k],.074f,k);
        foreach(var t in stock)WatchCaption(t,.055f);
        foreach(var t in winds)WatchCaption(t,.038f);
        foreach(var t in balances)WatchCaption(t,.123f);
        foreach(var t in meldCaptions)WatchCaption(t,.022f);
        // SalonDraw also uses choiceLabels as the source of the status line.
        // Keep those ten fixed source labels intact, even between frames.
        for(int i=0;i<optionViews.Length;i++){
            var original=choiceLabels[i];
            optionViews[i]=Instantiate(original,original.transform.parent,false);
            original.GetComponent<MeshRenderer>().enabled=false;
        }
    }
    void LateUpdate(){
        if(!book||!callout)return;
        if(captions.Count==0)BindCaptions();
        if(appliedLanguage!=language){
            appliedLanguage=language;
            for(int i=0;i<optionViews.Length;i++){
                var option=optionViews[i];
                option.text=SoloGameText.Translate(choiceLabels[i].text,language);
                FitTabletLine(option,.020f,.096f);
                tabs[i].text=SoloGameText.Translate(SoloGuide.Titles[i],language);
                FitTabletLine(tabs[i],.0126f,.062f);
            }
        }
        if(selector.gameObject.activeInHierarchy)for(int i=0;i<optionViews.Length;i++){
            var color=choiceLabels[i].color;
            if(optionViews[i].color!=color)optionViews[i].color=color;
        }
        // The settings' language names, tutorial objects and chapter body
        // are authored directly in their target languages.
        foreach(var caption in captions){
            int key=caption.key;
            bool native=tableSettingsOpen&&key==1||
                key>=0&&IsMenu&&(settingsOpen?key<3:key==1&&!customPack&&!school&&!quitPending);
            caption.Refresh(native?0:language);
        }
    }
}
#endif

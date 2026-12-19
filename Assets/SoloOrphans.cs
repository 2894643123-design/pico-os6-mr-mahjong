#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    const float OrphansLength=27f;
    // Each row is the thirteen tiles BEFORE the win, in SalonRules face order.
    // The animation and the wait checks intentionally use the same arrays.
    static readonly int[][] orphanRows={
        new[]{0,   9,17,18,26,27,28,29,30,31,32,33,33},
        new[]{0,8, 9,   18,26,27,28,29,30,30,31,32,33},
        new[]{0,8, 9,17,18,26,27,28,29,30,31,32,33}
    };
    static readonly int[][] orphanWaits={
        new[]{8},new[]{17},
        new[]{0,8,9,17,18,26,27,28,29,30,31,32,33}
    };
    static readonly string[][] orphanCues={
        new[]{
            "普通国士，已有一对红中","还缺九万，只听九万","补入九万，凑齐十三种","红中作雀头，国士无双",
            "这次已有一对北风","还缺九筒，只听九筒","补入九筒，凑齐十三种","北风作雀头，国士无双",
            "六种一九牌，七种字牌","十三种各一张，没有对子","十三面听，任一种都能和","再来红中成对，国士无双"
        },
        new[]{
            "One wait. A red dragon pair","Only the 9 of Characters wins","Add it to complete all 13 types","Red pair. Thirteen Orphans",
            "This time North is the pair","Only the 9 of Dots wins","Add it to complete all 13 types","North pair. Thirteen Orphans",
            "Six terminals and seven honors","One of each, with no pair","All 13 types are winning tiles","A red pair completes the hand"
        },
        new[]{
            "通常の国士。中がすでに対子","足りない九萬だけが待ち牌","九萬で十三種が揃う","中を雀頭にして国士無双",
            "今度は北がすでに対子","足りない九筒だけが待ち牌","九筒で十三種が揃う","北を雀頭にして国士無双",
            "一九牌が六種、字牌が七種","十三種が各一枚。対子はなし","十三面待ち。どれでもアガリ","中が対子になって国士無双"
        }
    };
    string OrphansExample(float t,float length){
        lessonExamples.gameObject.SetActive(true);
        lessonStick.gameObject.SetActive(false);
        lessonDora.gameObject.SetActive(false);
        lessonPrior.gameObject.SetActive(false);

        // Nine seconds per example. Sampling by absolute time also supports
        // seeking or switching lessons without replaying intermediate frames.
        float clock=Mathf.Repeat(t,length)*(OrphansLength/length);
        int example=Mathf.Min(2,(int)(clock/9f));
        float now=clock-9f*example;
        int[] row=orphanRows[example],waits=orphanWaits[example];
        bool all=waits.Length==13;
        int win=waits[waits.Length-1];
        int pair=example==1?30:33;
        int slot=0;
        while(slot<row.Length&&row[slot]<=win)slot++;
        float open=LessonEase(now,1.73f,2.52f);
        float show=LessonEase(now,4.09f,4.68f);
        float land=LessonEase(now,5.33f,6.56f);
        float close=1-LessonEase(now,8.52f,9);
        int stage=now<2.01f?0:now<4.23f?1:now<6.56f?2:3;
        for(int i=0;i<14;i++){
            bool incoming=i==13;
            int face=incoming?win:row[i];
            int dest=incoming?slot:i+(i>=slot?1:0);
            int suit=Mathf.Min(3,face/9);
            float x=(dest-6.5f)*.031f+(suit-1.5f)*.011f;
            var target=new Vector3(x,.020f,-.248f);
            var pos=target;
            if(incoming){
                pos=Vector3.Lerp(new Vector3(x,.025f,-.132f),target,land);
                pos.y+=.046f*Mathf.Sin(land*Mathf.PI);
            }else{
                pos.x=Mathf.Lerp((i-6)*.031f,x,open);
                // Pair first, then the gap. For the thirteen-sided wait, a
                // ripple along the full row shows every tile is a candidate.
                if(!all&&face==pair)pos.y+=.013f*(1-open);
                if(all){
                    float wave=Mathf.Clamp01((now-2.06f-i*.199f)/.78f);
                    pos.y+=.019f*Mathf.Sin(Mathf.PI*wave);
                }
            }
            var tile=lessonCards[i];
            if(lessonPrint[i].sharedMesh!=faces[face])lessonPrint[i].sharedMesh=faces[face];
            tile.localPosition=pos;
            tile.localRotation=Quaternion.Euler(63,0,0);
            tile.localScale=Vector3.one*(.90f*close*(incoming?show:1));
            bool accent;
            if(all)accent=stage<3?!incoming:face==pair;
            else accent=stage==0?face==pair:incoming||(stage==3&&face==pair);
            var line=lessonLines[i];
            line.gameObject.SetActive(accent&&close>.5f);
            // Keep the underline on the missing slot as the tile travels in.
            line.localPosition=new Vector3(pos.x,.004f,target.z-.029f);
        }
        return orphanCues[language][example*4+stage];
    }
}
#endif

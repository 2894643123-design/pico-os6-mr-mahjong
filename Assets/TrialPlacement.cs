#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;

public partial class NightTable {
    void TrialPlacement(){
        TrialLobby();
        TrialCheck(language==0&&selectedStyle==0&&tablePercent==85&&!tracking.TableReady,
            "fresh Chinese four-player lobby before automatic placement");
        var originalDesk=desk.position;var originalYaw=desk.rotation;
        bool wasVisible=desk.gameObject.activeSelf;
        var originalHead=eye.transform.position;var originalView=eye.transform.rotation;
        var cursorVisible=new bool[tracking.cursors.Length];
        for(int i=0;i<cursorVisible.Length;i++)cursorVisible[i]=tracking.cursors[i].gameObject.activeSelf;
        const float dt=1f/90f;
        const int settleFrames=68; // At least 0.75 seconds at 90 Hz.
        try{
            foreach(int size in new[]{75,85,100,125}){
                SetTableSize(size,false);
                foreach(float height in new[]{1.18f,1.68f,0f}){
                    tracking.Recover();
                    // Recover only hides the table in Play Mode. Reproduce that
                    // startup state here so premature visibility is testable.
                    desk.gameObject.SetActive(false);
                    bool floor=height>0;
                    var head=floor?new Vector3(-.71f,height,1.43f):Vector3.zero;
                    float yaw=height==0?167f:height>1.4f?-64f:38f;
                    var view=Quaternion.Euler(42,yaw,0);
                    var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    string at=" at "+size+"%, eye height "+height;
                    TrialCheck(!tracking.TableReady,"recover clears automatic lock"+at);

                    // A persistent bad sample must not become a valid, stable pose.
                    for(int i=0;i<settleFrames;i++)
                        TrialCheck(!tracking.TryPlace(head,view*Vector3.forward,false,floor,dt)&&
                            !tracking.TableReady,"untracked pose rejected"+at);
                    for(int i=0;i<settleFrames;i++)
                        TrialCheck(!tracking.TryPlace(head,Vector3.down,true,floor,dt)&&
                            !tracking.TableReady,"vertical gaze rejected"+at);
                    if(floor)for(int i=0;i<settleFrames;i++)
                        TrialCheck(!tracking.TryPlace(Vector3.zero,view*Vector3.forward,true,true,dt)&&
                            !tracking.TableReady,"floor pose without height rejected"+at);

                    // Simulate startup tracking jumping in position, then yaw.
                    // Each burst is too short to lock. The three bursts together
                    // exceed the settling time if a jump fails to reset the timer.
                    var first=head+new Vector3(1.1f,0,-.57f);
                    var sideways=Quaternion.Euler(0,93,0)*forward;
                    for(int i=0;i<14;i++)
                        TrialCheck(!tracking.TryPlace(first,sideways,true,floor,dt)&&!tracking.TableReady,
                            "provisional pose rejected"+at);
                    for(int i=0;i<14;i++)
                        TrialCheck(!tracking.TryPlace(head,sideways,true,floor,dt)&&!tracking.TableReady,
                            "teleport resets stability"+at);
                    eye.transform.SetPositionAndRotation(head,view);
                    for(int i=0;i<settleFrames;i++){
                        bool ready=tracking.TryPlace(head,eye.transform.forward,true,floor,dt);
                        if(i<14)TrialCheck(!ready,"sudden turn resets stability"+at);
                        TrialCheck(ready==tracking.TableReady&&ready==desk.gameObject.activeSelf,
                            "placement, readiness and visibility agree"+at);
                    }
                    TrialCheck(tracking.TableReady,"stable pose acquires lock"+at);
                    var edge=head+forward*.18f-Vector3.up*.44f;
                    var center=edge+forward*(NightTracking.FrontEdge*size*.01f);
                    TrialCheck((desk.position-center).magnitude<.001f&&
                        (desk.TransformPoint(0,0,-NightTracking.FrontEdge)-edge).magnitude<.001f,
                        "near edge 18 cm forward and 44 cm below eyes"+at);
                    TrialCheck((desk.forward-forward).magnitude<.001f&&(desk.up-Vector3.up).magnitude<.001f,
                        "downward view projected to horizontal yaw"+at);
                    TrialCheck((eye.transform.position-head).magnitude<.0001f&&Quaternion.Angle(eye.transform.rotation,view)<.1f,
                        "placement leaves headset untouched"+at);

                    eye.transform.rotation=Quaternion.Euler(54,yaw+27,0);
                    tracking.CheckSeatOnStart();
                    TrialCheck(tracking.TableReady,"looking at Start does not reposition"+at);
                    // Lean and look aside long enough that an unintended re-lock is visible.
                    var lockedAt=desk.position;var lockedYaw=desk.rotation;
                    eye.transform.SetPositionAndRotation(first,Quaternion.LookRotation(sideways));
                    for(int i=0;i<settleFrames;i++)
                        TrialCheck(tracking.TryPlace(first,sideways,true,floor,dt)&&tracking.TableReady&&
                            (desk.position-lockedAt).magnitude<.0001f&&Quaternion.Angle(desk.rotation,lockedYaw)<.1f,
                            "locked table follows neither head nor view"+at);
                    eye.transform.SetPositionAndRotation(head-Vector3.up*.38f,view);
                    tracking.CheckSeatOnStart();
                    TrialCheck(!tracking.TableReady,"sitting down before a new game requests a fresh position"+at);
                }
            }
        }finally{
            tracking.Recover();
            SetTableSize(DefaultTable,false);
            desk.SetPositionAndRotation(originalDesk,originalYaw);
            desk.gameObject.SetActive(wasVisible);
            eye.transform.SetPositionAndRotation(originalHead,originalView);
            for(int i=0;i<cursorVisible.Length;i++)tracking.cursors[i].gameObject.SetActive(cursorVisible[i]);
            DockTablet();
        }
        TrialCheck(!tracking.TableReady&&tablePercent==85&&language==0&&selectedStyle==0,"restore after placement");
        TrialLobby();
        Debug.Log("MR_SOLO automatic placement at 90 Hz, 75/85/100/125%, seated, standing, device origin, tracking and lock passed");
    }
}
#endif

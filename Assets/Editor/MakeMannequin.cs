using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class MakeMannequin {
    const string Dir="Assets/Mannequin/";
    [InitializeOnLoadMethod] static void Init()=>EditorApplication.delayCall+=Build;
    static Transform Joint(Transform parent,string name,float x,float y,float z=0){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false); t.localPosition=new Vector3(x,y,z); return t;
    }
    static void Part(Transform parent,string name,Material mat,float y,float w,float h,float d,float z=0){
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name=name; g.transform.SetParent(parent,false);
        g.transform.localPosition=new Vector3(0,y,z);
        g.transform.localScale=new Vector3(w,h,d);
        g.GetComponent<Renderer>().sharedMaterial=mat;
    }
    static Material Paint(string name,Color c){
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=c; m.SetFloat("_Smoothness",.38f);
        AssetDatabase.CreateAsset(m,Dir+name+".mat"); return m;
    }
    static AnimationClip Clip(bool walk){
        var clip=new AnimationClip{name=walk?"Walk":"Idle",frameRate=60};
        float length=walk?.8f:3.2f;
        void Keys(string path,string prop,params float[] a){
            var curve=new AnimationCurve();
            for(int i=0;i<a.Length;i++) curve.AddKey(i*length/(a.Length-1),a[i]);
            for(int i=1;i<a.Length-1;i++) curve.SmoothTangents(i,0);
            clip.SetCurve(path,typeof(Transform),prop,curve);
        }
        void X(string path,params float[] a)=>Keys(path,"localEulerAnglesRaw.x",a);
        const string hip="Hips", chest="Hips/Spine";
        if(walk){
            Keys(hip,"m_LocalPosition.y",-.102f,-.044f,-.102f,-.044f,-.102f);
            Keys(chest,"localEulerAnglesRaw.y",-9,0,9,0,-9);
            X(chest,7,5,7,5,7);
            X(chest+"/Head",-5,-3,-5,-3,-5);
        } else {
            Keys(hip,"m_LocalPosition.y",-.04f,-.029f,-.04f);
            X(chest,2,-1,2); X(chest+"/Head",-2,2,-2);
            Keys(chest,"localEulerAnglesRaw.y",-2,2,-2);
        }
        foreach(string side in new[]{"L","R"}){
            string leg=hip+"/"+side+"Thigh", arm=chest+"/"+side+"Arm";
            void Swing(string path,float idle,params float[] values){
                if(!walk){X(path,idle,idle+2,idle);return;}
                var a=new float[9];
                for(int i=0;i<9;i++) a[i]=values[(i+(side=="L"?0:4))%8];
                X(path,a);
            }
            Swing(leg,-3,-34,-23,-7,9,23,12,-10,-29);
            Swing(leg+"/Knee",5,6,16,12,8,12,48,58,32);
            Swing(leg+"/Knee/Ankle",-3,22,7,-5,-17,-24,-25,-33,-7);
            Swing(arm,4,30,22,4,-14,-24,-16,3,22);
            Swing(arm+"/Elbow",-10,-12,-15,-24,-32,-36,-27,-18,-12);
        }
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=true; AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,Dir+clip.name+".anim"); return clip;
    }
    static void Build(){
        var s=SceneManager.GetActiveScene();
        if(s.path!="Assets/game.unity" || s.isDirty || EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.IsValidFolder("Assets/Mannequin"))return;
        var p=GameObject.Find("Player");
        if(!p)return;
        AssetDatabase.CreateFolder("Assets","Mannequin");
        var blue=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game1Player.mat");
        var white=Paint("Porcelain",new Color(.92f,.96f,1));
        var dark=Paint("Graphite",new Color(.08f,.13f,.21f));
        var c=AnimatorController.CreateAnimatorControllerAtPath(Dir+"Player.controller");
        c.AddParameter("Speed",AnimatorControllerParameterType.Float);
        c.AddParameter("Rate",AnimatorControllerParameterType.Float);
        var sm=c.layers[0].stateMachine;
        var idle=sm.AddState("Idle",new Vector3(250,60));
        var walk=sm.AddState("Walk",new Vector3(520,60));
        sm.defaultState=idle;
        idle.motion=Clip(false); walk.motion=Clip(true);
        walk.speedParameter="Rate"; walk.speedParameterActive=true;
        void Link(AnimatorState a,AnimatorState b,AnimatorConditionMode mode,float t){
            var tr=a.AddTransition(b);tr.hasExitTime=false;tr.hasFixedDuration=true;tr.duration=.13f;
            tr.AddCondition(mode,t,"Speed");
        }
        Link(idle,walk,AnimatorConditionMode.Greater,.12f);
        Link(walk,idle,AnimatorConditionMode.Less,.08f);
        var root=Joint(p.transform,"Mannequin",0,0);
        root.localRotation=Quaternion.Euler(0,160,0);
        var hips=Joint(root,"Hips",0,-.04f);
        Part(hips,"Pelvis",blue,0,.4f,.26f,.29f);
        var spine=Joint(hips,"Spine",0,.1f);
        Part(spine,"Core",dark,.085f,.31f,.31f,.24f);
        Part(spine,"Chest",blue,.295f,.51f,.45f,.32f);
        Part(spine,"Badge",white,.32f,.11f,.11f,.035f,.156f);
        Part(spine,"Neck",dark,.51f,.15f,.2f,.15f);
        var head=Joint(spine,"Head",0,.56f);
        Part(head,"Helmet",white,.16f,.34f,.41f,.35f);
        Part(head,"Visor",dark,.16f,.296f,.155f,.145f,.114f);
        foreach(int sign in new[]{-1,1}){
            string side=sign<0?"L":"R";
            var arm=Joint(spine,side+"Arm",sign*.286f,.39f);
            arm.localRotation=Quaternion.Euler(0,0,sign*8);
            Part(arm,"Shoulder",blue,0,.19f,.19f,.19f);
            Part(arm,"UpperArm",white,-.16f,.14f,.31f,.14f);
            var elbow=Joint(arm,"Elbow",0,-.317f);
            Part(elbow,"Joint",dark,0,.12f,.12f,.12f);
            Part(elbow,"Forearm",white,-.15f,.135f,.285f,.14f);
            Part(elbow,"Glove",blue,-.345f,.136f,.19f,.15f);
            var leg=Joint(hips,side+"Thigh",sign*.115f,0);
            Part(leg,"ThighShell",white,-.2f,.194f,.43f,.214f);
            var knee=Joint(leg,"Knee",0,-.42f);
            Part(knee,"Joint",dark,0,.16f,.16f,.16f);
            Part(knee,"Shin",white,-.208f,.157f,.4f,.174f);
            var ankle=Joint(knee,"Ankle",0,-.42f);
            Part(ankle,"Boot",blue,-.04f,.19f,.16f,.34f,.055f);
        }
        root.gameObject.AddComponent<Animator>().runtimeAnimatorController=c;
        root.gameObject.AddComponent<MannequinMotion>();
        p.GetComponent<MeshRenderer>().enabled=false;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(s);
        if(EditorSceneManager.SaveScene(s))Debug.Log("Mannequin saved");
    }
}

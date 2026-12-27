using System;

using UnityEngine;
using UnityEngine.AI;

namespace LastDetour.Witnesses
{
    [DisallowMultipleComponent]
    public sealed class WitnessVisualMotion : MonoBehaviour
    {
        [Serializable] public sealed class Motion
        {
            public string title;
            public float length;
            public Vector3[] hips;
            public Quaternion[] rotations;
        }

        [HideInInspector] public Transform[] bones;
        [HideInInspector] public Motion[] clips;
        
        [HideInInspector] public Renderer[] hidden;
        [HideInInspector] public NavMeshAgent agent;
        [Range(.04f,.25f)] public float blendTime=.14f;

        int active;
        float clock,transition,panic;
        bool running;
        Quaternion[] from;
        Vector3 origin;
        public float fleeThreshold=2.65f;

        void OnEnable(){
            if(bones==null||bones.Length!=17||clips==null||clips.Length!=4||!agent)return;
            from=new Quaternion[bones.Length];
            active=0;clock=0;transition=1;panic=0;running=false;
            Apply(1);
        }
        void Switch(int index,float start=0)
        {
            for(int i=0;i<bones.Length;i++) from[i]=bones[i].localRotation;
            origin=bones[0].localPosition;
            clock=start;active=index;transition=0;
        }

        void LateUpdate()
        {

            if(from==null||!agent||Time.deltaTime<=0)return;
            float dt=Time.deltaTime;
            float speed=agent.isActiveAndEnabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0;
            bool fast=speed>(running?fleeThreshold*.78f:fleeThreshold);
            if(fast&&!running)panic=.24f;
            running=fast;
            int next=fast?(panic>0?3:2):(speed>(active==1? .07f:.15f)?1:0);
            if(next!=active)Switch(next);
            panic=Mathf.Max(0,panic-dt);
            float rate=active==3?1.45f:active==0?1:Mathf.Clamp(speed/(active==1?1.5f:5f),.4f,1.55f);
            clock=Mathf.Repeat(clock+dt*rate,clips[active].length);
            transition=Mathf.Min(1,transition+dt/(active==3? .065f:blendTime));
            Apply(Mathf.SmoothStep(0,1,transition));
        }

        void Apply(float mix)
        {
            var m=clips[active];
            int count=m.hips.Length;
            float frame=Mathf.Clamp01(clock/m.length)*(count-1);
            int a=Mathf.Min((int)frame,count-2),b=a+1;
            float t=frame-a;
            Vector3 hip=Vector3.Lerp(m.hips[a],m.hips[b],t);
            bones[0].localPosition=Vector3.Lerp(origin,hip,mix);
            for(int i=0;i<bones.Length;i++)
            {
                Quaternion q=Quaternion.Slerp(m.rotations[count*i+a],m.rotations[count*i+b],t);
                bones[i].localRotation=mix>=1?q:Quaternion.Slerp(from[i],q,mix);
            }
        }
    }
}

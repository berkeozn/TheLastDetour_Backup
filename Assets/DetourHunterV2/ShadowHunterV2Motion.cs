using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace LastDetour.HunterV2
{
    [DisallowMultipleComponent]
    public sealed class ShadowHunterV2Motion : MonoBehaviour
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
        [HideInInspector] public MonoBehaviour brain;
        [HideInInspector] public GameObject previousModel;
        [HideInInspector] public NavMeshAgent agent;
        [Range(.04f,.25f)] public float blendTime=.14f;
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo attack,delay;
        bool lastAttack;
        int active;
        float clock,transition,hitDelay;
        Quaternion[] from;
        Vector3 origin;

        void OnEnable()
        {
            if(bones==null || bones.Length==0 || clips==null || clips.Length!=4 || !agent || !brain)
            {
                enabled=false;
                return;
            }
            attack=brain.GetType().GetField("isAttacking",Flags);
            delay=brain.GetType().GetField("attackDelay",Flags);
            if(attack==null || attack.FieldType!=typeof(bool) || delay==null || delay.FieldType!=typeof(float))
                { attack=null; Debug.LogWarning("HunterAI alanları bulunamadı. Saldırı senkronu kapalı.",this); }
            from=new Quaternion[bones.Length];
            active=0;clock=0;transition=1;lastAttack=false;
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
            if(!brain || !agent || Time.deltaTime<=0)return;
            float dt=Time.deltaTime;
            float speed=agent.isActiveAndEnabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            bool attacking=brain.isActiveAndEnabled && attack!=null && delay!=null && (bool)attack.GetValue(brain);
            if(attacking && !lastAttack)
            {
                hitDelay=Mathf.Max(.03f,(float)delay.GetValue(brain));
                Switch(3);
            }
            if(active==3)
            {
                if(lastAttack && !attacking && clock<.4f && (clock*hitDelay/.4f+dt+.012f)<hitDelay)
                    Switch(0);
                else
                {
                    clock+=dt*(clock<.4f ? .4f/hitDelay : 1f);
                    if(clock>=clips[3].length || (!attacking && speed>.7f && clock>.48f))Switch(0);
                }
            }
            lastAttack=attacking;
            if(active!=3)
            {
                int next=speed<(active==0? .17f:.09f) ? 0 : speed>(active==2?2.8f:3.2f) ? 2 : 1;
                if(next!=active)
                {
                    float phase=active==0||next==0?0:clock/clips[active].length;
                    Switch(next,phase*clips[next].length);
                }
                float rate=active==0?1f:Mathf.Clamp(speed/(active==1?2f:5.5f),.36f,1.55f);
                clock=Mathf.Repeat(clock+dt*rate,clips[active].length);
            }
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

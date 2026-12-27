using UnityEngine;
namespace LastDetour.Shelter
{
    public sealed class ShelterDoor : MonoBehaviour, IInteractable
    {
        public Transform shutter;
        public Transform player;
        public AudioSource motor;
        private bool opening;
        private float amount;
        private bool Occupied(){
            if(!player)return true;
            Vector3 p=transform.InverseTransformPoint(player.position);
            return Mathf.Abs(p.x)<.98f && Mathf.Abs(p.z)<1.65f;
        }
        public string GetInteractionText(){
            if(amount>0 && amount<1)return "";
            if(opening && Occupied())return "Kapı eşiğinden uzaklaş";
            return opening?"[F] Kapıyı kapat":"[F] Kapıyı aç";
        }
        public void Interact(){
            if(Time.timeScale<=0 || (amount>0 && amount<1) || (opening&&Occupied()))return;
            Move(!opening);
        }
        void Move(bool up){
            opening=up;
            if(motor&&motor.clip){motor.pitch=up? .94f:.74f;motor.Play();}
        }
        void Update(){
            if(Time.timeScale<=0)return;
            if(!opening&&amount>0&&Occupied())Move(true);
            float target=opening?1:0;
            if(amount==target)return;
            amount=Mathf.MoveTowards(amount,target,Time.deltaTime/1.12f);
            shutter.localPosition=Vector3.up*Mathf.SmoothStep(0,2.41f,amount);
        }
    }
}

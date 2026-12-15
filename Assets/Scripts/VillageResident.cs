using UnityEngine;
using UnityEngine.AI;

public sealed class VillageResident : MonoBehaviour
{
    public string Kind {get; private set;}
    public bool Hostile {get; private set;}
    public bool Friendly => Kind!="Knight" && Kind!="Wolf";
    public float Height => Kind=="Wolf" || Kind=="Pig" ? 1.15f : 2.3f;
    public bool Alive => !hp || hp.IsAlive;
    public Vector3 Home {get; private set;}
    public bool Talking {get;set;}
    BriarVillage village;
    NavMeshAgent motor;
    VillageActor body;
    Health hp;
    float nextMove, nextAttack, lastHit;
    bool Wolf => Kind=="Wolf";

    public void Configure(BriarVillage owner,string type,Vector3 home)
    {
        village=owner;
        Kind=type;
        Home=home;
        var capsule=gameObject.AddComponent<CapsuleCollider>();
        capsule.height=Height;
        capsule.center=Vector3.up*Height*.5f;
        capsule.radius=.51f;
        motor=gameObject.AddComponent<NavMeshAgent>();
        motor.radius=.39f;
        motor.speed=1.3f;
        motor.acceleration=20;
        motor.angularSpeed=540;
        motor.stoppingDistance=.15f;
        body=VillageActor.Attach(gameObject,Kind);
        if(!Friendly)
        {
            hp=gameObject.AddComponent<Health>();
            hp.SetMax(Wolf?82:185);
            hp.OnDamaged+=Provoke;
            hp.OnDeath+=Fall;
        }
        nextMove=Time.time+Random.Range(2,6);
    }

    void Provoke(Health victim)
    {
        lastHit=Time.time;
        VillageAudio.Play("hit",transform.position);
        Engage();
    }

    void Engage()
    {
        if(Hostile) return;
        Hostile=true;
        nextMove=0;
        motor.speed=Wolf?4.3f:3.5f;
        VillageAudio.Play(Wolf?"wolf":"knight",transform.position);
    }

    public void ResetThreat()
    {
        if(!Alive || Friendly) return;
        Hostile=false;
        motor.speed=2.2f;
        motor.SetDestination(Home);
        nextMove=Time.time+6;
    }

    void Fall(Health victim)
    {
        Hostile=false;
        motor.enabled=false;
        body.Motion(false);
        VillageAudio.Play("death",transform.position);
        village.Defeated(this);
    }

    public void Greet()
    {
        Talking=true;
        motor.ResetPath();
        FacePlayer();
        body.Strike();
        VillageAudio.Play(Kind=="Pig"?"pig":Kind=="Baker"?"baker":"talk",transform.position);
    }

    void FacePlayer()
    {
        var delta=village.Hero.position-transform.position;
        delta.y=0;
        if(delta.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(delta);
    }

    void Update()
    {
        if(!Alive)
        {
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,transform.eulerAngles.y,87),Time.deltaTime*180);
            return;
        }
        body.Motion(motor.velocity.sqrMagnitude>.05f);
        if(Talking) return;
        float range=Vector3.Distance(transform.position,village.Hero.position);
        if(Wolf && range<5.2f && village.Hero.position.x>19) Engage();
        if(Hostile)
        {
            if(range>16 || Vector3.Distance(transform.position,Home)>18)
            {
                ResetThreat();
                return;
            }
            if(range<1.85f && !motor.Raycast(village.Hero.position,out _))
            {
                motor.ResetPath();
                FacePlayer();
                if(Time.time>=nextAttack)
                {
                    nextAttack=Time.time+(Wolf?1.5f:1.85f);
                    body.Strike();
                    VillageAudio.Play("attack",transform.position);
                    village.Hurt(Wolf?9:16);
                }
            }
            else if(Time.time>nextMove)
            {
                motor.SetDestination(village.Hero.position);
                nextMove=Time.time+.17f;
            }
            return;
        }
        if(hp && Time.time-lastHit>6) hp.Heal(Time.deltaTime*15);
        if(Time.time<nextMove) return;
        nextMove=Time.time+Random.Range(4f,8f);
        var step=Random.insideUnitCircle*(Friendly?1.35f:2.3f);
        if(NavMesh.SamplePosition(Home+new Vector3(step.x,0,step.y),out var pos,1,NavMesh.AllAreas))
        {
            motor.speed=1.3f;
            motor.SetDestination(pos.position);
        }
    }
}

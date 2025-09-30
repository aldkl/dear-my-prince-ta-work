using UnityEngine;
using UnityEngine.UIElements;

public class SaccoProjective : ProjectiveBase
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private float maxSpeed;
    [SerializeField] private float MaxSpeedTime;
    private float SpeedPersentTime;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void FixedUpdate()
    {
        SpeedPersentTime += Time.deltaTime;
        float speedpersent = SpeedPersentTime / Mathf.Max(MaxSpeedTime, float.Epsilon);
        if (speedpersent  >= 1.0f) {
            SpeedPersentTime = MaxSpeedTime;
            speedpersent = 1.0f;
        } 

         transform.position += direction * Time.deltaTime * (Speed + (speedpersent * speedpersent * (maxSpeed - Speed)));
        if ((StartPosition - transform.position).magnitude > MaxDistance) { 
            Destroy(gameObject);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        GameObject HitObject = other.gameObject;
        bool LifeCheck = true;

        if (HitObject.tag == "Monster")
        {
            if (Nation == UnitNation.PLAYER)
            {

                Destroy(gameObject);
            }
            return;
        }
        else if (HitObject.tag == "Player")
        {
            if (Nation == UnitNation.MONSTER)
            {
                Player player = HitObject.GetComponent<Player>();
                if (player != null)
                    player.TakeDamage((int)Damage, transform.position);
                Destroy(gameObject);
            }
            return;
        }
        else if (HitObject.layer == LayerMask.NameToLayer("Ground")) { 
           Destroy(gameObject);

        }
    }
}

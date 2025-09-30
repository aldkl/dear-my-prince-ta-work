using UnityEngine;

public class ProjectiveBase : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public enum UnitNation {
    PLAYER,
    MONSTER,
    NON}


    protected Rigidbody rb;
    protected Collider collider;
    protected Vector3 StartPosition;


    protected float Damage;
    protected float Speed;
    protected UnitNation Nation;
    protected Vector3 direction;

    [SerializeField] protected float MaxDistance;



    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        collider = GetComponent<Collider>();
    }

    public void init(float damage, float speed,UnitNation nation,Vector3 dir)
    {
        Damage = damage;
        Speed = speed;
        Nation = nation;
        direction = dir;
        StartPosition = transform.position;
    }

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

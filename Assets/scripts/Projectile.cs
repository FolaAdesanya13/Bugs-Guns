using UnityEngine;

/*will change later, just wanted a base to see ideation*/
public class Projectile : MonoBehaviour
{
    private Vector3 startPosition;
    private float maxRange = 100f;
    private float speed = 50f;
    private Rigidbody rb;

    void Start()
    {
        startPosition = transform.position;
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }
    }

    void FixedUpdate()
    {
        transform.Translate(Vector3.forward * speed * Time.fixedDeltaTime);

        float distanceTraveled = Vector3.Distance(startPosition, transform.position);
        if (distanceTraveled >= maxRange)
        {
            Destroy(gameObject);
        }
    }

    public void Initialize(Vector3 position, Quaternion rotation, float projectileSpeed, float projectileRange)
    {
        transform.position = position;
        transform.rotation = rotation;
        startPosition = position;
        speed = projectileSpeed;
        maxRange = projectileRange;
    }

    void OnTriggerEnter(Collider collision)
    {

        if (collision.CompareTag("Enemy"))
        {
            Destroy(gameObject);
        }
    }
}

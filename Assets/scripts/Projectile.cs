using UnityEngine;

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
        // Move projectile forward
        transform.Translate(Vector3.forward * speed * Time.fixedDeltaTime);

        // Check if projectile has traveled beyond max range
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
        // Handle collision with enemies here if needed
        // For now, just destroy on impact
        if (collision.CompareTag("Enemy"))
        {
            // Add enemy damage logic here
            Destroy(gameObject);
        }
    }
}

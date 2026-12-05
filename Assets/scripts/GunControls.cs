using UnityEngine;
using UnityEngine.InputSystem;

public class GunControls : MonoBehaviour
{
    private bool isShooting;
    [SerializeField] private GameObject gun;
    private float range = 100f;
    [SerializeField] private GameObject impactEffect;
    float damage = 5f;

    public Vector3 GunPosition => gun.transform.position;
    public Vector3 GunDirection => gun.transform.forward;

    public bool GetHit(out RaycastHit hit) {
        return Physics.Raycast(
            GunPosition,
            GunDirection,
            out hit,
            range,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    public Vector3 GetAimPoint() {
        if(GetHit(out RaycastHit hit)) {
            return hit.point;
        }

        return GunPosition + GunDirection * range;
    }

    void Start()
    {
        isShooting = false;
    }

    void Update()
    {
        if (isShooting) ShootLogic();
    }

    public void Shoot(InputAction.CallbackContext input)
    {
        if (input.started)
        {
            isShooting = true;
        }
        if (input.canceled)
        {
            isShooting = false;
        }
    }

    void ShootLogic()
    {
        RaycastHit hit;
        GameObject impact = null;
        // Physics.Raycast(gun.transform.position, gun.transform.forward, out hit, range)
        if (GetHit(out hit))
        {
            if (impactEffect != null)
            {
                EnemyHealth target = hit.transform.GetComponent<EnemyHealth>();
                if (target != null) target.TakeDamage(damage);

                impact = Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(impact, 0.4f);
            }
        }
    }
}

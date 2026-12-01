using UnityEngine;
using UnityEngine.InputSystem;

public class GunControls : MonoBehaviour
{
    private bool isShooting;
    [SerializeField] private GameObject gun;
    private float range = 100f;
    [SerializeField] private GameObject impactEffect;
    float damage = 5f;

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

        if (Physics.Raycast(gun.transform.position, gun.transform.forward, out hit, range))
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

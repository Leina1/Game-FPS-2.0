using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    public Gun gun;
    public Transform gunHolder;
    private bool isHoldingShoot = false;

    void OnShoot()
    {
        isHoldingShoot = true;
    }

    void OnShootRelease()
    {
        isHoldingShoot = false;
    }

    void OnReload()
    {
        if (gun != null)
        {
            gun.TryReload();
        }
    }

    void Update()
    {
        if (isHoldingShoot && gun != null)
        {
            gun.Shoot();
        }
    }
    public void OnDrop()
    {
        if (TryGetComponent(out WeaponManager weaponManager))
        {
            weaponManager.DropCurrentPrimary();
            return;
        }

        if (gun != null)
        {
            gun.Drop();
            gun = null;
        }
    }
}
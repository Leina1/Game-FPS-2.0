using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponManager : MonoBehaviour
{
    [Header("References")]
    public PlayerShooting playerShooting;
    public Transform gunHolder;

    [Header("Slot 2 (Default Secondary)")]
    public GameObject glockPrefab;

    [Header("Slot 3 & 4 (Grenades)")]
    public GameObject nadeHeldPrefab;
    public GameObject smokeHeldPrefab;
    public GameObject nadeThrownPrefab;
    public GameObject smokeThrownPrefab;
    public float throwForce = 14f;

    private Gun primaryWeapon;   // Slot 1
    private Gun secondaryWeapon; // Slot 2 (Glock)
    private GameObject nadeHeldObj;   // Slot 3
    private GameObject smokeHeldObj;  // Slot 4
    private bool hasNade = false;
    private bool hasSmoke = false;
    private int currentSlot = 2;

    public Gun PrimaryWeapon => primaryWeapon;
    public Gun SecondaryWeapon => secondaryWeapon;
    public bool HasNade => hasNade;
    public bool HasSmoke => hasSmoke;
    public int CurrentSlot => currentSlot;

    void Start()
    {
        if (playerShooting == null)
        {
            playerShooting = GetComponent<PlayerShooting>();
        }

        if (gunHolder == null && playerShooting != null)
        {
            gunHolder = playerShooting.gunHolder;
        }

        InitializeSlots();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Do not switch slots or throw while shop/UI has disabled PlayerShooting
        if (playerShooting != null && !playerShooting.enabled)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            if (primaryWeapon != null) SelectSlot(1);
        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            if (secondaryWeapon != null) SelectSlot(2);
        }
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
        {
            if (hasNade) SelectSlot(3);
        }
        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
        {
            if (hasSmoke) SelectSlot(4);
        }
        else if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            if ((currentSlot == 3 && hasNade) || (currentSlot == 4 && hasSmoke))
            {
                ThrowCurrentGrenade();
            }
        }
    }

    private void InitializeSlots()
    {
        if (gunHolder == null)
            return;

        Gun[] existingGuns = gunHolder.GetComponentsInChildren<Gun>(true);
        foreach (Gun g in existingGuns)
        {
            if (g == null) continue;

            if (secondaryWeapon == null && g.gameObject.name.Contains("Glock"))
            {
                secondaryWeapon = g;
            }
            else if (primaryWeapon == null)
            {
                primaryWeapon = g;
            }
        }

        if (secondaryWeapon == null && glockPrefab != null)
        {
            GameObject glockObj = Instantiate(glockPrefab, gunHolder);
            secondaryWeapon = glockObj.GetComponent<Gun>();
        }

        if (primaryWeapon != null)
        {
            SelectSlot(1);
        }
        else if (secondaryWeapon != null)
        {
            SelectSlot(2);
        }
    }

    public bool BuyNade()
    {
        if (hasNade) return false;
        hasNade = true;

        if (nadeHeldObj == null && nadeHeldPrefab != null && gunHolder != null)
        {
            nadeHeldObj = Instantiate(nadeHeldPrefab, gunHolder);
            nadeHeldObj.transform.localPosition = new Vector3(0.22f, -0.18f, 0.42f);
            nadeHeldObj.transform.localRotation = Quaternion.identity;
            nadeHeldObj.SetActive(false);
        }
        return true;
    }

    public bool BuySmoke()
    {
        if (hasSmoke) return false;
        hasSmoke = true;

        if (smokeHeldObj == null && smokeHeldPrefab != null && gunHolder != null)
        {
            smokeHeldObj = Instantiate(smokeHeldPrefab, gunHolder);
            smokeHeldObj.transform.localPosition = new Vector3(0.22f, -0.18f, 0.42f);
            smokeHeldObj.transform.localRotation = Quaternion.identity;
            smokeHeldObj.SetActive(false);
        }
        return true;
    }

    private void ThrowCurrentGrenade()
    {
        bool throwingNade = (currentSlot == 3 && hasNade);
        bool throwingSmoke = (currentSlot == 4 && hasSmoke);
        if (!throwingNade && !throwingSmoke) return;

        GameObject prefabToThrow = throwingNade ? nadeThrownPrefab : smokeThrownPrefab;
        Camera cam = Camera.main;
        if (cam == null && playerShooting != null)
        {
            cam = playerShooting.GetComponentInChildren<Camera>();
        }

        if (prefabToThrow != null && cam != null)
        {
            Vector3 spawnPos = cam.transform.position + cam.transform.forward * 0.6f;
            GameObject thrown = Instantiate(prefabToThrow, spawnPos, cam.transform.rotation);
            if (thrown.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce(cam.transform.forward * throwForce + Vector3.up * 2f, ForceMode.Impulse);
            }
        }

        if (throwingNade)
        {
            hasNade = false;
            if (nadeHeldObj != null) nadeHeldObj.SetActive(false);
        }
        else
        {
            hasSmoke = false;
            if (smokeHeldObj != null) smokeHeldObj.SetActive(false);
        }

        if (primaryWeapon != null)
        {
            SelectSlot(1);
        }
        else if (secondaryWeapon != null)
        {
            SelectSlot(2);
        }
    }

    public void EquipPrimaryWeapon(GameObject weaponPrefab)
    {
        if (weaponPrefab == null || gunHolder == null)
            return;

        if (primaryWeapon != null)
        {
            primaryWeapon.CancelReloadAndResetPose();
            Destroy(primaryWeapon.gameObject);
            primaryWeapon = null;
        }

        GameObject newWeapon = Instantiate(weaponPrefab, gunHolder);
        primaryWeapon = newWeapon.GetComponent<Gun>();

        if (primaryWeapon != null)
        {
            SelectSlot(1);
        }
    }

    public void EquipPrimaryFromShop(GameObject weaponPrefab)
    {
        if (weaponPrefab == null || gunHolder == null)
            return;

        if (primaryWeapon != null)
        {
            primaryWeapon.CancelReloadAndResetPose();
            primaryWeapon.Drop();
            primaryWeapon = null;
        }

        GameObject newWeapon = Instantiate(weaponPrefab, gunHolder);
        primaryWeapon = newWeapon.GetComponent<Gun>();

        if (primaryWeapon != null)
        {
            SelectSlot(1);
        }
    }

    public void RemovePrimaryWithoutDrop()
    {
        if (primaryWeapon != null)
        {
            primaryWeapon.CancelReloadAndResetPose();
            Destroy(primaryWeapon.gameObject);
            primaryWeapon = null;
        }

        if (secondaryWeapon != null)
        {
            SelectSlot(2);
        }
        else if (playerShooting != null)
        {
            playerShooting.gun = null;
        }
    }

    public void RefundNade()
    {
        hasNade = false;
        if (nadeHeldObj != null) nadeHeldObj.SetActive(false);

        if (currentSlot == 3)
        {
            if (primaryWeapon != null) SelectSlot(1);
            else if (secondaryWeapon != null) SelectSlot(2);
            else if (playerShooting != null) playerShooting.gun = null;
        }
    }

    public void RefundSmoke()
    {
        hasSmoke = false;
        if (smokeHeldObj != null) smokeHeldObj.SetActive(false);

        if (currentSlot == 4)
        {
            if (primaryWeapon != null) SelectSlot(1);
            else if (secondaryWeapon != null) SelectSlot(2);
            else if (playerShooting != null) playerShooting.gun = null;
        }
    }

    public void EquipPrimaryFromPickup(GameObject weaponPrefab, int savedAmmo = -1)
    {
        if (weaponPrefab == null || gunHolder == null)
            return;

        if (primaryWeapon != null)
        {
            primaryWeapon.CancelReloadAndResetPose();
            primaryWeapon.Drop();
            primaryWeapon = null;
        }

        GameObject newWeapon = Instantiate(weaponPrefab, gunHolder);
        primaryWeapon = newWeapon.GetComponent<Gun>();

        if (savedAmmo >= 0 && primaryWeapon != null)
        {
            primaryWeapon.SetInitialAmmo(savedAmmo);
        }

        if (primaryWeapon != null)
        {
            SelectSlot(1);
        }
    }

    public void DropCurrentPrimary()
    {
        if (currentSlot != 1 || primaryWeapon == null)
            return;

        primaryWeapon.CancelReloadAndResetPose();
        primaryWeapon.Drop();
        primaryWeapon = null;

        if (secondaryWeapon != null)
        {
            SelectSlot(2);
        }
        else if (playerShooting != null)
        {
            playerShooting.gun = null;
        }
    }

    public void SelectSlot(int slot)
    {
        if (slot == 1 && primaryWeapon == null) return;
        if (slot == 2 && secondaryWeapon == null) return;
        if (slot == 3 && !hasNade) return;
        if (slot == 4 && !hasSmoke) return;

        Gun activeBefore = (currentSlot == 1) ? primaryWeapon : (currentSlot == 2 ? secondaryWeapon : null);
        if (activeBefore != null)
        {
            activeBefore.CancelReloadAndResetPose();
        }

        currentSlot = slot;

        if (primaryWeapon != null) primaryWeapon.gameObject.SetActive(slot == 1);
        if (secondaryWeapon != null) secondaryWeapon.gameObject.SetActive(slot == 2);
        if (nadeHeldObj != null) nadeHeldObj.SetActive(slot == 3 && hasNade);
        if (smokeHeldObj != null) smokeHeldObj.SetActive(slot == 4 && hasSmoke);

        if (playerShooting != null)
        {
            playerShooting.gun = (slot == 1) ? primaryWeapon : (slot == 2 ? secondaryWeapon : null);
        }
    }
}

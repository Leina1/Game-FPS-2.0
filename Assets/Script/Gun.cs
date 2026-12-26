using UnityEngine;
using System.Collections;

public class Gun : MonoBehaviour
{
    [Header("Gun Stats")]
    public float reloadTime = 1f;
    public float fireRate = 0.12f;
    public int magSize = 30;
    public float bodyDamage = 45f;
    public float headshotDamage = 120f;

    [Header("References")]
    public GameObject bullet;
    public Transform bulletSpawnPoint;
    public GameObject weaponFlash;
    public PlayerLook playerLook;
    public GameObject droppedWeapon; // Kéo object Player vào ô này trên Inspector

    [Header("Visual Recoil (Súng giật trên tay)")]
    public float recoilDistance = 0.08f;
    public float recoilKickUp = 2f;
    public float recoilSpeed = 12f;

    [Header("Camera Recoil (Ghìm tâm chuột)")]
    public float cameraVerticalRecoil = 2.2f;   // Độ nảy tâm lên trên mỗi viên
    public float cameraHorizontalRecoil = 0.8f; // Độ lắc tâm sang trái/phải ngẫu nhiên

  

    private int currentAmmo;
    private int initialAmmoOverride = -1;
    private bool isReloading = false;
    private float nextTimeToFire = 0f;

    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => isReloading;

    public void SetInitialAmmo(int ammo)
    {
        initialAmmoOverride = Mathf.Clamp(ammo, 0, magSize);
        currentAmmo = initialAmmoOverride;
    }

    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private bool hasInitializedPose = false;
    private Vector3 reloadRotationOffset = new Vector3(66, 50, 50);

    void Start()
    {
        currentAmmo = (initialAmmoOverride >= 0) ? initialAmmoOverride : magSize;
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;
        hasInitializedPose = true;

        // Tự tìm PlayerLook trên object cha nếu bạn quên kéo thả ngoài Inspector
        if (playerLook == null)
        {
            playerLook = GetComponentInParent<PlayerLook>();
        }
    }

    public void Shoot()
    {
        if (isReloading)
            return;

        if (currentAmmo <= 0)
        {
            StartCoroutine(Reload());
            return;
        }

        if (Time.time >= nextTimeToFire)
        {
            nextTimeToFire = Time.time + fireRate;
            currentAmmo--;

            if (bullet != null && bulletSpawnPoint != null)
            {
                // Bắn Ray từ chính giữa Viewport Camera (0.5, 0.5) để đạn từ đầu nòng hội tụ đúng tâm ngắm
                Quaternion shootDirection = bulletSpawnPoint.rotation;
                Camera mainCam = Camera.main;
                if (mainCam == null && playerLook != null && playerLook.cam != null)
                {
                    mainCam = playerLook.cam.GetComponent<Camera>();
                }

                if (mainCam != null)
                {
                    Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                    int ignoreMask = 1 << LayerMask.NameToLayer("Ignore Raycast");
                    int playerLayer = LayerMask.NameToLayer("Player");
                    if (playerLayer >= 0) ignoreMask |= (1 << playerLayer);
                    int rayMask = ~ignoreMask;

                    Vector3 targetPoint = ray.GetPoint(150f);
                    if (Physics.Raycast(ray, out RaycastHit hit, 150f, rayMask, QueryTriggerInteraction.Collide) && hit.distance > 0.5f)
                    {
                        targetPoint = hit.point;
                    }

                    Vector3 aimDir = (targetPoint - bulletSpawnPoint.position).normalized;
                    if (aimDir.sqrMagnitude > 0.0001f)
                    {
                        shootDirection = Quaternion.LookRotation(aimDir);
                    }
                }

                GameObject spawned = Instantiate(bullet, bulletSpawnPoint.position, shootDirection);
                if (spawned.TryGetComponent(out Bullet b))
                {
                    b.damage = bodyDamage;
                    b.headshotDamage = headshotDamage;
                }
            }

            if (weaponFlash != null && bulletSpawnPoint != null)
            {
                GameObject flash = Instantiate(weaponFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation, bulletSpawnPoint);
                Destroy(flash, 0.08f);
            }

            // Đẩy tâm Camera hất lên để người chơi phải kéo chuột ghìm súng
            if (playerLook != null)
            {
                playerLook.AddRecoil(cameraVerticalRecoil, cameraHorizontalRecoil);
            }

            CrosshairUI.NotifyShoot();

            StopCoroutine(nameof(Recoil));
            StartCoroutine(nameof(Recoil));

            if (currentAmmo <= 0)
            {
                StartCoroutine(Reload());
            }
        }
    }

    IEnumerator Reload()
    {
        if (isReloading)
            yield break;

        isReloading = true;

        if (TryGetComponent(out SniperScope scope))
        {
            scope.ExitScope();
        }

        transform.localPosition = initialPosition;

        Quaternion targetRotation = Quaternion.Euler(initialRotation.eulerAngles + reloadRotationOffset);
        float halfReloadTime = reloadTime / 2f;
        float t = 0f;

        while (t < halfReloadTime)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(initialRotation, targetRotation, t / halfReloadTime);
            yield return null;
        }

        t = 0f;
        while (t < halfReloadTime)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(targetRotation, initialRotation, t / halfReloadTime);
            yield return null;
        }

        transform.localRotation = initialRotation;
        currentAmmo = magSize;
        isReloading = false;
    }

    public void TryReload()
    {
        if (isReloading || currentAmmo == magSize)
            return;

        StartCoroutine(Reload());
    }

    public void CancelReloadAndResetPose()
    {
        StopAllCoroutines();
        isReloading = false;

        if (hasInitializedPose)
        {
            transform.localPosition = initialPosition;
            transform.localRotation = initialRotation;
        }

        if (TryGetComponent(out SniperScope scope))
        {
            scope.ExitScope();
        }
    }

    private IEnumerator Recoil()
    {
        Vector3 recoilTargetPos = initialPosition + new Vector3(0f, 0f, -recoilDistance);
        Quaternion recoilTargetRot = initialRotation * Quaternion.Euler(-recoilKickUp, 0f, 0f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * recoilSpeed * 2f;
            transform.localPosition = Vector3.Lerp(initialPosition, recoilTargetPos, t);
            transform.localRotation = Quaternion.Slerp(initialRotation, recoilTargetRot, t);
            yield return null;
        }

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * recoilSpeed;
            transform.localPosition = Vector3.Lerp(recoilTargetPos, initialPosition, t);
            transform.localRotation = Quaternion.Slerp(recoilTargetRot, initialRotation, t);
            yield return null;
        }

        transform.localPosition = initialPosition;
        transform.localRotation = initialRotation;
    }
    public void Drop()
    {
        if (droppedWeapon != null)
        {
            Transform camTransform = (playerLook != null && playerLook.cam != null) ? playerLook.cam : transform;
            Vector3 dropPos = camTransform.position + camTransform.forward * 0.8f;

            GameObject dropped = Instantiate(droppedWeapon, dropPos, Quaternion.identity);
            MatchManager.RegisterDroppedWeapon(dropped);
            if (dropped.TryGetComponent(out PickUp pickUp))
            {
                pickUp.SetSavedAmmo(currentAmmo);
            }
            if (dropped.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce(camTransform.forward * 3f + Vector3.up * 1.5f, ForceMode.Impulse);
            }
        }

        Destroy(gameObject);
    }
}
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller quản lý hiệu ứng chúc mừng chiến thắng (Fireworks & Confetti VFX)
/// </summary>
public class VictoryVFXController : MonoBehaviour
{
    [Header("UI Reference")]
    [Tooltip("Button kích hoạt hiệu ứng (tự động tìm trong scene nếu để trống)")]
    [SerializeField] private Button triggerButton;

    [Header("VFX Particle Systems")]
    [Tooltip("Danh sách các Particle System của hiệu ứng")]
    [SerializeField] private ParticleSystem[] particleSystems;

    private void Awake()
    {
        // Tự động tìm Button trong scene nếu chưa gán
        if (triggerButton == null)
        {
            triggerButton = FindAnyObjectByType<Button>();
        }

        // Tự động tìm tất cả ParticleSystem con nếu mảng rỗng
        if (particleSystems == null || particleSystems.Length == 0)
        {
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        }

        // Đảm bảo không tự động phát khi bắt đầu scene
        StopAllVFX();

        // Tự động liên kết sự kiện OnClick của Button
        if (triggerButton != null)
        {
            triggerButton.onClick.RemoveListener(PlayVictoryVFX);
            triggerButton.onClick.AddListener(PlayVictoryVFX);
        }
    }

    private void Start()
    {
        AlignToScreenCenter();
    }

    private void LateUpdate()
    {
        AlignToScreenCenter();
    }

    /// <summary>
    /// Căn chỉnh vị trí hiệu ứng luôn nằm chính giữa màn hình camera
    /// </summary>
    public void AlignToScreenCenter()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 center = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 5f));
            transform.position = center;
            transform.rotation = cam.transform.rotation;
        }
    }

    /// <summary>
    /// Phát hiệu ứng chúc mừng chiến thắng (pháo hoa + confetti)
    /// </summary>
    [ContextMenu("Play Victory VFX")]
    public void PlayVictoryVFX()
    {
        AlignToScreenCenter();

        if (particleSystems == null || particleSystems.Length == 0)
        {
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        }

        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }

        Debug.Log("🎉 [VictoryVFXController] PlayVictoryVFX triggered!");
    }

    /// <summary>
    /// Dừng toàn bộ hiệu ứng
    /// </summary>
    public void StopAllVFX()
    {
        if (particleSystems == null || particleSystems.Length == 0)
        {
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        }

        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void OnDestroy()
    {
        if (triggerButton != null)
        {
            triggerButton.onClick.RemoveListener(PlayVictoryVFX);
        }
    }
}

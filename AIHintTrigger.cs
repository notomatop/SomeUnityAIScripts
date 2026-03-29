using UnityEngine;

/// <summary>
/// 挂在可交互物体上，玩家进入触发器时向 HUD 请求一句提示。
/// </summary>
[RequireComponent(typeof(Collider))]
public class AIHintTrigger : MonoBehaviour
{
    [Header("关联引用")]
    [SerializeField] private SceneObjectIdentity m_Identity;
    [SerializeField] private AIHintHudController m_HudController;

    [Header("触发设置")]
    [SerializeField] private string m_PlayerTag = "Player";
    [SerializeField] private float m_TriggerCooldown = 1.5f;

    private Collider m_Collider;
    private float m_LastTriggerTime = -999f;

    private void Reset()
    {
        m_Collider = GetComponent<Collider>();

        if (m_Collider != null)
        {
            m_Collider.isTrigger = true;
        }

        m_Identity = GetComponent<SceneObjectIdentity>();
    }

    private void Awake()
    {
        m_Collider = GetComponent<Collider>();

        if (m_Identity == null)
        {
            m_Identity = GetComponent<SceneObjectIdentity>();
        }

        if (m_HudController == null)
        {
            m_HudController = FindObjectOfType<AIHintHudController>(true);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!enabled || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(m_PlayerTag) && !other.CompareTag(m_PlayerTag))
        {
            return;
        }

        if (Time.time - m_LastTriggerTime < m_TriggerCooldown)
        {
            return;
        }

        if (m_Identity == null)
        {
            Debug.LogWarning("AIHintTrigger could not find SceneObjectIdentity.", this);
            return;
        }

        if (m_HudController == null)
        {
            m_HudController = FindObjectOfType<AIHintHudController>(true);
        }

        if (m_HudController == null)
        {
            Debug.LogWarning("AIHintTrigger could not find AIHintHudController in scene.", this);
            return;
        }

        m_LastTriggerTime = Time.time;
        m_HudController.ShowObjectDialogue(m_Identity);
    }
}

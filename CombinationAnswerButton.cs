using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
/// <summary>
/// 挂载在按钮上，判断当前画面中激活的物体组合是否和配置答案一致。
/// </summary>
public class CombinationAnswerButton : MonoBehaviour
{
    [Header("答案配置")]
    [Tooltip("把正确答案对应的物体拖到这里，这些物体需要挂载 SceneObjectIdentity。")]
    [SerializeField] private List<SceneObjectIdentity> m_ExpectedObjects = new List<SceneObjectIdentity>();

    [Header("判定选项")]
    [Tooltip("开启后，当前画面中激活的身份证物体必须和答案完全一致；关闭后，只要包含答案物体即可。")]
    [SerializeField] private bool m_RequireExactMatch = true;

    [Tooltip("是否在按钮点击时自动执行判定。")]
    [SerializeField] private bool m_CheckOnClick = true;

    [Header("判定结果")]
    [SerializeField] private UnityEvent m_OnCheckStarted;
    [SerializeField] private UnityEvent m_OnMatch;
    [SerializeField] private UnityEvent m_OnMismatch;

    private Button m_Button;

    private void Awake()
    {
        m_Button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (m_Button != null && m_CheckOnClick)
        {
            m_Button.onClick.AddListener(CheckCurrentCombination);
        }
    }

    private void OnDisable()
    {
        if (m_Button != null)
        {
            m_Button.onClick.RemoveListener(CheckCurrentCombination);
        }
    }

    /// <summary>
    /// 供按钮 OnClick 或其他逻辑直接调用。
    /// </summary>
    public void CheckCurrentCombination()
    {
        m_OnCheckStarted.Invoke();

        if (IsCurrentCombinationMatched())
        {
            m_OnMatch.Invoke();
            return;
        }

        m_OnMismatch.Invoke();
    }

    /// <summary>
    /// 判断当前激活的身份证物体是否匹配答案。
    /// </summary>
    public bool IsCurrentCombinationMatched()
    {
        HashSet<SceneObjectIdentity> expectedSet = BuildExpectedSet();
        HashSet<SceneObjectIdentity> activeSet = GetActiveIdentitySet();

        if (expectedSet.Count == 0)
        {
            return activeSet.Count == 0 || !m_RequireExactMatch;
        }

        foreach (SceneObjectIdentity expectedObject in expectedSet)
        {
            if (!activeSet.Contains(expectedObject))
            {
                return false;
            }
        }

        return !m_RequireExactMatch || activeSet.Count == expectedSet.Count;
    }

    private HashSet<SceneObjectIdentity> BuildExpectedSet()
    {
        HashSet<SceneObjectIdentity> expectedSet = new HashSet<SceneObjectIdentity>();

        for (int i = 0; i < m_ExpectedObjects.Count; i++)
        {
            SceneObjectIdentity identity = m_ExpectedObjects[i];

            if (identity != null)
            {
                expectedSet.Add(identity);
            }
        }

        return expectedSet;
    }

    private HashSet<SceneObjectIdentity> GetActiveIdentitySet()
    {
        SceneObjectIdentity[] allIdentities = FindObjectsOfType<SceneObjectIdentity>(true);
        HashSet<SceneObjectIdentity> activeSet = new HashSet<SceneObjectIdentity>();

        for (int i = 0; i < allIdentities.Length; i++)
        {
            SceneObjectIdentity identity = allIdentities[i];

            if (identity != null && identity.gameObject.activeInHierarchy)
            {
                activeSet.Add(identity);
            }
        }

        return activeSet;
    }
}

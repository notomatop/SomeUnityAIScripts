using UnityEngine;

/// <summary>
/// 挂载在可识别物体上，记录该物体的名称和含义。
/// </summary>
public class SceneObjectIdentity : MonoBehaviour
{
    [Header("物体身份信息")]
    [SerializeField] private string m_ObjectName;
    [SerializeField] [TextArea(2, 4)] private string m_Meaning;

    public string ObjectName => m_ObjectName;
    public string Meaning => m_Meaning;
}

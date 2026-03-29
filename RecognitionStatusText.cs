using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
/// <summary>
/// 挂载在 TMP 文本上，用于显示识别开始、识别成功和识别失败提示。
/// </summary>
public class RecognitionStatusText : MonoBehaviour
{
    [Header("提示文字")]
    [SerializeField] private string m_IdleMessage = "等待开始识别";
    [SerializeField] private string m_RecognizingMessage = "正在识别，请稍候...";
    [SerializeField] private string m_SuccessMessage = "验证通过";
    [SerializeField] private string m_FailedMessage = "验证失败";

    private TMP_Text m_Text;

    private void Awake()
    {
        m_Text = GetComponent<TMP_Text>();
        ShowIdle();
    }

    public void ShowIdle()
    {
        SetMessage(m_IdleMessage);
    }

    public void ShowRecognizing()
    {
        SetMessage(m_RecognizingMessage);
    }

    public void ShowSuccess()
    {
        SetMessage(m_SuccessMessage);
    }

    public void ShowFailed()
    {
        SetMessage(m_FailedMessage);
    }

    public void ShowCustomMessage(string message)
    {
        SetMessage(message);
    }

    private void SetMessage(string message)
    {
        if (m_Text == null)
        {
            m_Text = GetComponent<TMP_Text>();
        }

        if (m_Text != null)
        {
            m_Text.text = message;
        }
    }
}

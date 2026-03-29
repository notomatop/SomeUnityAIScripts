using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 控制 HUD 上的对话提示。默认支持离线演示模式，也可切换到 OpenAI 生成。
/// </summary>
public class AIHintHudController : MonoBehaviour
{
    public enum GenerationMode
    {
        LocalDemo,
        OpenAI,
        OpenAIThenFallback
    }

    [Header("HUD 引用")]
    [SerializeField] private GameObject m_Root;
    [SerializeField] private TMP_Text m_ObjectNameText;
    [SerializeField] private TMP_Text m_DialogueText;
    [SerializeField] private TMP_Text m_StateText;

    [Header("显示设置")]
    [SerializeField] private bool m_ShowOnAwake = false;
    [SerializeField] private float m_AutoHideDelay = 6f;

    [Header("生成模式")]
    [SerializeField] private GenerationMode m_GenerationMode = GenerationMode.LocalDemo;

    [Header("OpenAI Demo 配置")]
    [SerializeField] private string m_OpenAIApiKey = "";
    [SerializeField] private string m_OpenAIEndpoint = "https://api.openai.com/v1/responses";
    [SerializeField] private string m_OpenAIModel = "gpt-5";
    [SerializeField] private int m_RequestTimeoutSeconds = 20;

    private readonly Dictionary<string, int> m_VisitCounts = new Dictionary<string, int>();
    private Coroutine m_HideCoroutine;
    private Coroutine m_RequestCoroutine;

    private static readonly string[] FirstVisitLeads =
    {
        "先别急着下结论，",
        "你第一次注意到我时，最好先想想，",
        "看见我，不妨先把线索收一收，",
        "如果你愿意听一句提醒，"
    };

    private static readonly string[] RepeatVisitLeads =
    {
        "你又来了，那我换个说法，",
        "既然你再次碰到我，",
        "好，我们再往前推一步，",
        "你已经不是第一次路过我了，"
    };

    private static readonly string[] HintClosings =
    {
        "答案通常藏在关系里，不只藏在名字里。",
        "别只记住外观，去想它为什么会在这里。",
        "和我有关的，不一定是表面最显眼的那一层。",
        "如果你在找答案，先找我和环境之间的联系。"
    };

    private static readonly string[] PlayerOpenings =
    {
        "玩家：你能提醒我什么？",
        "玩家：你身上到底藏了什么线索？",
        "玩家：我是不是忽略了什么？",
        "玩家：你的提示会指向哪里？"
    };

    private void Awake()
    {
        ApplyVisibility(m_ShowOnAwake);
    }

    public void ShowObjectDialogue(SceneObjectIdentity identity)
    {
        if (identity == null)
        {
            Debug.LogWarning("AIHintHudController.ShowObjectDialogue failed because identity is null.", this);
            return;
        }

        if (m_RequestCoroutine != null)
        {
            StopCoroutine(m_RequestCoroutine);
            m_RequestCoroutine = null;
        }

        string objectKey = GetObjectKey(identity);
        int visitCount = IncreaseVisitCount(objectKey);

        SetObjectName(identity.ObjectName);
        SetDialogue("正在组织提示...");
        SetState(GetModeStateText());
        ApplyVisibility(true);

        m_RequestCoroutine = StartCoroutine(GenerateDialogueRoutine(identity, visitCount));
    }

    public void HideImmediately()
    {
        if (m_HideCoroutine != null)
        {
            StopCoroutine(m_HideCoroutine);
            m_HideCoroutine = null;
        }

        ApplyVisibility(false);
    }

    private IEnumerator GenerateDialogueRoutine(SceneObjectIdentity identity, int visitCount)
    {
        string dialogue = string.Empty;
        bool generatedByOpenAI = false;

        bool canUseOpenAI = !string.IsNullOrWhiteSpace(m_OpenAIApiKey);

        if (m_GenerationMode == GenerationMode.OpenAI || m_GenerationMode == GenerationMode.OpenAIThenFallback)
        {
            if (canUseOpenAI)
            {
                yield return RequestOpenAIDialogue(identity, visitCount, result =>
                {
                    dialogue = result;
                    generatedByOpenAI = !string.IsNullOrWhiteSpace(result);
                });
            }
            else if (m_GenerationMode == GenerationMode.OpenAI)
            {
                dialogue = "当前还没有填写 OpenAI Key，暂时无法使用真实 AI 模式。";
            }
        }

        if (string.IsNullOrWhiteSpace(dialogue))
        {
            dialogue = GenerateLocalDialogue(identity, visitCount);
        }

        SetObjectName(identity.ObjectName);
        SetDialogue(dialogue);
        SetState(generatedByOpenAI ? "当前模式：OpenAI 生成" : "当前模式：本地演示生成");

        if (m_AutoHideDelay > 0f)
        {
            if (m_HideCoroutine != null)
            {
                StopCoroutine(m_HideCoroutine);
            }

            m_HideCoroutine = StartCoroutine(AutoHideRoutine());
        }

        m_RequestCoroutine = null;
    }

    private IEnumerator RequestOpenAIDialogue(SceneObjectIdentity identity, int visitCount, Action<string> onCompleted)
    {
        OpenAIResponseRequest requestPayload = new OpenAIResponseRequest
        {
            model = m_OpenAIModel,
            reasoning = new OpenAIReasoningOptions { effort = "low" },
            input = new OpenAIInputMessage[]
            {
                new OpenAIInputMessage
                {
                    role = "developer",
                    content = new OpenAIInputContent[]
                    {
                        new OpenAIInputContent
                        {
                            type = "input_text",
                            text = "你是解谜游戏中的场景物体。请始终使用中文，以物体第一人称回应玩家。输出 1 到 3 句，尽量控制在 40 字内，语气自然、有提示感，但不要直接公布最终答案。即使是同一个物体，也请每次略微换一种表达。"
                        }
                    }
                },
                new OpenAIInputMessage
                {
                    role = "user",
                    content = new OpenAIInputContent[]
                    {
                        new OpenAIInputContent
                        {
                            type = "input_text",
                            text = BuildOpenAIUserPrompt(identity, visitCount)
                        }
                    }
                }
            }
        };

        string json = JsonUtility.ToJson(requestPayload);
        byte[] body = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(m_OpenAIEndpoint, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Mathf.Max(1, m_RequestTimeoutSeconds);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + m_OpenAIApiKey.Trim());

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("OpenAI request failed: " + request.error, this);
                onCompleted?.Invoke(string.Empty);
                yield break;
            }

            string responseText = request.downloadHandler.text;
            string parsedDialogue = TryParseOpenAIText(responseText);

            if (string.IsNullOrWhiteSpace(parsedDialogue))
            {
                Debug.LogWarning("OpenAI response parsed empty text.", this);
            }

            onCompleted?.Invoke(parsedDialogue);
        }
    }

    private string BuildOpenAIUserPrompt(SceneObjectIdentity identity, int visitCount)
    {
        string objectName = string.IsNullOrWhiteSpace(identity.ObjectName) ? identity.gameObject.name : identity.ObjectName.Trim();
        string meaning = string.IsNullOrWhiteSpace(identity.Meaning) ? "暂无补充说明" : identity.Meaning.Trim();

        return "请根据下面的物体身份信息，为玩家生成一句短提示对话。\n"
             + "物体名称：" + objectName + "\n"
             + "物体含义：" + meaning + "\n"
             + "这是玩家第 " + visitCount + " 次靠近这个物体。\n"
             + "请输出适合显示在 HUD 上的内容。";
    }

    private string TryParseOpenAIText(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            return string.Empty;
        }

        OpenAIResponseData parsed = JsonUtility.FromJson<OpenAIResponseData>(responseText);

        if (parsed == null || parsed.output == null)
        {
            return string.Empty;
        }

        for (int i = 0; i < parsed.output.Length; i++)
        {
            OpenAIOutputItem item = parsed.output[i];

            if (item == null || item.content == null)
            {
                continue;
            }

            for (int j = 0; j < item.content.Length; j++)
            {
                OpenAIOutputContent content = item.content[j];

                if (content != null && !string.IsNullOrWhiteSpace(content.text))
                {
                    return content.text.Trim();
                }
            }
        }

        return string.Empty;
    }

    private string GenerateLocalDialogue(SceneObjectIdentity identity, int visitCount)
    {
        string objectName = string.IsNullOrWhiteSpace(identity.ObjectName) ? identity.gameObject.name : identity.ObjectName.Trim();
        string meaning = string.IsNullOrWhiteSpace(identity.Meaning) ? "这里有一个尚未写明的线索。" : identity.Meaning.Trim();
        string playerOpening = GetRandom(PlayerOpenings);
        string lead = visitCount <= 1 ? GetRandom(FirstVisitLeads) : GetRandom(RepeatVisitLeads);
        string closing = GetRandom(HintClosings);
        string hintBody = BuildMeaningHint(meaning, visitCount);

        return playerOpening + "\n"
             + objectName + "：" + lead + hintBody + closing;
    }

    private string BuildMeaningHint(string meaning, int visitCount)
    {
        if (visitCount <= 1)
        {
            return "我和“" + meaning + "”有关，";
        }

        string[] repeatPatterns =
        {
            "上次你看到的是表层，这次请把“" + meaning + "”当作方向，",
            "如果你已经记住我了，就继续顺着“" + meaning + "”去想，",
            "你可以别再盯着外形了，试着从“" + meaning + "”切进去，"
        };

        return GetRandom(repeatPatterns);
    }

    private IEnumerator AutoHideRoutine()
    {
        yield return new WaitForSeconds(m_AutoHideDelay);
        ApplyVisibility(false);
        m_HideCoroutine = null;
    }

    private int IncreaseVisitCount(string objectKey)
    {
        int count;

        if (!m_VisitCounts.TryGetValue(objectKey, out count))
        {
            count = 0;
        }

        count++;
        m_VisitCounts[objectKey] = count;
        return count;
    }

    private string GetObjectKey(SceneObjectIdentity identity)
    {
        string objectName = string.IsNullOrWhiteSpace(identity.ObjectName) ? identity.gameObject.name : identity.ObjectName;
        return identity.gameObject.scene.name + "/" + objectName + "/" + identity.gameObject.GetInstanceID();
    }

    private string GetModeStateText()
    {
        switch (m_GenerationMode)
        {
            case GenerationMode.OpenAI:
                return "当前模式：OpenAI 生成";
            case GenerationMode.OpenAIThenFallback:
                return "当前模式：优先 OpenAI，失败后本地兜底";
            default:
                return "当前模式：本地演示生成";
        }
    }

    private void ApplyVisibility(bool visible)
    {
        if (m_Root != null)
        {
            m_Root.SetActive(visible);
        }
    }

    private void SetObjectName(string value)
    {
        if (m_ObjectNameText != null)
        {
            m_ObjectNameText.text = string.IsNullOrWhiteSpace(value) ? "未知物体" : value;
        }
    }

    private void SetDialogue(string value)
    {
        if (m_DialogueText != null)
        {
            m_DialogueText.text = value ?? string.Empty;
        }
    }

    private void SetState(string value)
    {
        if (m_StateText != null)
        {
            m_StateText.text = value ?? string.Empty;
        }
    }

    private static string GetRandom(string[] values)
    {
        if (values == null || values.Length == 0)
        {
            return string.Empty;
        }

        return values[UnityEngine.Random.Range(0, values.Length)];
    }

    [Serializable]
    private class OpenAIResponseRequest
    {
        public string model;
        public OpenAIReasoningOptions reasoning;
        public OpenAIInputMessage[] input;
    }

    [Serializable]
    private class OpenAIReasoningOptions
    {
        public string effort;
    }

    [Serializable]
    private class OpenAIInputMessage
    {
        public string role;
        public OpenAIInputContent[] content;
    }

    [Serializable]
    private class OpenAIInputContent
    {
        public string type;
        public string text;
    }

    [Serializable]
    private class OpenAIResponseData
    {
        public OpenAIOutputItem[] output;
    }

    [Serializable]
    private class OpenAIOutputItem
    {
        public OpenAIOutputContent[] content;
    }

    [Serializable]
    private class OpenAIOutputContent
    {
        public string text;
    }
}

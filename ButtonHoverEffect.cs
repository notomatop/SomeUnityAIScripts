using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections; // 必须引入，用于协程

// 继承接口，并要求 Button 具有 RectTransform
[RequireComponent(typeof(RectTransform))] 
public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI 引用")]
    [Tooltip("拖入所有需要同时显示/隐藏的伴随物件")]
    public GameObject[] companionObjects;

    [Header("动画参数")]
    [Tooltip("放大后的 Scale 值 (例如 1.1)")]
    public float targetScale = 1.1f;

    [Tooltip("动画播放时长")]
    public float scaleDuration = 0.15f; 

    private RectTransform buttonRect;
    private Vector3 originalScale = Vector3.one;
    private Coroutine scaleCoroutine; // 用于管理当前正在运行的协程

    private void Start()
    {
        // 自动获取 RectTransform
        buttonRect = GetComponent<RectTransform>();

        // 记录原始缩放值
        originalScale = buttonRect.localScale;

        // 确保伴随物件初始隐藏
        SetCompanionsActive(false);
    }

    /// <summary>
    /// 统一设置所有伴随物件的激活状态。
    /// </summary>
    private void SetCompanionsActive(bool isActive)
    {
        if (companionObjects != null)
        {
            foreach (GameObject obj in companionObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(isActive);
                }
            }
        }
    }

    // 鼠标进入时调用
    public void OnPointerEnter(PointerEventData eventData)
    {
        // 1. 如果有正在进行的动画，停止它
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
        }

        // 2. 启动放大协程
        scaleCoroutine = StartCoroutine(ScaleToTarget(new Vector3(targetScale, targetScale, 1f)));

        // 3. 显示所有伴随物件
        SetCompanionsActive(true);
    }

    // 鼠标离开时调用
    public void OnPointerExit(PointerEventData eventData)
    {
        // 1. 如果有正在进行的动画，停止它
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
        }

        // 2. 启动缩小协程
        scaleCoroutine = StartCoroutine(ScaleToTarget(originalScale));

        // 3. 隐藏所有伴随物件
        SetCompanionsActive(false);
    }

    /// <summary>
    /// 使用协程实现平滑缩放。
    /// </summary>
    private IEnumerator ScaleToTarget(Vector3 target)
    {
        float time = 0;
        Vector3 startScale = buttonRect.localScale;

        while (time < scaleDuration)
        {
            // 计算插值
            buttonRect.localScale = Vector3.Lerp(startScale, target, time / scaleDuration);
            time += Time.deltaTime;
            yield return null; // 等待下一帧
        }

        // 确保最终值精确等于目标值
        buttonRect.localScale = target;
        scaleCoroutine = null; // 动画结束，清除引用
    }
}
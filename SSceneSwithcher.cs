using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 负责处理基于场景名称的加载和切换。
/// 挂载在场景中的 SceneManagerObject 上。
/// </summary>
public class SSceneSwitcher : MonoBehaviour
{
    // 这个函数是为 Unity Button.OnClick() 事件设计的
    // 允许在 Inspector 中配置按钮时，传递目标场景的名称作为参数
    public void LoadSceneByName(string sceneName)
    {
        // 1. 检查场景名称是否为空
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("场景名称参数为空！请检查按钮的 OnClick() 设置。");
            return;
        }

        // 2. 检查场景是否存在于 Build Settings 中
        // Application.CanStreamedLevelBeLoaded 是一个安全的检查方式
        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            // 3. 执行场景加载
            Debug.Log($"[SSceneSwitcher] 正在加载场景: {sceneName}");
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            // 4. 报错提示
            Debug.LogError($"[SSceneSwitcher] 场景 '{sceneName}' 不存在或未添加到 Build Settings 中。");
            // 提示用户检查 Build Settings
            Debug.Log("请确保目标场景的名称拼写正确，并且已在 'File -> Build Settings...' 中勾选并添加到 Scenes In Build 列表中。");
        }
    }
}
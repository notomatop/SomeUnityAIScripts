using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ConditionalButtonTrigger : MonoBehaviour
{
    public enum ConditionValueType
    {
        Bool,
        Int,
        Float,
        String
    }

    public enum ComparisonType
    {
        Equal,
        NotEqual,
        Greater,
        GreaterOrEqual,
        Less,
        LessOrEqual,
        Contains,
        StartsWith,
        EndsWith
    }

    [Serializable]
    public class ConditionEntry
    {
        public string key;
        public ConditionValueType valueType = ConditionValueType.Bool;
        public ComparisonType comparison = ComparisonType.Equal;
        public bool expectedBool;
        public int expectedInt;
        public float expectedFloat;
        public string expectedString;
    }

    [SerializeField] private bool m_RequireAllConditions = true;
    [SerializeField] private bool m_UpdateInteractable = true;
    [SerializeField] private bool m_AllowMouseClick = false;
    [SerializeField] private KeyCode m_TriggerKey = KeyCode.Alpha1;
    [SerializeField] private List<ConditionEntry> m_Conditions = new List<ConditionEntry>();
    [SerializeField] private UnityEvent m_OnConditionsMet;
    [SerializeField] private UnityEvent m_OnConditionsFailed;

    private readonly Dictionary<string, object> m_RuntimeInputs = new Dictionary<string, object>();
    private Button m_Button;

    private void Awake()
    {
        m_Button = GetComponent<Button>();

        RefreshInteractable();
    }

    private void Update()
    {
        if (m_TriggerKey != KeyCode.None && Input.GetKeyDown(m_TriggerKey))
        {
            HandleButtonTriggered();
        }
    }

    private void OnEnable()
    {
        if (m_Button != null && m_AllowMouseClick)
        {
            m_Button.onClick.AddListener(HandleButtonTriggered);
        }
    }

    private void OnDisable()
    {
        if (m_Button != null)
        {
            m_Button.onClick.RemoveListener(HandleButtonTriggered);
        }
    }

    public void SetBool(string key, bool value)
    {
        SetValue(key, value);
    }

    public void SetInt(string key, int value)
    {
        SetValue(key, value);
    }

    public void SetFloat(string key, float value)
    {
        SetValue(key, value);
    }

    public void SetString(string key, string value)
    {
        SetValue(key, value ?? string.Empty);
    }

    public void RemoveInput(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        m_RuntimeInputs.Remove(key);
        RefreshInteractable();
    }

    public void ClearInputs()
    {
        m_RuntimeInputs.Clear();
        RefreshInteractable();
    }

    public bool AreConditionsMet()
    {
        if (m_Conditions.Count == 0)
        {
            return true;
        }

        bool anyMatched = false;

        for (int i = 0; i < m_Conditions.Count; i++)
        {
            bool result = EvaluateCondition(m_Conditions[i]);

            if (m_RequireAllConditions && !result)
            {
                return false;
            }

            if (!m_RequireAllConditions && result)
            {
                anyMatched = true;
            }
        }

        return m_RequireAllConditions || anyMatched;
    }

    public void EvaluateAndInvoke()
    {
        if (AreConditionsMet())
        {
            m_OnConditionsMet.Invoke();
            return;
        }

        m_OnConditionsFailed.Invoke();
    }

    public void RefreshInteractable()
    {
        if (m_Button == null || !m_UpdateInteractable)
        {
            return;
        }

        m_Button.interactable = AreConditionsMet();
    }

    private void HandleButtonTriggered()
    {
        if (m_Button != null && !m_Button.interactable)
        {
            return;
        }

        EvaluateAndInvoke();
    }

    private void SetValue(string key, object value)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning("ConditionalButtonTrigger received an empty key.", this);
            return;
        }

        m_RuntimeInputs[key] = value;
        RefreshInteractable();
    }

    private bool EvaluateCondition(ConditionEntry condition)
    {
        object actualValue;

        if (condition == null || string.IsNullOrEmpty(condition.key))
        {
            return false;
        }

        if (!m_RuntimeInputs.TryGetValue(condition.key, out actualValue) || actualValue == null)
        {
            return false;
        }

        switch (condition.valueType)
        {
            case ConditionValueType.Bool:
                return CompareBool(actualValue, condition.expectedBool, condition.comparison);
            case ConditionValueType.Int:
                return CompareNumber(Convert.ToSingle(actualValue), condition.expectedInt, condition.comparison);
            case ConditionValueType.Float:
                return CompareNumber(Convert.ToSingle(actualValue), condition.expectedFloat, condition.comparison);
            case ConditionValueType.String:
                return CompareString(actualValue.ToString(), condition.expectedString ?? string.Empty, condition.comparison);
            default:
                return false;
        }
    }

    private bool CompareBool(object actualValue, bool expectedValue, ComparisonType comparison)
    {
        bool actualBool;

        try
        {
            actualBool = Convert.ToBoolean(actualValue);
        }
        catch
        {
            return false;
        }

        if (comparison == ComparisonType.NotEqual)
        {
            return actualBool != expectedValue;
        }

        return actualBool == expectedValue;
    }

    private bool CompareNumber(float actualValue, float expectedValue, ComparisonType comparison)
    {
        switch (comparison)
        {
            case ComparisonType.Equal:
                return Mathf.Approximately(actualValue, expectedValue);
            case ComparisonType.NotEqual:
                return !Mathf.Approximately(actualValue, expectedValue);
            case ComparisonType.Greater:
                return actualValue > expectedValue;
            case ComparisonType.GreaterOrEqual:
                return actualValue >= expectedValue;
            case ComparisonType.Less:
                return actualValue < expectedValue;
            case ComparisonType.LessOrEqual:
                return actualValue <= expectedValue;
            default:
                return false;
        }
    }

    private bool CompareString(string actualValue, string expectedValue, ComparisonType comparison)
    {
        switch (comparison)
        {
            case ComparisonType.Equal:
                return string.Equals(actualValue, expectedValue, StringComparison.Ordinal);
            case ComparisonType.NotEqual:
                return !string.Equals(actualValue, expectedValue, StringComparison.Ordinal);
            case ComparisonType.Contains:
                return actualValue.Contains(expectedValue);
            case ComparisonType.StartsWith:
                return actualValue.StartsWith(expectedValue, StringComparison.Ordinal);
            case ComparisonType.EndsWith:
                return actualValue.EndsWith(expectedValue, StringComparison.Ordinal);
            case ComparisonType.Greater:
            case ComparisonType.GreaterOrEqual:
            case ComparisonType.Less:
            case ComparisonType.LessOrEqual:
            default:
                return false;
        }
    }
}

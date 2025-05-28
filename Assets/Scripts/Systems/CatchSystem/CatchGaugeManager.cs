using UnityEngine;
using System;

[Serializable]
public class CatchGaugeData
{
    public float Percentage { get; set; } = 0f;
    public int Stacks { get; set; } = 0;
}

public class CatchGaugeManager : MonoBehaviourSingleton<CatchGaugeManager>
{
    [SerializeField] private float fillRatePerSecond = 5f;
    [SerializeField] private int maxStacks = 3;
    public int MaxStacks => maxStacks;
    public static CatchGaugeData GaugeData = new CatchGaugeData();
    public bool IsFullyStacked => GaugeData.Stacks >= maxStacks;

    private float accumulatedTime;
    private bool isFilling = true;

    public Action<float> OnGaugePercentageChanged;
    public Action<int> OnStacksChanged;

    public override void Init()
    {
        base.Init();
        LoadData();
    }

    private void LoadData()
    {
        if (GameSaveManager.Instance != null && GameSaveManager.Instance.CurrentSave != null && 
            GameSaveManager.Instance.CurrentSave.CatchGauge != null)
        {
            var catchData = GameSaveManager.Instance.CurrentSave.CatchGauge;
            GaugeData.Percentage = catchData.Percentage;
            GaugeData.Stacks = catchData.Stacks;
        
            OnGaugePercentageChanged?.Invoke(GaugeData.Percentage);
            OnStacksChanged?.Invoke(GaugeData.Stacks);
        
            isFilling = !IsFullyStacked;
        }
    }

    private void Update()
    {
        if (!isFilling || IsFullyStacked)
            return;

        accumulatedTime += Time.deltaTime;

        if (accumulatedTime >= 1f)
        {
            float percentToAdd = fillRatePerSecond * accumulatedTime;
            accumulatedTime = 0f;

            AddGaugePercentage(percentToAdd);
        }
    }

    public void AddGaugePercentage(float percentage)
    {
        if (IsFullyStacked)
            return;

        GaugeData.Percentage += percentage;

        if (GaugeData.Percentage >= 100f)
        {
            int stacksToAdd = Mathf.FloorToInt(GaugeData.Percentage / 100f);
            GaugeData.Percentage %= 100f;

            AddStacks(stacksToAdd);
        }

        OnGaugePercentageChanged?.Invoke(GaugeData.Percentage);
    }

    public void AddStacks(int stacks)
    {
        int previousStacks = GaugeData.Stacks;
        GaugeData.Stacks = Mathf.Min(GaugeData.Stacks + stacks, maxStacks);

        if (GaugeData.Stacks != previousStacks)
        {
            OnStacksChanged?.Invoke(GaugeData.Stacks);

            if (IsFullyStacked)
            {
                GaugeData.Percentage = 0f;
                OnGaugePercentageChanged?.Invoke(GaugeData.Percentage);
            }
        }
    }

    public bool UseStack()
    {
        if (GaugeData.Stacks <= 0)
		{
			ShowCatchPointWarning();
			return false;
		}

        GaugeData.Stacks--;
        OnStacksChanged?.Invoke(GaugeData.Stacks);

        if (!isFilling)
        {
            isFilling = true;
            accumulatedTime = 0f;
        }

        return true;
    }

    public void SetGaugeData(CatchGaugeData data)
    {
        GaugeData.Percentage = data.Percentage;
        GaugeData.Stacks = data.Stacks;

        OnGaugePercentageChanged?.Invoke(GaugeData.Percentage);
        OnStacksChanged?.Invoke(GaugeData.Stacks);

        isFilling = !IsFullyStacked;
    }

	private void ShowCatchPointWarning()
	{
		Debug.Log("ĳġ ����Ʈ�� �����մϴ�. [���� ����Ʈ ȣ��]");
	}

}
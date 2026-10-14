using System.Collections.Generic;

public enum EFightDamageStatisticsMode
{
    Total,
    AveragePerUnit,
}

public class FightRoundDamageTypeStatistics
{
    public int unitType;
    public string displayName;
    public float totalDamage;

    private readonly HashSet<int> sourceInstanceIds = new HashSet<int>();

    public int UnitCount => this.sourceInstanceIds.Count;

    public float AverageDamage
    {
        get
        {
            int unitCount = this.UnitCount;
            return unitCount > 0 ? this.totalDamage / unitCount : 0f;
        }
    }

    public void AddDamage(int sourceInstanceId, float damage)
    {
        if (sourceInstanceId != 0)
        {
            this.sourceInstanceIds.Add(sourceInstanceId);
        }

        this.totalDamage += damage;
    }
}

public class FightRoundDamageStatistics
{
    private readonly Dictionary<int, FightRoundDamageTypeStatistics> statsByUnitType =
        new Dictionary<int, FightRoundDamageTypeStatistics>();

    public IEnumerable<FightRoundDamageTypeStatistics> Stats => this.statsByUnitType.Values;

    public void Reset()
    {
        this.statsByUnitType.Clear();
    }

    public void AddDamage(int unitType, string displayName, int sourceInstanceId, float damage)
    {
        if (unitType <= 0 || damage <= 0f)
        {
            return;
        }

        if (!this.statsByUnitType.TryGetValue(unitType, out FightRoundDamageTypeStatistics stat) || stat == null)
        {
            stat = new FightRoundDamageTypeStatistics
            {
                unitType = unitType,
                displayName = string.IsNullOrEmpty(displayName) ? ("兵种" + unitType) : displayName,
            };
            this.statsByUnitType[unitType] = stat;
        }
        else if (!string.IsNullOrEmpty(displayName))
        {
            stat.displayName = displayName;
        }

        stat.AddDamage(sourceInstanceId, damage);
    }

    public List<FightRoundDamageTypeStatistics> GetSortedList(EFightDamageStatisticsMode mode)
    {
        List<FightRoundDamageTypeStatistics> result = new List<FightRoundDamageTypeStatistics>(this.statsByUnitType.Values);
        result.Sort((a, b) =>
        {
            float left = mode == EFightDamageStatisticsMode.AveragePerUnit ? a.AverageDamage : a.totalDamage;
            float right = mode == EFightDamageStatisticsMode.AveragePerUnit ? b.AverageDamage : b.totalDamage;
            int cmp = right.CompareTo(left);
            if (cmp != 0)
            {
                return cmp;
            }

            return a.unitType.CompareTo(b.unitType);
        });
        return result;
    }
}

using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2024-10-11 22:44
/// </summary>
public class LevelData : BaseData
{
    public LevelRef levelRef;
    public LevelRef currLevelRef;
    public int isFirstLevelId;//首通id
    public bool isFirstLevel;//通关
    // public int currLevelMaxStep;
    //
    public Dictionary<int, ELevelTreasureState[]> treasureStates;
    
    public override void Init()
    {
        base.Init();
        this.treasureStates = new Dictionary<int, ELevelTreasureState[]>();
    }
    public override void OnReset()
    {
        base.OnReset();
        this.isFirstLevel = false;
        // this.currLevelRef = levelRef;
        // this.currLevelStep = 0;
    }

}
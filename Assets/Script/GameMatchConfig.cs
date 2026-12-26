using UnityEngine;

public static class GameMatchConfig
{
    public enum Difficulty { Easy, Medium, Hard }

    public static Difficulty SelectedDifficulty = Difficulty.Medium;
    public static int SelectedBossCount = 3;
    public static int SelectedMaxRounds = 5;
    public static bool IsTrainingMode = false;

    public static float GetBossMaxHealth()
    {
        switch (SelectedDifficulty)
        {
            case Difficulty.Easy: return 100f;
            case Difficulty.Hard: return 200f;
            default: return 150f;
        }
    }
}

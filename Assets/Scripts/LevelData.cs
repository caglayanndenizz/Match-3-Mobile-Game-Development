using UnityEngine;

[CreateAssetMenu(fileName = "LevelData", menuName = "Scriptable Objects/LevelData")]
public class LevelData : ScriptableObject
{
    public int maxMoveCount;
    public int oneStarPoint;
    public int twoStarPoint;
    public int threeStarPoint;
    public int boardWidth = 8;
    public int boardHeight = 8;

}

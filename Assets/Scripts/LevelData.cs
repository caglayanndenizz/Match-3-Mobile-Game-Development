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
    public int colorCount = 5;


    void OnValidate()
    {
        if(oneStarPoint >= twoStarPoint)
        {
            Debug.LogWarning("One star value is bigger than two stars.");
        }
        if(twoStarPoint >= threeStarPoint)
        {
            Debug.LogWarning("Two star value is bigger than three stars.");
        }
        
    }

}

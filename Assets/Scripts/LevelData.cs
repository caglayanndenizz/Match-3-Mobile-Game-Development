using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ObstaclePosition
{
    public GameObject obstaclePrefab; // Obstacle1 (1 canli) veya Obstacle2 (2 canli) prefab'i.
    public int x;
    public int y;
}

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
    public List<ObstaclePosition> obstaclePositions;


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

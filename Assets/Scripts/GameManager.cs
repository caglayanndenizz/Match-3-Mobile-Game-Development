using UnityEngine;
using TMPro;
public class GameManager : MonoBehaviour
{
    public int remainingMoveCount;
    public int currentPoint;
    public bool isLevelOver = false;
    public int starsEarned = 0;
    public TextMeshProUGUI pointsText;
    
    public LevelData levelData;


    void Start()
    {
        remainingMoveCount = levelData.maxMoveCount;
    }


    void AddAmount(int points)
   {

        currentPoint += points;       
        //UpdatePoints();
   }

    public void MakeMove()
    {

        if(!isLevelOver)
        {
            remainingMoveCount = remainingMoveCount - 1;
            
        }
    }

    public void CheckLevelEnd()
    {
        int stars = 0;

        if(currentPoint >= levelData.oneStarPoint)
        {
            stars = 1;
        }
        if(currentPoint >= levelData.twoStarPoint)
        {
            stars = 2;
        }
        if(currentPoint >= levelData.threeStarPoint)
        {
            stars = 3;
        }

        while(starsEarned < stars)
        {
            starsEarned++;
            Debug.Log(starsEarned + " star(s) achieved");
        }
        
        if(currentPoint >= levelData.threeStarPoint)
        {
            Debug.Log("level completed with 3 stars.");
            isLevelOver = true;
            //3 star animation.
        }
        else if(remainingMoveCount <= 0 && currentPoint >= levelData.twoStarPoint)
        {
            Debug.Log("level completed with 2 stars.");
            isLevelOver = true;
        }
        else if(remainingMoveCount <= 0 && currentPoint >= levelData.oneStarPoint)
        {
            Debug.Log("level completed with 1 star.");
            isLevelOver = true;
        }
        
        else if(remainingMoveCount <= 0  && currentPoint < levelData.oneStarPoint)
        {
            Debug.Log("level failed.");
            isLevelOver = true;
        }
    }


    public void ApplyPoints(int groupSize)
    {
        int points = groupSize;
        if(groupSize >= 4)
        {
            points++;
        }
        AddAmount(points * 10);
    }

    public void UpdatePoints()
    {
        pointsText.text = currentPoint.ToString();
    }
    //points system needs an upgrade.

}

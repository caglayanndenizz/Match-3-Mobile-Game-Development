using System.Collections.Generic;
using UnityEngine;
using System.Collections;
public class Board : MonoBehaviour
{
    public int width = 8;
    public int height = 8;
    TileColors[,] grid; //taslarin rengini tutar.
    Tile[,] tiles; //tas objelerini tutar.
    Tile selectedTile; //secilen tasin kendisini tutar.
    Vector2 startPos; //mouse un basildigi andaki dunya konumu.
    //Tryswap metodunda delta ile kaydirma yonu hesaplanir.
    HashSet<Tile> matchedTiles; // eslesen taslari bulabilmek icin.
    // hashset olmasinin sebebi ustune bir kez daha yazilmak istenmemesiydi. Yani bir kere kontrol edilecek.
    // Liste olsaydi ustune binebilir ve match i iki katina cikarilabilirdi. 

    static readonly Vector2Int NoSwap = new Vector2Int(-1 , -1);
    Vector2Int swapPosA = NoSwap;
    Vector2Int swapPosB = NoSwap;

    public Sprite[] sprites;
    List<Vector2Int> propellerPositions;
    List<Vector2Int> horizontalRocketPositions;
    List<Vector2Int> verticalRocketPositions;
    List<Vector2Int> bombPositions;
    public GameManager gameManager;
    public GameObject tilePrefab;
    public GameObject propellerPrefab;
    public GameObject horizontalRocketPrefab;
    public GameObject verticalRocketPrefab;
    public GameObject bombPrefab;
    public float dropDuration = 0.3f;
    public float swapDuration = 0.2f;
    public float rowDelay = 0.05f;

    public bool isAnimating = false;
    
    

    IEnumerator Start()
    {
        isAnimating = true;
        width = gameManager.levelData.boardWidth;
        height = gameManager.levelData.boardHeight;

        grid = new TileColors[width, height];
        tiles = new Tile[width, height];
        SpawnObstaclesFromLevelData(); // levelData'daki obstacle listesine gore gride isliyor.

        CreateBoard(); // renkleri olusturuyor.
        yield return StartCoroutine(CreateTiles()); // renklere gore tas olusturuyor.
        yield return new WaitForSeconds(dropDuration);
        isAnimating = false;
        //CreateTiles() metodu, CreateBoard() methodunun icerisinde yazan gride gore kuruyor gridi.
        //yani eger createtiles ilk basa konsaydi grid = null olacagi icin null reference exception hatasi gelecekti.
    }

    void SpawnObstaclesFromLevelData()
    {
        foreach (ObstaclePosition obstacleData in gameManager.levelData.obstaclePositions)
        {
            int x = obstacleData.x;
            int y = obstacleData.y;

            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                Debug.LogWarning("Obstacle board disinda bir pozisyonda (" + x + "," + y + "), yok sayildi.");
                continue;
            }

            if (obstacleData.obstaclePrefab == null)
            {
                Debug.LogWarning("ObstaclePositions listesinde (" + x + "," + y + ") icin prefab atanmamis, yok sayildi.");
                continue;
            }

            GameObject obstacleObject = Instantiate(obstacleData.obstaclePrefab, new Vector2(x, y), Quaternion.identity);
            Tile obstacleTile = obstacleObject.GetComponent<Tile>();
            obstacleTile.x = x;
            obstacleTile.y = y;

            tiles[x, y] = obstacleTile;
            grid[x, y] = TileColors.None; // obstacle hucresi normal taslarla eslesmeye girmez.
        }
    }
    void Update()
    {
        if(gameManager.isLevelOver == false && !isAnimating)
        {
            if (Input.GetMouseButtonDown(0))
            {
                startPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                //mouse un koordinatlarini oyun dunyasinin icindeki koordinatlarla esitliyoruz.
                int x = Mathf.RoundToInt(startPos.x);
                int y = Mathf.RoundToInt(startPos.y);

                if (x < 0 || x >= width || y < 0 || y >= height)
                {
                    return;
                }
                selectedTile = tiles[x, y];

                if (selectedTile == null)
                {
                    return;
                }

                if (selectedTile.GetComponent<Obstacle>() != null)
                {
                    selectedTile = null; // obstacle hicbir sekilde secilip tiklanamaz/surukelenemez.
                    return;
                }
            }

            if (Input.GetMouseButtonUp(0) && selectedTile != null)
            {
                Vector2 endPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                Vector2 delta = endPos - startPos;
                if (delta.magnitude > 0.5f)
                {
                    StartCoroutine(TrySwap(delta));
                }
                else
                {
                    Propeller propeller = selectedTile.GetComponent<Propeller>();
                    HorizontalRocket horizontalRocket = selectedTile.GetComponent<HorizontalRocket>();
                    VerticalRocket verticalRocket = selectedTile.GetComponent<VerticalRocket>();
                    Bomb bomb = selectedTile.GetComponent<Bomb>();
                    
                    if(propeller != null)
                    {
                        StartCoroutine(ActivateBooster(propeller.GetTargets(this)));
                        gameManager.MakeMove();
                        //Activate Propeller ability
                    }
                    else if(verticalRocket != null)
                    {
                        StartCoroutine(ActivateBooster(verticalRocket.GetTargets(this)));
                        gameManager.MakeMove();
                        
                    }
                    else if(horizontalRocket != null)
                    {
                        StartCoroutine(ActivateBooster(horizontalRocket.GetTargets(this)));
                        gameManager.MakeMove();
                    }
                    else if(bomb != null)
                    {
                        StartCoroutine(ActivateBooster(bomb.GetTargets(this)));
                        gameManager.MakeMove();
                    }
                    
                }
                selectedTile = null;
            }

            
        }
        
    }
    void CreateBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] != null)
                {
                    continue; // bu hucrede zaten bir obstacle var, renk atanmaz.
                }

                TileColors color;
                //hucreler icerisinde renkleri kontrol etmemiz gerektigi icin en ic
                //dongude tanimladik ve bu sekilde yazdirdik.
                //Eger do nun disinda tanimlanmasaydi while kosulu bunu goremeyecekti.
                do
                {
                    color = (TileColors)Random.Range(0, gameManager.levelData.colorCount);
                    //=> Int i enum a cevirdik type casting ile.
                    //int sayi = (int)TileColor.Green; ==> 2
                    //8x8 board da grid in belirledigimiz renk degisenlleriyle random doldurulmasi.
                    // 5 dahil olmayacagi icin none i goremeyecek. 
                }
                while (MakesMatch(x, y, color));
                //board ilk yazildiginda herhangi bir eslesme olmayacak sekilde tasarlandi.

                grid[x, y] = color;
            }
        }
        
    }
    bool MakesMatch(int x, int y, TileColors color)
    {
        if (x >= 2) 
        {
            TileColors left1 = grid[x - 1, y];
            TileColors left2 = grid[x - 2, y];

            if (left1 == color && left2 == color)
            {
                return true;
            }
        }

        //eger solundaki iki eleman da boardun icerisinde ve ayni renkteyse match = true;

        if (y >= 2)
        // asagisindaki iki tas da ayni renkteyse true donecek.
        {
            TileColors down1 = grid[x, y - 1];
            TileColors down2 = grid[x, y - 2];

            if (down1 == color && down2 == color)
            {
                return true;
            }
        }


        if(x >= 1 && y >= 1) // sol , alt ve sol alt capraz ayni renkteyse 2x2 eslesme yakalanir.
        {
            TileColors left = grid[x - 1 , y];
            TileColors down = grid[x , y - 1];
            TileColors diagonal = grid[x - 1 , y - 1];

            if(down == color && left == color && diagonal == color)
            {
                return true;
            }
        }
        //eger asagisindaki/yukarisindaki eleman board un icerisinde ve ayni renkteyse match = true;
        
        return false;
        //eger ucu de yoksa false i cak.
    }
    IEnumerator CreateTiles()
    {
        //8x8 bos bir grid aciliyor. Tas yaratmiyor sadece veri olarak tutuluyor.

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (tiles[x, y] != null)
                {
                    continue; // obstacle hucresi, yerinde zaten duruyor.
                }

                SpawnTile(x,y);
                tiles[x,y].transform.position = new Vector2(x, y + height);
                tiles[x,y].MoveTo(new Vector2(x,y),dropDuration, 0);
            }
            yield return new WaitForSeconds(rowDelay * 3);

        }
        //hicbir tas komsusuna bakmadigi icin buradaki sira onemsiz.
    }
    
    void SpawnTile(int x , int y)
    {
        Vector2 pos = new Vector2(x,y);
        GameObject tileObject = Instantiate(tilePrefab , pos , Quaternion.identity);
        Tile tile = tileObject.GetComponent<Tile>();
        tile.x = x;
        tile.y = y;
        tiles[x,y] = tile;
        tileObject.GetComponent<SpriteRenderer>().sprite = GetSprite(grid[x,y]);
    }
    public Sprite GetSprite(TileColors tileColor)
    {
        if (tileColor == TileColors.Red) return sprites[0];
        if (tileColor == TileColors.Blue) return sprites[1];
        if (tileColor == TileColors.Green) return sprites[2];
        if (tileColor == TileColors.Yellow) return sprites[3];
        if (tileColor == TileColors.Purple) return sprites[4];

        return null;
    }
    IEnumerator TrySwap(Vector2 delta)
    {
        int targetX = selectedTile.x;
        int targetY = selectedTile.y;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            if (delta.x > 0)
            {
                targetX++;
            }
            else
            {
                targetX--;
            }
        }
        else
        {
            if (delta.y > 0)
            {
                targetY++;
            }
            else
            {
                targetY--;
            }
        }

        if (targetX < 0 || targetX >= width || targetY < 0 || targetY >= height)
        {
            yield break;
        }

        if (tiles[targetX, targetY] != null && tiles[targetX, targetY].GetComponent<Obstacle>() != null)
        {
            yield break; // obstacle'in yerine normal tas kaydirilamaz.
        }


        int startX = selectedTile.x;
        int startY = selectedTile.y;
        swapPosA = new Vector2Int(startX , startY);
        swapPosB = new Vector2Int(targetX , targetY);

        isAnimating = true;

        yield return StartCoroutine(SwapTiles(startX, startY, targetX, targetY));

        matchedTiles = FindMatches();

        if(matchedTiles.Count == 0)
        {
            yield return StartCoroutine(SwapTiles(startX, startY, targetX, targetY));
            swapPosA = NoSwap;
            swapPosB = NoSwap;
            isAnimating = false;
            yield break;
        }
        
        gameManager.MakeMove();
        yield return StartCoroutine(ResolveMatches());
        gameManager.CheckLevelEnd();
        isAnimating = false;
    }

    IEnumerator SwapTiles(int x1, int y1, int x2, int y2)
    {
        //once temp color ve temp tile olusturuyor. Eger olusturmasaydi kaydirilan tasin rengi kaybolurdu.
        // yer degistirme icin once temp olusturuyor diyelim ki kirmizi
        // daha sonra ilk yerde olan kirmiziyi diger yerde olan maviyle degistiriyor.
        // mavi olan tempcolor a geciyor. Digeri mavi oluyor.
        TileColors tempColor = grid[x1, y1];
        grid[x1, y1] = grid[x2, y2];
        grid[x2, y2] = tempColor;

        Tile tempTile = tiles[x1, y1];
        tiles[x1, y1] = tiles[x2, y2];
        tiles[x2, y2] = tempTile;


        tiles[x1, y1].x = x1;
        tiles[x1, y1].y = y1;

        tiles[x2, y2].x = x2;
        tiles[x2, y2].y = y2;


        tiles[x1, y1].MoveTo(new Vector2(x1,y1), swapDuration, 0);
        tiles[x2, y2].MoveTo(new Vector2(x2,y2), swapDuration, 0);
        yield return new WaitForSeconds(swapDuration);
    }

    HashSet<Tile> FindMatches() //liste kendisine ekstra bir sey eklenmesine izin verir fakat hashset izin vermez.
    //dolayisiyla burada buldugumuz eslesmelerdeki taslarin 2 kere patlamasini engellemis oluyoruz.
    {
        matchedTiles = new HashSet<Tile>();
        propellerPositions = new List<Vector2Int>();
        horizontalRocketPositions = new List<Vector2Int>();
        verticalRocketPositions = new List<Vector2Int>();
        bombPositions = new List<Vector2Int>();
        List<Vector2Int> horizontalCells = new List<Vector2Int>();
        List<Vector2Int> verticalCells = new List<Vector2Int>();



        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileColors color = grid[x, y];

                if (color == TileColors.None)
                {
                    continue;
                }

                if (x + 1 < width && y + 1 < height && grid[x + 1, y] == color && grid[x, y + 1] == color && grid[x + 1, y + 1] == color)
                {
                    
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x + 1, y]);
                    matchedTiles.Add(tiles[x, y + 1]);
                    matchedTiles.Add(tiles[x + 1, y + 1]);


                    Vector2Int spawnPos = new Vector2Int(x,y);
                    for(int i = 0; i < 2; i++)
                    {
                        for(int j = 0; j < 2; j++)
                        {
                            Vector2Int cell = new Vector2Int(x + i, y + j);
                            if(cell == swapPosA || cell == swapPosB)
                            {
                                spawnPos = cell;
                            }
                        }
                    }
                    propellerPositions.Add(spawnPos);
                    //2x2 match
                }
                if (x + 2 < width && grid[x + 1, y] == color && grid[x + 2, y] == color)
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x + 1, y]);
                    matchedTiles.Add(tiles[x + 2, y]);
                    //1x3 horizontal match

                    horizontalCells.Add(new Vector2Int(x,y));
                    horizontalCells.Add(new Vector2Int(x + 1,y));
                    horizontalCells.Add(new Vector2Int(x + 2,y));
                }

                if (y + 2 < height && grid[x, y + 1] == color && grid[x, y + 2] == color)
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x, y + 1]);
                    matchedTiles.Add(tiles[x, y + 2]);
                    //1x3 vertical match

                    verticalCells.Add(new Vector2Int(x,y));
                    verticalCells.Add(new Vector2Int(x,y + 1));
                    verticalCells.Add(new Vector2Int(x,y + 2));
                }

                if(x + 3 < width && grid[x + 1, y] == color && grid[x + 2, y] == color && grid[x + 3 , y] == color
                && (x - 1 < 0 || grid[x - 1, y] != color)
                && (x + 4 >= width || grid[x + 4, y] != color))
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x + 1, y]);
                    matchedTiles.Add(tiles[x + 2, y]);
                    matchedTiles.Add(tiles[x + 3 , y]);

                    Vector2Int spawnPosX = new Vector2Int(x,y);
                    for(int i = 0; i < 4; i++)
                    {
                        Vector2Int cell = new Vector2Int(x + i,y);
                        if(cell == swapPosA || cell == swapPosB)
                        {
                            spawnPosX = cell;
                        }
                    }

                    //1x4 horizontal match

                    horizontalRocketPositions.Add(spawnPosX);
                }

                if(x + 4 < width && grid[x + 1, y] == color && grid[x + 2, y] == color && grid[x + 3 , y] == color && grid[x + 4 , y] == color)
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x + 1, y]);
                    matchedTiles.Add(tiles[x + 2, y]);
                    matchedTiles.Add(tiles[x + 3 , y]);
                    matchedTiles.Add(tiles[x + 4 , y]);


                    Vector2Int spawnPos = new Vector2Int(x,y);
                    for(int i = 0; i <= 4; i++)
                    {
                        Vector2Int cell = new Vector2Int(x + i,y);
                        if(cell == swapPosA || cell == swapPosB)
                        {
                            spawnPos = cell;
                        }  
                    }

                    bombPositions.Add(spawnPos);

                }
                
                if (y + 3 < height && grid[x, y + 1] == color && grid[x, y + 2] == color && grid[x, y + 3] == color
                    && (y - 1 < 0 || grid[x, y - 1] != color)
                    && (y + 4 >= height || grid[x, y + 4] != color))                
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x, y + 1]);
                    matchedTiles.Add(tiles[x, y + 2]);
                    matchedTiles.Add(tiles[x , y + 3]);
                    //1x4 vertical match

                    Vector2Int spawnPosY = new Vector2Int(x,y);
                    for(int i = 0; i < 4; i++)
                    {
                        Vector2Int cell = new Vector2Int(x ,y + i);
                        if(cell == swapPosA || cell == swapPosB)
                        {
                            spawnPosY = cell;
                        }
                    }
                    verticalRocketPositions.Add(spawnPosY);
                }

                if (y + 4 < height && grid[x, y + 1] == color && grid[x, y + 2] == color && grid[x, y + 3] == color && grid[x, y + 4] == color)
                {
                    matchedTiles.Add(tiles[x, y]);
                    matchedTiles.Add(tiles[x, y + 1]);
                    matchedTiles.Add(tiles[x, y + 2]);
                    matchedTiles.Add(tiles[x, y + 3]);
                    matchedTiles.Add(tiles[x, y + 4]);
                    //1x5 vertical match

                    Vector2Int spawnPos = new Vector2Int(x, y);
                    for (int i = 0; i <= 4; i++)
                    {
                        Vector2Int cell = new Vector2Int(x, y + i);
                        if (cell == swapPosA || cell == swapPosB)
                        {
                            spawnPos = cell;
                        }
                    }

                    bombPositions.Add(spawnPos);
                    //vertical 1x5 match.
                }   
                
            }
        }

        foreach(Vector2Int cell in horizontalCells)
        {
            if(verticalCells.Contains(cell))
            {
                bombPositions.Add(cell);
            }
        }
        
        return matchedTiles;

    }

    void DestroyMatches(HashSet<Tile> matchedTiles)
    {
        DamageObstacles(matchedTiles); // hem dogrudan isabet hem komsu eslesme/booster buradan hasar verir.

        foreach (Tile tile in matchedTiles)
        {
            if (tile.GetComponent<Obstacle>() != null)
            {
                continue; // obstacle direkt yok edilmez, sadece can sistemiyle (DamageObstacles) patlar.
            }

            grid[tile.x, tile.y] = TileColors.None;
            tiles[tile.x, tile.y] = null;
            Destroy(tile.gameObject);
        }
    }

    static readonly Vector2Int[] neighborDirections =
    {
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0)
    };

    void DamageObstacles(HashSet<Tile> destroyedTiles)
    {
        HashSet<Obstacle> damagedObstacles = new HashSet<Obstacle>();

        foreach (Tile tile in destroyedTiles)
        {
            Obstacle directHit = tile.GetComponent<Obstacle>();
            if (directHit != null)
            {
                damagedObstacles.Add(directHit); // eslesme/booster dogrudan bu obstacle'in hucresine denk geldi.
            }

            foreach (Vector2Int direction in neighborDirections)
            {
                int neighborX = tile.x + direction.x;
                int neighborY = tile.y + direction.y;

                if (neighborX < 0 || neighborX >= width || neighborY < 0 || neighborY >= height)
                {
                    continue;
                }

                Tile neighborTile = tiles[neighborX, neighborY];
                if (neighborTile == null)
                {
                    continue;
                }

                Obstacle neighborObstacle = neighborTile.GetComponent<Obstacle>();
                if (neighborObstacle != null)
                {
                    damagedObstacles.Add(neighborObstacle); // ayni obstacle bu turda sadece bir kez hasar alsin.
                }
            }
        }

        foreach (Obstacle obstacle in damagedObstacles)
        {
            obstacle.TakeDamage();

            if (obstacle.IsDestroyed())
            {
                Tile obstacleTile = obstacle.GetComponent<Tile>();
                tiles[obstacleTile.x, obstacleTile.y] = null; // bosalan yer FillBoard tarafindan meyveyle dolduruluyor.
                Destroy(obstacle.gameObject);
            }
        }
    }

    void DropTiles()
    {
        for (int x = 0; x < width; x++)
        {
            int emptyY = 0;
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] == null)
                {
                    continue;
                }

                if (tiles[x, y].GetComponent<Obstacle>() != null)
                {
                    emptyY = y + 1; // obstacle sabit durur, yercekimi ondan sonraki bosluktan devam eder.
                    continue;
                }

                Tile tile = tiles[x, y];
                if (y != emptyY)
                {
                    grid[x, emptyY] = grid[x, y];
                    grid[x, y] = TileColors.None;

                    tiles[x, emptyY] = tile;
                    tiles[x, y] = null;

                    tile.y = emptyY;

                    tile.MoveTo(new Vector2(x, emptyY), dropDuration , 0);
                }
                emptyY++;
            }
        }
    }

    void FillBoard()
    {
        for(int x = 0; x < width; x++)
        {
            int emptyCount = 0;
            for(int y = 0; y < height; y++)
            {
                if(tiles[x,y] == null) emptyCount++;
            }
            for(int y = 0; y < height; y++)
            {
                if(tiles[x,y] == null)
                {
                    grid[x,y] = (TileColors)Random.Range(0, gameManager.levelData.colorCount);
                    SpawnTile(x,y);
                    tiles[x,y].transform.position = new Vector2(x,y + emptyCount);
                    tiles[x,y].MoveTo(new Vector2(x,y) , dropDuration , 0f);
                }
            }
        }
    }


    void IncreasePoints(int amount)
    {
        gameManager.ApplyPoints(amount);  
    }


    void SpawnPropeller(int x , int y)
    {
        if(tiles[x,y] != null) return;

        Vector2 pos = new Vector2(x,y);
        GameObject propellerObject = Instantiate(propellerPrefab , pos , Quaternion.identity);
        Tile propeller = propellerObject.GetComponent<Tile>();
        propeller.x = x;
        propeller.y = y;
        tiles[x,y] = propeller;
        grid[x,y] = TileColors.None;
    }

    void SpawnBomb(int x , int y)
    {
        if(tiles[x,y] != null) return;

        Vector2 pos = new Vector2(x,y);
        GameObject bombObject = Instantiate(bombPrefab , pos , Quaternion.identity);
        Tile bomb = bombObject.GetComponent<Tile>();
        bomb.x = x;
        bomb.y = y;
        tiles[x,y] = bomb;
        grid[x,y] = TileColors.None;
    }

    void SpawnHorizontalRocket(int x , int y)
    {
        if(tiles[x,y] != null) return;

        Vector2 pos = new Vector2(x,y);
        GameObject horizontalRocketObject = Instantiate(horizontalRocketPrefab , pos , horizontalRocketPrefab.transform.rotation);
        Tile horizontalRocket = horizontalRocketObject.GetComponent<Tile>();
        horizontalRocket.x = x;
        horizontalRocket.y = y;
        tiles[x,y] = horizontalRocket;
        grid[x,y] = TileColors.None;
    }

    void SpawnVerticalRocket(int x , int y)
    {
        if(tiles[x,y] != null) return;

        Vector2 pos = new Vector2(x,y);
        GameObject verticalRocketObject = Instantiate(verticalRocketPrefab , pos , verticalRocketPrefab.transform.rotation);
        Tile verticalRocket = verticalRocketObject.GetComponent<Tile>();
        verticalRocket.x = x;
        verticalRocket.y = y;
        tiles[x,y] = verticalRocket;
        grid[x,y] = TileColors.None;
    }

    public TileColors GetColorAt(int x , int y)
    {
        return grid[x,y];
    }

    IEnumerator ActivateBooster(List<Vector2Int> targets)
    {
        isAnimating = true;
        HashSet<Tile> tileObjects = new HashSet<Tile>();
        foreach(Vector2Int pos in targets)
        {
           if(tiles[pos.x , pos.y] != null) 
           {
                tileObjects.Add(tiles[pos.x , pos.y]);  
           }
        }
    
        DestroyMatches(tileObjects);
        IncreasePoints(tileObjects.Count);
        gameManager.UpdatePoints();
        DropTiles();
        yield return new WaitForSeconds(dropDuration);
        FillBoard();
        yield return new WaitForSeconds(dropDuration);

        yield return StartCoroutine(ResolveMatches());
        isAnimating = false;

        gameManager.CheckLevelEnd();

    }

    IEnumerator ResolveMatches()
    //finds every match on the board and makes them pop untill there are no more matches.
    {
        matchedTiles = FindMatches();

        while(matchedTiles.Count > 0)
        {
            DestroyMatches(matchedTiles);
            foreach(Vector2Int pos in bombPositions)
            {
                SpawnBomb(pos.x , pos.y);
            }
            foreach(Vector2Int pos in verticalRocketPositions)
            {
                SpawnVerticalRocket(pos.x , pos.y);
            }
            foreach(Vector2Int pos in horizontalRocketPositions)
            {
                SpawnHorizontalRocket(pos.x , pos.y);
            }
            foreach(Vector2Int pos in propellerPositions)
            {
                SpawnPropeller(pos.x , pos.y);
            }

            swapPosA = NoSwap;
            swapPosB = NoSwap;

            IncreasePoints(matchedTiles.Count);
            gameManager.UpdatePoints();

            DropTiles();
            yield return new WaitForSeconds(dropDuration);
            FillBoard();
            yield return new WaitForSeconds(dropDuration);
            
            matchedTiles = FindMatches();
            //In order to restart the loop this was added.
        } 
    }
}

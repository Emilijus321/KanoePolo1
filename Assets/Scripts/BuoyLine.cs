using UnityEngine;
public class BuoyLine : MonoBehaviour
{
    public GameObject buoyPrefab;
    public float fieldLength = 35f;      
    public float fieldWidth = 23f;       
    public float desiredSpacing = 2f;   
    public Color normalColor = Color.white;
    public Color markColor = Color.red;

    void Start()
    {
        float halfL = fieldLength / 2f;
        float halfW = fieldWidth / 2f;

        for (int i = 0; i <= 6; i++)
        {
            bool isMark = (i == 6);
            PlaceOnSides(-halfL + i, isMark);  
            PlaceOnSides(halfL - i, isMark); 
        }

        float start = -halfL + 6f;                                  
        float distance = 0f - start;                              
        int gaps = Mathf.Max(1, Mathf.RoundToInt(distance / desiredSpacing));
        float step = distance / gaps;

        for (int j = 1; j < gaps; j++)
        {
            float x = start + j * step;
            PlaceOnSides(x, false);           
            PlaceOnSides(-x, false);           
        }

        PlaceOnSides(0f, true);

        int m = Mathf.RoundToInt(fieldWidth);
        for (int j = 1; j < m; j++)
        {
            float y = -halfW + j;
            Spawn(new Vector2(-halfL, y), false);
            Spawn(new Vector2(halfL, y), false);
        }
    }

    void PlaceOnSides(float x, bool isMark)
    {
        float halfW = fieldWidth / 2f;
        Spawn(new Vector2(x, halfW), isMark);
        Spawn(new Vector2(x, -halfW), isMark);
    }

    void Spawn(Vector2 pos, bool isMark)
    {
        GameObject b = Instantiate(buoyPrefab, pos, Quaternion.identity, transform);
        b.GetComponent<SpriteRenderer>().color = isMark ? markColor : normalColor;
    }
}
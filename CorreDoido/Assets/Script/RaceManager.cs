using UnityEngine;

public class RaceManager : MonoBehaviour
{
    private GameObject[] players = new GameObject[2];
    public float maxDistance;
    void Start()
    {
        players[0] = GameObject.Find("Player");
        players[1] = GameObject.Find("Other");
    }

    // Update is called once per frame
    void Update()
    {
        if(CalcularDistancia(players[0], players[1]) > maxDistance)
        {
            Debug.Log($"O jogador {MaisAEsquerda(players[0], players[1])} PERDEU!!!");
        }
    }

    float CalcularDistancia(GameObject obj1, GameObject obj2)
    {
        return Vector2.Distance(obj1.transform.position, obj2.transform.position);
    }

    GameObject MaisAEsquerda(GameObject obj1, GameObject obj2)
    {
        return obj1.transform.position.x < obj2.transform.position.x ? obj1 : obj2;
    }
}

using UnityEngine;

public class FermeSpawner : MonoBehaviour
{
    public Transform spawnMusee;
    public Transform spawnMaison;
    public Transform spawnMaisonFred;

    void Start()
    {
        if (SpawnManager.lastDoor == "Musee")
            transform.position = spawnMusee.position;
        else if (SpawnManager.lastDoor == "Maison")
            transform.position = spawnMaison.position;
        else if (SpawnManager.lastDoor == "MaisonFred")
            transform.position = spawnMaisonFred.position;
        // if lastDoor is empty (game just started), player stays at default position
    }
}
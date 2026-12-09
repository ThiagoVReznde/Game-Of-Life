using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;
using System.Runtime.Serialization;

public class GameBoard : MonoBehaviour
{
    [SerializeField] private Tilemap currentState;
    [SerializeField] private Tilemap nextState;
    [SerializeField] private Tile aliveTile;
    
    [SerializeField] private float updateInterval = 0.1f;

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text bestScore;
    int best = 0;
    
    private Camera mainCamera;
    private Coroutine simulationCoroutine;
    [SerializeField] private GameObject pause;
    [SerializeField] private GameObject play;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sfxQuadradinhos;
    [SerializeField] private AudioClip sfxNovaTela;
    [SerializeField] private AudioClip sfxPause;

    private HashSet<Vector3Int> aliveCells;
    private HashSet<Vector3Int> cellsToCheck;
    private bool isSimulating = false;
    int contador = 0;
    

    private void Awake()
    {
        mainCamera = Camera.main;

        aliveCells = new HashSet<Vector3Int>();
        cellsToCheck = new HashSet<Vector3Int>();

        audioSource.PlayOneShot(sfxQuadradinhos);
    }

    private void Update()
    {
        UpdateUI();

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleSimulation();
        }

        if (!isSimulating && Input.GetKeyDown(KeyCode.C))
        {
            Clear();
        }

        if (!isSimulating)
        {
            HandleMouseInput();
        }
    }

    private void ToggleSimulation()
    {
        isSimulating = !isSimulating;
        pause.SetActive(!isSimulating);
        play.SetActive(isSimulating);

        if (!isSimulating)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(sfxPause);
        }

        if (isSimulating)
        {
            simulationCoroutine = StartCoroutine(Simulate()); 
        }
    }

    private IEnumerator Simulate()
    {
        var interval = new WaitForSeconds(updateInterval);

        while (isSimulating)
        {
            updateState();
            yield return interval;
        }
    }

    private void updateState()
    {
        bool play_audio = false;
        cellsToCheck.Clear();

        foreach (Vector3Int cell in aliveCells)
        {
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    cellsToCheck.Add(cell + new Vector3Int(i, j, 0));
                }
            }
        }

        foreach (Vector3Int cell in cellsToCheck)
        {
            int neighbours = CountNeighbors(cell);
            bool alive = IsAlive(cell);

            if (!alive && neighbours == 3)
            {
                nextState.SetTile(cell, aliveTile);
                aliveCells.Add(cell);
                play_audio = true;
            }   
            else if (alive && (neighbours < 2 || neighbours > 3))
            {
                nextState.SetTile(cell, null);
                aliveCells.Remove(cell);
                play_audio = true;
            }
            else
            {
                nextState.SetTile(cell, currentState.GetTile(cell));
            }
        }

        Tilemap aux = currentState;
        currentState = nextState;
        nextState = aux;
        nextState.ClearAllTiles();

        if (play_audio)
        {
            float rand_pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            audioSource.pitch = rand_pitch;
            audioSource.PlayOneShot(sfxNovaTela, 0.2f);
        }
    }

    private int CountNeighbors(Vector3Int cell)
    {
        int count = 0;

        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                Vector3Int neighbour = cell + new Vector3Int(i, j, 0);
                
                if (IsAlive(neighbour))
                    count++;
            }
        }

        return count;
    }

    private bool IsAlive(Vector3Int cell)
    {
        return currentState.GetTile(cell) == aliveTile;
    }

    private void HandleMouseInput()
    {
        if (Input.GetMouseButton(0))
        {
            Vector3Int cell = GetMouseCellPosition();
            currentState.SetTile(cell, aliveTile);
            
            if (!aliveCells.Contains(cell))
            {
                aliveCells.Add(cell);
                float rand_pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                audioSource.pitch = rand_pitch + 0.55f;
                audioSource.PlayOneShot(sfxQuadradinhos, 0.2f);
            }
        }

        else if (Input.GetMouseButton(1))
        {
            Vector3Int cell = GetMouseCellPosition();
            currentState.SetTile(cell, null);

            if (aliveCells.Contains(cell))
                aliveCells.Remove(cell);
        }
    }

    private Vector3Int GetMouseCellPosition()
    {
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;
        return currentState.WorldToCell(mouseWorldPos);
    }

    private void Clear()
    {
        currentState.ClearAllTiles();
        nextState.ClearAllTiles();

        aliveCells.Clear();
    }

    private void UpdateUI()
    {
        contador = aliveCells.Count;
        scoreText.text = $"Células Vivas: {contador}";

        if (isSimulating)
            best = Mathf.Max(contador, best);
        bestScore.text = $"Melhor Score: {best}";
    }
}

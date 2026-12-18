using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class LevelData
{
    public string levelName = "Level 1";
    public int rows = 3;
    public int columns = 1;
    public Vector2Int startCell = new Vector2Int(0, 0);
    public GridEdge startEdge = GridEdge.Up;
    public Vector2Int finishCell = new Vector2Int(2, 0);
    public GridEdge finishEdge = GridEdge.Down;
    public GameObject piecesGroup;
    public int cellSizeLimit;
}

public class LevelManager : MonoBehaviour
{
    [SerializeField] private Board board;
    [SerializeField] private Button resetButton;
    [SerializeField] private WinStarBurst winStarEffect;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private catwin catWinAnimation;

    [SerializeField] private List<LevelData> levels = new List<LevelData>();
    [SerializeField] private float delayBeforeWinPanel = 1.4f;
    [SerializeField] private float fallbackNextLevelDelay = 2.8f;

    private readonly List<cat> _pieces = new List<cat>();
    private int _currentLevelIndex;
    private Coroutine _transitionCoroutine;

    public bool IsLevelWon { get; private set; }
    public int CurrentLevelIndex => _currentLevelIndex;

    private void Start()
    {
        if (catWinAnimation != null)
            catWinAnimation.OnPassCompleted += HandleCatWinFinished;

        int selectedLevel = PlayerPrefs.GetInt("SelectedLevel", 0);
        LoadLevel(selectedLevel);
    }

    private void OnDestroy()
    {
        if (catWinAnimation != null)
            catWinAnimation.OnPassCompleted -= HandleCatWinFinished;
    }

    public void LoadLevel(int index)
    {
        if (levels == null || levels.Count == 0) return;

        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }

        IsLevelWon = false;
        _currentLevelIndex = index % levels.Count;

        if (winStarEffect != null)
            winStarEffect.ClearStars();

        if (winPanel != null)
            winPanel.SetActive(false);

        for (int i = 0; i < levels.Count; i++)
        {
            if (levels[i].piecesGroup != null)
                levels[i].piecesGroup.SetActive(i == _currentLevelIndex);
        }

        LevelData data = levels[_currentLevelIndex];
        board.GenerateGrid(data.rows, data.columns, data.startCell, data.startEdge, data.finishCell, data.finishEdge, data.cellSizeLimit);

        _pieces.Clear();
        if (data.piecesGroup != null)
        {
            foreach (Transform child in data.piecesGroup.transform)
            {
                if (child.TryGetComponent(out cat piece))
                {
                    piece.Init(board, this);
                    _pieces.Add(piece);
                }
            }
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.ResetGameplayPathProgress();
    }

    public void ResetLevel()
    {
        if (IsLevelWon) return;

        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }

        if (winStarEffect != null)
            winStarEffect.ClearStars();

        if (winPanel != null)
            winPanel.SetActive(false);

        foreach (cat piece in _pieces)
        {
            piece.ResetToTray();
        }

        UpdatePathProgress();
    }

    public bool IsCellOccupied(Vector2Int cell, cat ignorePiece)
    {
        foreach (cat piece in _pieces)
        {
            if (piece == ignorePiece) continue;
            if (piece.CurrentBoardCells.Contains(cell))
                return true;
        }
        return false;
    }

    public void UpdatePathProgress()
    {
        if (AudioManager.Instance == null || board == null || _pieces == null || _pieces.Count == 0)
            return;

        Vector2Int currentCell = board.StartCell;
        GridEdge currentEntryEdge = board.StartEdge;
        int connectedPieces = 0;
        int maxSteps = _pieces.Count + 2;

        for (int step = 0; step < maxSteps; step++)
        {
            cat currentPiece = FindPieceAtCell(currentCell);
            if (currentPiece == null) break;

            if (!currentPiece.TryTraverseYarn(currentCell, currentEntryEdge, out Vector2Int exitCell, out GridEdge exitEdge))
                break;

            connectedPieces++;

            if (exitCell == board.FinishCell && exitEdge == board.FinishEdge)
            {
                connectedPieces = _pieces.Count;
                break;
            }

            currentCell = GetNeighborCell(exitCell, exitEdge);
            currentEntryEdge = GetOppositeEdge(exitEdge);

            if (currentCell.x < 0 || currentCell.x >= board.Rows ||
                currentCell.y < 0 || currentCell.y >= board.Columns)
            {
                break;
            }
        }

        float progress = Mathf.Clamp01((float)connectedPieces / _pieces.Count);
        AudioManager.Instance.SetGameplayPathProgress(progress);
    }

    public void CheckWinCondition()
    {
        if (IsLevelWon) return;

        UpdatePathProgress();

        int totalRequiredCells = board.Rows * board.Columns;
        int occupiedCount = 0;
        foreach (cat piece in _pieces)
        {
            occupiedCount += piece.CurrentBoardCells.Count;
        }
        if (occupiedCount != totalRequiredCells) return;

        Vector2Int currentCell = board.StartCell;
        GridEdge currentEntryEdge = board.StartEdge;
        int maxSteps = totalRequiredCells + 2;

        for (int step = 0; step < maxSteps; step++)
        {
            cat currentPiece = FindPieceAtCell(currentCell);
            if (currentPiece == null) return;

            if (!currentPiece.TryTraverseYarn(currentCell, currentEntryEdge, out Vector2Int exitCell, out GridEdge exitEdge))
                return;

            if (exitCell == board.FinishCell && exitEdge == board.FinishEdge)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelWin();
                OnLevelWin();
                return;
            }

            currentCell = GetNeighborCell(exitCell, exitEdge);
            currentEntryEdge = GetOppositeEdge(exitEdge);

            if (currentCell.x < 0 || currentCell.x >= board.Rows ||
                currentCell.y < 0 || currentCell.y >= board.Columns)
            {
                return;
            }
        }
    }

    private cat FindPieceAtCell(Vector2Int cell)
    {
        foreach (cat piece in _pieces)
        {
            if (piece.CurrentBoardCells.Contains(cell))
                return piece;
        }
        return null;
    }

    private Vector2Int GetNeighborCell(Vector2Int cell, GridEdge edge)
    {
        switch (edge)
        {
            case GridEdge.Up: return new Vector2Int(cell.x - 1, cell.y);
            case GridEdge.Down: return new Vector2Int(cell.x + 1, cell.y);
            case GridEdge.Left: return new Vector2Int(cell.x, cell.y - 1);
            case GridEdge.Right: return new Vector2Int(cell.x, cell.y + 1);
            default: return cell;
        }
    }

    private GridEdge GetOppositeEdge(GridEdge edge)
    {
        switch (edge)
        {
            case GridEdge.Up: return GridEdge.Down;
            case GridEdge.Down: return GridEdge.Up;
            case GridEdge.Left: return GridEdge.Right;
            case GridEdge.Right: return GridEdge.Left;
            default: return edge;
        }
    }

    private void OnLevelWin()
    {
        IsLevelWon = true;

        int currentLevelNumber = _currentLevelIndex + 1;
        int nextLevelNumber = _currentLevelIndex + 2;
        PlayerPrefs.SetInt("LevelCompleted_" + currentLevelNumber, 1);
        PlayerPrefs.SetInt("LevelUnlocked_" + nextLevelNumber, 1);
        PlayerPrefs.Save();

        if (_transitionCoroutine != null)
            StopCoroutine(_transitionCoroutine);

        _transitionCoroutine = StartCoroutine(WinSequenceRoutine());
    }

    private IEnumerator WinSequenceRoutine()
    {
        if (winStarEffect != null && board != null)
        {
            winStarEffect.PlayBurst(board.transform.position);
        }

        if (delayBeforeWinPanel > 0f)
            yield return new WaitForSeconds(delayBeforeWinPanel);

        if (winPanel != null)
            winPanel.SetActive(true);

        if (catWinAnimation == null)
        {
            yield return new WaitForSeconds(fallbackNextLevelDelay);
            LoadLevel(_currentLevelIndex + 1);
        }
    }

    private void HandleCatWinFinished()
    {
        if (!IsLevelWon) return;
        LoadLevel(_currentLevelIndex + 1);
    }
}

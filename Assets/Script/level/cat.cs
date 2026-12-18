using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum PieceShape
{
    Custom,
    Single_1x1,
    Line_2x1,
    Line_3x1,
    Line_1x4,
    Square_2x2,
    Rect_3x2,
    Corner_TopLeft_2x2,
    L_Vertical_3x2,
    L_Horizontal_2x3,
    Z_Vertical_3x2,
    Z_Horizontal_2x3
}

[System.Serializable]
public struct YarnPort
{
    public Vector2Int localCell;
    public GridEdge edge;
}

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class cat : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private PieceShape shapePreset = PieceShape.Custom;

    [SerializeField] private int baseRows = 1;
    [SerializeField] private int baseCols = 1;

    [SerializeField]
    private List<Vector2Int> occupiedLocalCells = new List<Vector2Int>
    {
        new Vector2Int(0, 0)
    };

    [SerializeField] private YarnPort portA = new YarnPort { localCell = new Vector2Int(0, 0), edge = GridEdge.Up };
    [SerializeField] private YarnPort portB = new YarnPort { localCell = new Vector2Int(0, 0), edge = GridEdge.Down };

    [SerializeField] private float dragFollowSmoothTime = 0.08f;
    [SerializeField] private float settleSmoothTime = 0.12f;
    [SerializeField] private float pickupScale = 1.1f;
    [SerializeField] private float scaleSmoothSpeed = 16f;
    [SerializeField] private float rotationSmoothSpeed = 20f;
    [SerializeField] private float minDragDistance = 12f;

    [SerializeField] private float snapToleranceCells = 0.85f;

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Shadow _dropShadow;
    private Board _board;
    private LevelManager _levelManager;

    private int _rotationStep;
    private int _initialRotationStep;
    private bool _isDragging;
    private bool _hasActuallyDragged;
    private bool _hasSavedTrayState;
    private bool _wasOnBoardBeforeDrag;
    private Vector2 _dragStartScreenPos;
    private Vector2 _trayPosition;
    private Vector2 _posBeforeDrag;
    private int _rotBeforeDrag;

    private Vector2 _grabOffset;
    private Vector2 _targetAnchoredPos;
    private Vector2 _moveVelocity;
    private float _visualRotZ;
    private Vector3 _baseScale = Vector3.one;
    private float _currentScaleMult = 1f;
    private float _targetScaleMult = 1f;
    private float _shadowElevation;

    public List<Vector2Int> CurrentBoardCells { get; private set; } = new List<Vector2Int>();
    public bool IsPlacedOnBoard => CurrentBoardCells.Count > 0;

    private void OnValidate()
    {
        ApplyShapePreset();
    }

    private void Update()
    {
        if (_rectTransform == null) return;

        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;

        Vector2 prevPos = _rectTransform.anchoredPosition;
        float smoothTime = (_isDragging && _hasActuallyDragged) ? dragFollowSmoothTime : settleSmoothTime;

        if ((_targetAnchoredPos - prevPos).sqrMagnitude > 0.001f)
        {
            _rectTransform.anchoredPosition = Vector2.SmoothDamp(
                prevPos,
                _targetAnchoredPos,
                ref _moveVelocity,
                smoothTime,
                Mathf.Infinity,
                dt
            );
        }
        else
        {
            _rectTransform.anchoredPosition = _targetAnchoredPos;
            _moveVelocity = Vector2.zero;
        }

        float targetRotZ = -90f * _rotationStep;
        _visualRotZ = Mathf.LerpAngle(_visualRotZ, targetRotZ, 1f - Mathf.Exp(-rotationSmoothSpeed * dt));
        _rectTransform.localEulerAngles = new Vector3(0f, 0f, _visualRotZ);

        _currentScaleMult = Mathf.Lerp(_currentScaleMult, _targetScaleMult, 1f - Mathf.Exp(-scaleSmoothSpeed * dt));
        _rectTransform.localScale = _baseScale * _currentScaleMult;

        if (_dropShadow != null)
        {
            float targetElev = (_isDragging && _hasActuallyDragged) ? 1f : 0f;
            _shadowElevation = Mathf.Lerp(_shadowElevation, targetElev, 1f - Mathf.Exp(-16f * dt));
            _dropShadow.effectDistance = new Vector2(4f * _shadowElevation, -8f * _shadowElevation);
            _dropShadow.effectColor = new Color(0.22f, 0.14f, 0.10f, 0.22f * _shadowElevation);
        }
    }

    public void ApplyShapePreset()
    {
        switch (shapePreset)
        {
            case PieceShape.Single_1x1:
                baseRows = 1; baseCols = 1;
                occupiedLocalCells = new List<Vector2Int> { new Vector2Int(0, 0) };
                break;

            case PieceShape.Line_2x1:
                baseRows = 2; baseCols = 1;
                occupiedLocalCells = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0) };
                break;

            case PieceShape.Line_3x1:
                baseRows = 3; baseCols = 1;
                occupiedLocalCells = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) };
                break;

            case PieceShape.Line_1x4:
                baseRows = 1; baseCols = 4;
                occupiedLocalCells = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(0, 3) };
                break;

            case PieceShape.Square_2x2:
                baseRows = 2; baseCols = 2;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0), new Vector2Int(0, 1),
                    new Vector2Int(1, 0), new Vector2Int(1, 1)
                };
                break;

            case PieceShape.Rect_3x2:
                baseRows = 3; baseCols = 2;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0), new Vector2Int(0, 1),
                    new Vector2Int(1, 0), new Vector2Int(1, 1),
                    new Vector2Int(2, 0), new Vector2Int(2, 1)
                };
                break;

            case PieceShape.Corner_TopLeft_2x2:
                baseRows = 2; baseCols = 2;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0), new Vector2Int(1, 1)
                };
                break;

            case PieceShape.L_Vertical_3x2:
                baseRows = 3; baseCols = 2;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0),
                    new Vector2Int(2, 0), new Vector2Int(2, 1)
                };
                break;

            case PieceShape.L_Horizontal_2x3:
                baseRows = 2; baseCols = 3;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2)
                };
                break;

            case PieceShape.Z_Vertical_3x2:
                baseRows = 3; baseCols = 2;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0), new Vector2Int(1, 1),
                    new Vector2Int(2, 1)
                };
                break;

            case PieceShape.Z_Horizontal_2x3:
                baseRows = 2; baseCols = 3;
                occupiedLocalCells = new List<Vector2Int>
                {
                    new Vector2Int(0, 0), new Vector2Int(0, 1),
                    new Vector2Int(1, 1), new Vector2Int(1, 2)
                };
                break;
        }
    }

    public void Init(Board board, LevelManager levelManager)
    {
        ApplyShapePreset();
        _board = board;
        _levelManager = levelManager;
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();

        if (TryGetComponent(out Image _))
        {
            _dropShadow = GetComponent<Shadow>();
            if (_dropShadow == null)
                _dropShadow = gameObject.AddComponent<Shadow>();

            _dropShadow.effectColor = new Color(0.22f, 0.14f, 0.10f, 0f);
            _dropShadow.effectDistance = Vector2.zero;
        }

        NormalizePivotToCenter();

        if (!_hasSavedTrayState)
        {
            _trayPosition = _rectTransform.anchoredPosition;
            _baseScale = _rectTransform.localScale;
            int steps = Mathf.RoundToInt(-_rectTransform.localEulerAngles.z / 90f) % 4;
            if (steps < 0) steps += 4;
            _initialRotationStep = steps;
            _hasSavedTrayState = true;
        }

        SyncSizeWithBoard();
        ResetToTray();
    }

    private void NormalizePivotToCenter()
    {
        Vector2 centerPivot = new Vector2(0.5f, 0.5f);
        if (_rectTransform.pivot == centerPivot) return;

        Vector2 size = _rectTransform.rect.size;
        Vector2 deltaPivot = centerPivot - _rectTransform.pivot;
        _rectTransform.pivot = centerPivot;
        _rectTransform.anchoredPosition += new Vector2(deltaPivot.x * size.x, deltaPivot.y * size.y);
    }

    public void SyncSizeWithBoard()
    {
        if (_board == null) return;
        float w = baseCols * _board.CurrentCellSize + (baseCols - 1) * _board.CellSpacing;
        float h = baseRows * _board.CurrentCellSize + (baseRows - 1) * _board.CellSpacing;
        _rectTransform.sizeDelta = new Vector2(w, h);
    }

    public void ResetToTray()
    {
        CurrentBoardCells.Clear();
        _rotationStep = _initialRotationStep;
        _visualRotZ = -90f * _rotationStep;
        _moveVelocity = Vector2.zero;
        _targetAnchoredPos = _trayPosition;
        _currentScaleMult = 1f;
        _targetScaleMult = 1f;
        _shadowElevation = 0f;

        if (_rectTransform != null)
        {
            _rectTransform.localEulerAngles = new Vector3(0f, 0f, _visualRotZ);
            _rectTransform.anchoredPosition = _trayPosition;
            _rectTransform.localScale = _baseScale;
        }
    }
    private void SmoothReturnToTray()
    {
        CurrentBoardCells.Clear();
        _rotationStep = _initialRotationStep;
        _targetAnchoredPos = _trayPosition;
        _targetScaleMult = 1f;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isDragging) return;
        TryRotate90();
    }

    private void TryRotate90()
    {
        if (_levelManager == null || _levelManager.IsLevelWon) return;

        int oldRot = _rotationStep;
        _rotationStep = (_rotationStep + 1) % 4;

        if (IsPlacedOnBoard)
        {
            if (!TrySnapToBoard(0.2f, out _))
            {
                _rotationStep = oldRot;
                _levelManager.UpdatePathProgress();
                return;
            }
            _levelManager.CheckWinCondition();
        }
        else
        {
            _levelManager.UpdatePathProgress();
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCatRotate();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_levelManager != null && _levelManager.IsLevelWon) return;

        _isDragging = true;
        _hasActuallyDragged = false;
        _dragStartScreenPos = eventData.position;
        _wasOnBoardBeforeDrag = IsPlacedOnBoard;
        _posBeforeDrag = _targetAnchoredPos;
        _rotBeforeDrag = _rotationStep;
        CurrentBoardCells.Clear();

        RectTransform parentRect = _rectTransform.parent as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            _grabOffset = _rectTransform.anchoredPosition - localPoint;
        }
        else
        {
            _grabOffset = Vector2.zero;
        }

        _targetAnchoredPos = _rectTransform.anchoredPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;

        // Chỉ tính là kéo thật sự khi di chuyển vượt ngưỡng minDragDistance
        if (!_hasActuallyDragged)
        {
            if (Vector2.Distance(eventData.position, _dragStartScreenPos) < minDragDistance)
                return;

            _hasActuallyDragged = true;
            _targetScaleMult = pickupScale;
            _rectTransform.SetAsLastSibling();
            _canvasGroup.blocksRaycasts = false;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCatTouch();

            if (_levelManager != null)
                _levelManager.UpdatePathProgress();
        }

        RectTransform parentRect = _rectTransform.parent as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            _targetAnchoredPos = localPoint + _grabOffset;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;
        _isDragging = false;
        _canvasGroup.blocksRaycasts = true;
        _targetScaleMult = 1f;

        if (!_hasActuallyDragged)
        {
            _targetAnchoredPos = _posBeforeDrag;

            if (_wasOnBoardBeforeDrag)
            {
                Vector2 visualPos = _rectTransform.anchoredPosition;
                _rectTransform.anchoredPosition = _posBeforeDrag;
                TrySnapToBoard(0.2f, out _);
                _rectTransform.anchoredPosition = visualPos;
            }

            TryRotate90();
            return;
        }

        Vector2 visualReleasePos = _rectTransform.anchoredPosition;
        _rectTransform.anchoredPosition = _targetAnchoredPos;

        bool touchingBoard = OverlapsBoardFrame();

        if (touchingBoard && TrySnapToBoard(snapToleranceCells, out _))
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCatPlaceBoard();
            _rectTransform.anchoredPosition = visualReleasePos;
            _levelManager.CheckWinCondition();
            return;
        }

        if (OverlapsAnyOtherCat())
        {
            _rectTransform.anchoredPosition = visualReleasePos;
            SmoothReturnToTray();
            if (_levelManager != null) _levelManager.UpdatePathProgress();
            return;
        }

        if (!touchingBoard)
        {
            _rectTransform.anchoredPosition = visualReleasePos;
            if (_levelManager != null) _levelManager.UpdatePathProgress();
            return;
        }

        _rectTransform.anchoredPosition = visualReleasePos;
        RevertToBeforeDrag();
        if (_levelManager != null) _levelManager.UpdatePathProgress();
    }

    private void RevertToBeforeDrag()
    {
        Vector2 visualPos = _rectTransform.anchoredPosition;
        _rotationStep = _rotBeforeDrag;
        _targetAnchoredPos = _posBeforeDrag;
        _targetScaleMult = 1f;

        if (_wasOnBoardBeforeDrag)
        {
            _rectTransform.anchoredPosition = _posBeforeDrag;
            TrySnapToBoard(0.2f, out _);
            _rectTransform.anchoredPosition = visualPos;
        }
    }

    private bool OverlapsBoardFrame()
    {
        if (_board == null) return false;
        RectTransform boardRect = _board.GetComponent<RectTransform>();
        if (boardRect == null) return false;

        Rect frame = boardRect.rect;
        float halfCell = _board.CurrentCellSize * 0.45f;

        foreach (Vector2 worldCenter in GetOccupiedCellWorldCenters())
        {
            Vector2 localInBoard = boardRect.InverseTransformPoint(worldCenter);
            bool overlapX = (localInBoard.x + halfCell > frame.xMin) && (localInBoard.x - halfCell < frame.xMax);
            bool overlapY = (localInBoard.y + halfCell > frame.yMin) && (localInBoard.y - halfCell < frame.yMax);

            if (overlapX && overlapY)
                return true;
        }

        return false;
    }

    private bool OverlapsAnyOtherCat()
    {
        if (_board == null || _rectTransform.parent == null) return false;

        List<Vector2> myWorldCenters = GetOccupiedCellWorldCenters();
        Vector3 stepVec = _rectTransform.parent.TransformVector(new Vector3(_board.CellStep * 0.95f, 0f, 0f));
        float minWorldDist = stepVec.magnitude;

        foreach (Transform sibling in _rectTransform.parent)
        {
            if (sibling == transform || !sibling.gameObject.activeInHierarchy) continue;
            if (!sibling.TryGetComponent(out cat otherCat)) continue;

            List<Vector2> otherWorldCenters = otherCat.GetOccupiedCellWorldCenters();
            for (int i = 0; i < myWorldCenters.Count; i++)
            {
                for (int j = 0; j < otherWorldCenters.Count; j++)
                {
                    if (Mathf.Abs(myWorldCenters[i].x - otherWorldCenters[j].x) < minWorldDist &&
                        Mathf.Abs(myWorldCenters[i].y - otherWorldCenters[j].y) < minWorldDist)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private List<Vector2> GetOccupiedCellWorldCenters()
    {
        List<Vector2> centers = new List<Vector2>(occupiedLocalCells.Count);
        if (_board == null || _rectTransform == null || _rectTransform.parent == null) return centers;

        for (int i = 0; i < occupiedLocalCells.Count; i++)
        {
            Vector2 offset = GetRotatedOffsetFromCenter(occupiedLocalCells[i]);
            Vector2 localCenter = _rectTransform.anchoredPosition +
                                  new Vector2(offset.y * _board.CellStep, -offset.x * _board.CellStep);
            centers.Add(_rectTransform.parent.TransformPoint(localCenter));
        }

        return centers;
    }

    private bool TrySnapToBoard(float toleranceCells, out bool hitOccupiedCell)
    {
        if (FindBestSnapPlacement(toleranceCells, out Vector2 snapAnchoredPos, out List<Vector2Int> targetCells, out hitOccupiedCell))
        {
            CurrentBoardCells = targetCells;
            _targetAnchoredPos = snapAnchoredPos;
            return true;
        }

        return false;
    }
    private bool FindBestSnapPlacement(
        float toleranceCells,
        out Vector2 bestAnchoredPos,
        out List<Vector2Int> bestTargetCells,
        out bool hitOccupiedCell)
    {
        bestAnchoredPos = default;
        bestTargetCells = null;
        hitOccupiedCell = false;

        if (_board == null || occupiedLocalCells.Count == 0) return false;

        Vector2 firstOffset = GetRotatedOffsetFromCenter(occupiedLocalCells[0]);
        Vector2 firstCellPos = _rectTransform.anchoredPosition +
                               new Vector2(firstOffset.y * _board.CellStep, -firstOffset.x * _board.CellStep);

        float gridW = _board.Columns * _board.CurrentCellSize + (_board.Columns - 1) * _board.CellSpacing;
        float gridH = _board.Rows * _board.CurrentCellSize + (_board.Rows - 1) * _board.CellSpacing;
        float originX = -gridW * 0.5f + _board.CurrentCellSize * 0.5f;
        float originY = gridH * 0.5f - _board.CurrentCellSize * 0.5f;

        float exactRow0 = (originY - firstCellPos.y) / _board.CellStep;
        float exactCol0 = (firstCellPos.x - originX) / _board.CellStep;

        float bestDist = float.MaxValue;

        for (int candRow0 = 0; candRow0 < _board.Rows; candRow0++)
        {
            for (int candCol0 = 0; candCol0 < _board.Columns; candCol0++)
            {
                float dist = Vector2.Distance(new Vector2(candRow0, candCol0), new Vector2(exactRow0, exactCol0));
                if (dist > toleranceCells || dist >= bestDist) continue;

                bool valid = true;
                List<Vector2Int> candidateCells = new List<Vector2Int>(occupiedLocalCells.Count);

                for (int i = 0; i < occupiedLocalCells.Count; i++)
                {
                    Vector2 offset = GetRotatedOffsetFromCenter(occupiedLocalCells[i]);
                    int r = candRow0 + Mathf.RoundToInt(offset.x - firstOffset.x);
                    int c = candCol0 + Mathf.RoundToInt(offset.y - firstOffset.y);

                    if (r < 0 || r >= _board.Rows || c < 0 || c >= _board.Columns)
                    {
                        valid = false;
                        break;
                    }

                    if (_levelManager != null && _levelManager.IsCellOccupied(new Vector2Int(r, c), this))
                    {
                        hitOccupiedCell = true;
                        valid = false;
                        break;
                    }

                    candidateCells.Add(new Vector2Int(r, c));
                }

                if (valid)
                {
                    bestDist = dist;
                    bestTargetCells = candidateCells;
                    Vector2 snappedCell0Pos = _board.GetCellLocalPosition(candRow0, candCol0);
                    bestAnchoredPos = snappedCell0Pos -
                                      new Vector2(firstOffset.y * _board.CellStep, -firstOffset.x * _board.CellStep);
                }
            }
        }

        return bestTargetCells != null;
    }

    public bool TryTraverseYarn(Vector2Int entryBoardCell, GridEdge entryEdge, out Vector2Int exitBoardCell, out GridEdge exitEdge)
    {
        exitBoardCell = default;
        exitEdge = default;

        if (!IsPlacedOnBoard) return false;

        GetWorldPort(portA, out Vector2Int worldCellA, out GridEdge worldEdgeA);
        GetWorldPort(portB, out Vector2Int worldCellB, out GridEdge worldEdgeB);

        if (worldCellA == entryBoardCell && worldEdgeA == entryEdge)
        {
            exitBoardCell = worldCellB;
            exitEdge = worldEdgeB;
            return true;
        }

        if (worldCellB == entryBoardCell && worldEdgeB == entryEdge)
        {
            exitBoardCell = worldCellA;
            exitEdge = worldEdgeA;
            return true;
        }

        return false;
    }

    private void GetWorldPort(YarnPort port, out Vector2Int worldCell, out GridEdge worldEdge)
    {
        int index = occupiedLocalCells.IndexOf(port.localCell);
        worldCell = index >= 0 ? CurrentBoardCells[index] : CurrentBoardCells[0];
        worldEdge = RotateEdgeClockwise(port.edge, _rotationStep);
    }

    private Vector2 GetRotatedOffsetFromCenter(Vector2Int localCell)
    {
        float centerR = (baseRows - 1) * 0.5f;
        float centerC = (baseCols - 1) * 0.5f;
        float dr = localCell.x - centerR;
        float dc = localCell.y - centerC;

        for (int i = 0; i < _rotationStep; i++)
        {
            float nextDr = dc;
            float nextDc = -dr;
            dr = nextDr;
            dc = nextDc;
        }

        return new Vector2(dr, dc);
    }

    private GridEdge RotateEdgeClockwise(GridEdge edge, int steps)
    {
        GridEdge result = edge;
        for (int i = 0; i < steps; i++)
        {
            switch (result)
            {
                case GridEdge.Up: result = GridEdge.Right; break;
                case GridEdge.Right: result = GridEdge.Down; break;
                case GridEdge.Down: result = GridEdge.Left; break;
                case GridEdge.Left: result = GridEdge.Up; break;
            }
        }
        return result;
    }
}
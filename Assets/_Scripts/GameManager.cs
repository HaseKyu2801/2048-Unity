using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{
    //Fields
    [SerializeField] private int _width = 4;
    [SerializeField] private int _height = 4;
    [SerializeField] private GameObject _pauseMenu;
    [SerializeField] private Node _nodePrefab;
    [SerializeField] private Block _blockPrefab;
    [SerializeField] private SpriteRenderer _boardPrefab;
    [SerializeField] private List<BlockType> _types;
    [SerializeField] private float _moveDuration = 0.2f;
    [SerializeField] private int _winScore = 2048;
    [SerializeField] private float _swipeThreshold = 30f;

    public GameObject _winScreen, _loseScreen;

    private List<Node> _nodes;
    private List<Block> _blocks;
    private GanmeState _state;
    private int _round;
    private bool _isPaused;
    private Vector2 _startTouchPosition;
    private bool _isSwiping = false;

    private BlockType GetBlockTypeByValue(int value) => _types.First(t => t.Value == value);

    //Unity Lifecycle

    private void Start()
    {
        ChangeState(GanmeState.GenerateLevel);
    }

    private void Update()
    {
        if (_isPaused)
            return;
        if (_state != GanmeState.WaitingInput)
        {
            Debug.Log($"Ignoring Input in State {_state}");
            return;
        }
        HandleTouchInput();
        //HandleInput();
        
    }
    //Input
    void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            ShiftBlocks(Vector2.left);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            ShiftBlocks(Vector2.right);
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            ShiftBlocks(Vector2.up);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            ShiftBlocks(Vector2.down);
    }
    void HandleTouchInput()
    {
        if (Input.touchCount == 0)
            return;

        Touch touch = Input.GetTouch(0);

        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (IsTouchInsideGrid(touch.position))
                {
                    _startTouchPosition = touch.position;
                    _isSwiping = true;
                }
                break;

            case TouchPhase.Ended:
                if (!_isSwiping) return;

                Vector2 delta = touch.position - _startTouchPosition;

                // 🔥 lọc vuốt yếu
                if (delta.magnitude < _swipeThreshold)
                {
                    _isSwiping = false;
                    return;
                }

                Vector2 dir;

                // 🔥 xác định hướng chính
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                {
                    dir = delta.x > 0 ? Vector2.right : Vector2.left;
                }
                else
                {
                    dir = delta.y > 0 ? Vector2.up : Vector2.down;
                }

                ShiftBlocks(dir);

                _isSwiping = false;
                break;

            case TouchPhase.Canceled:
                _isSwiping = false;
                break;
        }
    }
    //  Methods for UI Buttons
    public void RestartGameButton()
    {
        RestartGame();
        ResumeGame();
    }
    public void RestartGame()
    {
       
        // Xóa toàn bộ block cũ
        foreach (var block in _blocks)
        {
            Destroy(block.gameObject);
        }
        _blocks.Clear();

        //Xóa node
        foreach (var node in _nodes)
        {
            Destroy(node.gameObject);
        }
        _nodes.Clear();

        //Reset UI
        _winScreen.SetActive(false);
        _loseScreen.SetActive(false);
        _pauseMenu.SetActive(false);

        // Reset score
        if (Score.instance != null)
            Score.instance.ResetScore();

        // Tạo lại game
        ChangeState(GanmeState.GenerateLevel);
    }   
    public void GamePaused()
    {
            Time.timeScale = 0f;
            _pauseMenu.SetActive(true);
            ChangeState(GanmeState.Pause);
    }

    public void ResumeGame()
    {
            //_isPaused = false;
            Time.timeScale = 1f;
            _pauseMenu.SetActive(false);
            ChangeState(GanmeState.WaitingInput);
            Debug.Log("Game Resumed");
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    //Core Gameplay
    private void ShiftBlocks(Vector2 dir)
    {
        ChangeState(GanmeState.Moving);
        //AudioManager.Instance.PlayMove();

        bool moved = false;

        var orderedBlocks = GetOrderedBlocks(dir);

        var virtualBoard = new Dictionary<Node, Block>();
        foreach (var block in _blocks)
            virtualBoard[block.Node] = block;

        foreach (var block in orderedBlocks)
        {
            var startNode = block.Node;
            var current = startNode;

            while (true)
            {
                var nextNode = GetNodeAtPosition(current.Pos + dir);
                if (nextNode == null) break;

                Block other = virtualBoard.ContainsKey(nextNode)
                    ? virtualBoard[nextNode]
                    : null;

                if (other != null)
                {
                    if (other.CanMerge(block.Value))
                    {
                        block.MergeBlock(other);
                        current = nextNode;
                        moved = true;
                    }
                    break;
                }

                current = nextNode;
            }

            virtualBoard.Remove(startNode);
            virtualBoard[current] = block;

            block.SetBlock(current);

            if (current != startNode)
                moved = true;
        }

        PlayMoveAnimation(moved, orderedBlocks);
    }
    //Animations
    void PlayMoveAnimation(bool moved, List<Block> orderedBlocks)
    {
        var sequence = DOTween.Sequence();

        foreach (var block in _blocks)
        {
            var movePoint = block.MergingBlock != null
                ? block.MergingBlock.Node.Pos
                : block.Node.Pos;

            sequence.Insert(0,
                block.transform.DOMove(movePoint, _moveDuration)
                    .SetEase(Ease.OutQuad));
        }

        sequence.OnComplete(() =>
        {
            ApplyMerge(orderedBlocks);

            ChangeState(moved
                ? GanmeState.SpawningBlocks
                : GanmeState.WaitingInput);
        });
    }
    
    //State Machine
    private void ChangeState(GanmeState newState)
    {
        _state = newState;
        switch (_state)
        {
            case GanmeState.GenerateLevel:
                GenerateGrid();
            break;
            case GanmeState.SpawningBlocks:
                SpawnBlocks(_round++ == 0 ? 2 : 1);
            break;
            case GanmeState.WaitingInput:
            break;
            case GanmeState.Pause:
            break;
            case GanmeState.Moving:
            break;
            case GanmeState.Win:
                
                _winScreen.SetActive(true); AudioManager.Instance.PlayWin();AudioManager.Instance.PlayMusic();
                break;
            case GanmeState.Lose:
                
                _loseScreen.SetActive(true); AudioManager.Instance.PlayLose();AudioManager.Instance.PlayMusic();
                break;
        }
    }
    //Merge Logic
    void ApplyMerge(List<Block> orderedBlocks)
    {
        foreach (var block in orderedBlocks.Where(b => b.MergingBlock != null))
        {
            MergeBlocks(block.MergingBlock, block);
        }
    }

    void MergeBlocks(Block baseBlock, Block mergingBlock)
    {
        int newValue = baseBlock.Value * 2;
        // âm thanh merge 
        AudioManager.Instance.PlayMerge(newValue);

        Score.instance.UpdateScore(newValue);
        SpawnBlock(baseBlock.Node, baseBlock.Value * 2);

        RemoveBlock(baseBlock);
        RemoveBlock(mergingBlock);
    }

    void RemoveBlock(Block block)
    {
        _blocks.Remove(block);
        Destroy(block.gameObject);
    }
    //Level Generation
    void GenerateGrid()
    {
        _round = 0;
        Score.instance.ResetScore();

        float _nodeSpacing = 1f;
        _nodes = new List<Node>();
        _blocks = new List<Block>();

        for (int x = 0; x < _width; x++)
            for (int y = 0; y < _height; y++)
                _nodes.Add(Instantiate(_nodePrefab, new Vector2(x * _nodeSpacing, y * _nodeSpacing), Quaternion.identity));

        var center = new Vector2((_width - 1) * _nodeSpacing / 2f, (_height - 1) * _nodeSpacing / 2f);

        var board = Instantiate(_boardPrefab, center, Quaternion.identity);
        board.size = new Vector2(_width + 0.1f, _height + 0.1f);

        Camera.main.transform.position = new Vector3(center.x, center.y, -10);

        ChangeState(GanmeState.SpawningBlocks);
    }
    //Spawning Logic
    void SpawnBlocks(int amount)
    {
        var freeNodes = _nodes.Where(n => n.OccupieBlock == null).OrderBy(n => Random.value);

        foreach (var node in freeNodes.Take(amount))
        {
            SpawnBlock(node, Random.value < 0.9f ? 2 : 4);
        }
        if (!CanMove())
        {
            ChangeState(GanmeState.Lose);
            return;
        }

        ChangeState(_blocks.Any(b => b.Value == _winScore)? GanmeState.Win: GanmeState.WaitingInput);
    }

    void SpawnBlock(Node node, int value)
    {
        var block = Instantiate(_blockPrefab, node.Pos, Quaternion.identity);
        block.Init(GetBlockTypeByValue(value));
        block.SetBlock(node);
        _blocks.Add(block);
    }
    //Helper Methods
    List<Block> GetOrderedBlocks(Vector2 dir)
    {
        var list = _blocks
            .OrderBy(b => b.Pos.x)
            .ThenBy(b => b.Pos.y)
            .ToList();

        if (dir == Vector2.right || dir == Vector2.up)
            list.Reverse();

        return list;
    }

    Node GetNodeAtPosition(Vector2 pos)
    {
        return _nodes.FirstOrDefault(n => n.Pos == pos);
    }

    bool CanMove()
    {
        if (_nodes.Any(n => n.OccupieBlock == null))
            return true;

        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        foreach (var node in _nodes)
        {
            foreach (var dir in dirs)
            {
                var neighbor = GetNodeAtPosition(node.Pos + dir);

                if (neighbor != null &&
                    neighbor.OccupieBlock != null &&
                    neighbor.OccupieBlock.Value == node.OccupieBlock.Value)
                    return true;
            }
        }

        return false;
    }
    bool IsTouchInsideGrid(Vector2 screenPos0)
    {
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos0);
        worldPos.z = 0f;
        float minX = -0.5f;
        float maxX = (_width - 0.5f);
        float minY = -0.5f;
        float maxY = (_height - 0.5f);

        return worldPos.x >= minX && worldPos.x <= maxX && worldPos.y >= minY && worldPos.y <= maxY;

    }
}
    //Data Structures
    [Serializable]
public struct BlockType
{
    public int Value;
    public Color Color;
}

public enum GanmeState
{
    GenerateLevel,
    WaitingInput,
    Pause,
    Moving,
    SpawningBlocks,
    Win,
    Lose
}
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Block : MonoBehaviour
{
    public int Value;
    public Vector2 Pos => transform.position;
    public Node Node;
    public Block MergingBlock;
    public bool IsMerging;
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private TextMeshPro _text;
    public void Init(BlockType type)
    {
        Value = type.Value;
        _renderer.color = type.Color;
        _text.text = type.Value.ToString();
    }
    public void SetBlock(Node node)
    {
        if (Node != null) Node.OccupieBlock = null;
        Node = node;
        Node.OccupieBlock = this;
    }
    public void MergeBlock(Block blockToMergeWith)
    {
        MergingBlock = blockToMergeWith;
        Node.OccupieBlock = null;
        blockToMergeWith.IsMerging = true;
    }
    public bool CanMerge(int value) => value == Value && !IsMerging && MergingBlock == null;
   
}

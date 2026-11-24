using System.Collections.Generic;
using UnityEngine;

public enum JumpType { Normal, SJump }

// Placed at each landing spot along the level. Bots follow them in index order,
// using each node's lean and jump type to decide how to bounce.
public class PathNode : MonoBehaviour
{
    public int index;
    [Range(-1f, 1f)]
    public float lean = 1f;
    public JumpType jumpType = JumpType.Normal;
    public float sJumpHoldSeconds = 0.4f;
    public float advanceRadius = 15f;

    public static readonly List<PathNode> All = new List<PathNode>();

    void Reset()
    {
        advanceRadius = 15f;
    }

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        All.Sort((a, b) => a.index.CompareTo(b.index));
    }

    void OnDisable() => All.Remove(this);

    void OnDrawGizmos()
    {
        Vector3 pos = transform.position;

        // yellow = S jump, cyan = normal bounce
        Gizmos.color = jumpType == JumpType.SJump ? Color.yellow : Color.cyan;
        Gizmos.DrawSphere(pos, 1.2f);

        // lean direction
        if (Mathf.Abs(lean) > 0.01f)
        {
            Gizmos.color = Color.white;
            Vector3 tip = pos + Vector3.right * lean * 5f;
            Gizmos.DrawLine(pos, tip);
            Gizmos.DrawSphere(tip, 0.5f);
        }

        Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
        Gizmos.DrawCube(pos, new Vector3(advanceRadius * 2f, 1f, 1f));
    }
}

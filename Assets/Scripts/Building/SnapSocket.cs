using UnityEngine;

public enum SocketType { FloorEdge, WallBase, WallSide, WallTop, FloorBottom, FloorCenter, StairBase, StairTop }

public class SnapSocket : MonoBehaviour
{
    public SocketType type;

    //table for acceptance
    public bool Accepts(SocketType incoming) => type switch
    {
        SocketType.FloorEdge => incoming == SocketType.FloorEdge || incoming == SocketType.WallBase,
        SocketType.WallBase  => false,
        SocketType.WallSide  => incoming == SocketType.WallSide,
        SocketType.WallTop    => incoming == SocketType.WallBase || incoming == SocketType.FloorBottom,
        SocketType.FloorBottom => incoming == SocketType.WallTop,
        SocketType.FloorCenter => incoming == SocketType.StairBase,
        SocketType.StairBase   => false,
        SocketType.StairTop    => incoming == SocketType.StairBase,
        _                      => false
    };

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = type switch
        {
            SocketType.FloorEdge => Color.cyan,
            SocketType.WallBase  => Color.yellow,
            SocketType.WallSide  => Color.magenta,
            SocketType.WallTop    => Color.green,
            SocketType.FloorBottom => new Color(1f, 0.5f, 0f),
            SocketType.FloorCenter => Color.white,
            SocketType.StairBase   => new Color(1f, 0.4f, 0f),
            SocketType.StairTop    => new Color(0.6f, 0f, 1f),
            _                    => Color.white
        };
        Gizmos.DrawSphere(transform.position, 0.12f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.4f);
    }
#endif
}

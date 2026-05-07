using UnityEngine;

public class TriangleCell : MonoBehaviour
{
    public bool isDown;
    public bool isOccupied;

    [SerializeField] private GameObject borderHorizontal;
    [SerializeField] private GameObject borderLeft;
    [SerializeField] private GameObject borderRight;

    public void UpdateBorders(bool hasHorizontal, bool hasLeft, bool hasRight)
    {
        if (borderHorizontal) borderHorizontal.SetActive(!hasHorizontal);
        if (borderLeft) borderLeft.SetActive(!hasLeft);
        if (borderRight) borderRight.SetActive(!hasRight);
    }
}
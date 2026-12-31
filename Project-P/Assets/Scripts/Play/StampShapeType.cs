using UnityEngine;

namespace CloudPostOffice.Play
{
    public enum StampShapeType
    {
        Circle = 0,
        Square = 1,
        Triangle = 2,
        Hexagon = 3
    }

    [System.Serializable]
    public struct StampDefinition
    {
        public StampShapeType shapeType;
        public string displayName;
        public Color themeColor;
        public Color slotColor;
    }
}

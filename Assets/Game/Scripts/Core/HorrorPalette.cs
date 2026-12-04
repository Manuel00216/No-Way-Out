using UnityEngine;

namespace HollowHalls
{
    public static class HorrorPalette
    {
        public static readonly Color Tile = Hex("737F85");
        public static readonly Color Plaster = Hex("B4C3C6");
        public static readonly Color SchoolBlue = Hex("214D78");
        public static readonly Color SchoolYellow = Hex("BEA04A");
        public static readonly Color Wood = Hex("47352C");
        public static readonly Color Shadow = Hex("111B29");
        public static readonly Color Emergency = Hex("B84336");
        public static readonly Color GreenChair = Hex("508A75");
        public static readonly Color Glass = Hex("407D80");
        public static readonly Color Fluorescent = Hex("B5D8D0");
        public static readonly Color Moonlight = Hex("879FBC");
        public static readonly Color Text = Hex("D8E2E2");
        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}

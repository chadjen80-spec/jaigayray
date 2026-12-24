using System;

namespace Mercurialz
{
    /// <summary>Purely fictional appearance description. Investigation traits are hair, top and accessory.</summary>
    [Serializable]
    public struct CharacterLook : IEquatable<CharacterLook>
    {
        public int skin;
        public int hairStyle;
        public TraitColor hair;
        public TraitColor top;
        public TraitColor bottom;
        public Accessory accessory;
        public Outfit outfit;

        public const int HairStyles = 5;

        public static CharacterLook Random(System.Random r)
        {
            return new CharacterLook
            {
                skin = r.Next(Palette.SkinCount),
                hairStyle = r.Next(HairStyles),
                hair = (TraitColor)r.Next(Palette.TraitColorCount),
                top = (TraitColor)r.Next(Palette.TraitColorCount),
                bottom = (TraitColor)r.Next(Palette.TraitColorCount),
                accessory = (Accessory)(1 + r.Next(8)),
                outfit = (Outfit)r.Next(4)
            };
        }

        public bool SharesAllTraits(CharacterLook o) => hair == o.hair && top == o.top && accessory == o.accessory;

        public int SharedTraitCount(CharacterLook o) =>
            (hair == o.hair ? 1 : 0) + (top == o.top ? 1 : 0) + (accessory == o.accessory ? 1 : 0);

        public bool Equals(CharacterLook o) =>
            skin == o.skin && hairStyle == o.hairStyle && hair == o.hair && top == o.top && bottom == o.bottom &&
            accessory == o.accessory && outfit == o.outfit;

        public override bool Equals(object obj) => obj is CharacterLook o && Equals(o);

        public override int GetHashCode() =>
            skin + hairStyle * 7 + (int)hair * 41 + (int)top * 379 + (int)bottom * 3413 + (int)accessory * 30727 + (int)outfit * 276557;
    }
}
